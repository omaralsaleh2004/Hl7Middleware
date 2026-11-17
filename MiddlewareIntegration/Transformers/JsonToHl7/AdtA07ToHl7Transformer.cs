
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA07ToHl7Transformer
    : JsonToHl7Transformer<CanonicalAdtA07>
{
    public override string MessageType => "ADT^A07";

    protected override string TransformCanonical(
        CanonicalAdtA07 request)
    {
        ValidateRequest(request);

        // NHapi v2.5.1 uses ADT_A01 for A07.
        var message = new ADT_A01();

        SetMessageHeader(message, request.MessageId);
        SetEventInformation(message, request.ChangeDate);
        SetPatientIdentification(message, request.SourcePatientId);
        SetPatientVisit(message, request);

        return new PipeParser().Encode(message);
    }

    private static void SetMessageHeader(
        ADT_A01 message,
        string messageId)
    {
        var msh = message.MSH;

        msh.FieldSeparator.Value = "|";
        msh.EncodingCharacters.Value = "^~\\&";

        msh.SendingApplication.NamespaceID.Value = "Middleware";
        msh.SendingFacility.NamespaceID.Value = "HospitalA";

        msh.ReceivingApplication.NamespaceID.Value = "System2";
        msh.ReceivingFacility.NamespaceID.Value = "HospitalB";

        msh.DateTimeOfMessage.Time.Value =
            DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        msh.MessageType.MessageCode.Value = "ADT";
        msh.MessageType.TriggerEvent.Value = "A07";
        msh.MessageType.MessageStructure.Value = "ADT_A01";

        msh.MessageControlID.Value = messageId;

        msh.ProcessingID.ProcessingID.Value = "P";
        msh.VersionID.VersionID.Value = "2.5.1";
    }

    private static void SetEventInformation(
        ADT_A01 message,
        DateTime changeDate)
    {
        message.EVN.EventTypeCode.Value = "A07";

        message.EVN.RecordedDateTime.Time.Value =
            changeDate.ToString("yyyyMMddHHmmss");
    }

    private static void SetPatientIdentification(
        ADT_A01 message,
        string sourcePatientId)
    {
        var pid = message.PID;

        pid.SetIDPID.Value = "1";

        pid.GetPatientIdentifierList(0).IDNumber.Value =
            sourcePatientId;
    }

    private static void SetPatientVisit(
        ADT_A01 message,
        CanonicalAdtA07 request)
    {
        var pv1 = message.PV1;

        pv1.SetIDPV1.Value = "1";

        // A07 changes the patient class to outpatient.
        pv1.PatientClass.Value = "O";

        var location = pv1.AssignedPatientLocation;

        location.PointOfCare.Value = request.DepartmentCode;
        location.Room.Value = request.RoomNumber;
        location.Bed.Value = request.BedNumber;

        pv1.VisitNumber.IDNumber.Value = request.VisitNumber;
    }

    private static void ValidateRequest(
        CanonicalAdtA07 request)
    {
        if (string.IsNullOrWhiteSpace(request.MessageId))
            throw new ArgumentException("Message ID is required.");

        if (string.IsNullOrWhiteSpace(request.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (string.IsNullOrWhiteSpace(request.VisitNumber))
            throw new ArgumentException("Visit number is required.");

        if (request.ChangeDate == default)
            throw new ArgumentException("Change date is required.");

        if (string.IsNullOrWhiteSpace(request.DepartmentCode))
            throw new ArgumentException("Department code is required.");

        if (string.IsNullOrWhiteSpace(request.RoomNumber))
            throw new ArgumentException("Room number is required.");

        if (string.IsNullOrWhiteSpace(request.BedNumber))
            throw new ArgumentException("Bed number is required.");
    }
}
