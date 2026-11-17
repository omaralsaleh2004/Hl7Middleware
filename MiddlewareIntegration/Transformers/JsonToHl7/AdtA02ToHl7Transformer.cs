
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA02ToHl7Transformer
    : JsonToHl7Transformer<CanonicalAdtA02>
{
    public override string MessageType => "ADT^A02";

    protected override string TransformCanonical(
        CanonicalAdtA02 canonical)
    {
        // 1. Validate transfer information.
        ValidateTransfer(canonical);

        // 2. Create an ADT_A02 message.
        var message = new ADT_A02();

        // 3. Populate HL7 segments.
        SetMessageHeader(message, canonical.MessageId);
        SetEventInformation(message, canonical.TransferDate);
        SetPatientIdentification(message, canonical.SourcePatientId);
        SetPatientVisit(message, canonical);

        // 4. Convert HL7 message object into HL7 text.
        var hl7 = new PipeParser().Encode(message);

        Console.WriteLine("Message : " + hl7);

        return hl7;
    }

    // ==========================================
    // MSH - Message Header
    // ==========================================
    private static void SetMessageHeader(
        ADT_A02 message,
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
        msh.MessageType.TriggerEvent.Value = "A02";
        msh.MessageType.MessageStructure.Value = "ADT_A02";

        msh.MessageControlID.Value = messageId;

        msh.ProcessingID.ProcessingID.Value = "P";
        msh.VersionID.VersionID.Value = "2.5.1";
    }

    // ==========================================
    // EVN - Event Information
    // ==========================================
    private static void SetEventInformation(
        ADT_A02 message,
        DateTime transferDate)
    {
        message.EVN.EventTypeCode.Value = "A02";

        // EVN-2: Recorded Date/Time
        message.EVN.RecordedDateTime.Time.Value =
            transferDate.ToString("yyyyMMddHHmmss");
    }

    // ==========================================
    // PID - Patient Identification
    // ==========================================
    private static void SetPatientIdentification(
        ADT_A02 message,
        string sourcePatientId)
    {
        var pid = message.PID;

        // PID-1: Set ID
        pid.SetIDPID.Value = "1";

        // PID-3: Patient Identifier
        pid.GetPatientIdentifierList(0).IDNumber.Value =
            sourcePatientId;
    }

    // ==========================================
    // PV1 - Patient Visit Information
    // ==========================================
    private static void SetPatientVisit(
        ADT_A02 message,
        CanonicalAdtA02 transfer)
    {
        var pv1 = message.PV1;

        // PV1-1: Set ID
        pv1.SetIDPV1.Value = "1";

        // PV1-2: Patient Class
        // A02 is being used here for admitted inpatient transfers.
        pv1.PatientClass.Value = "I";

        // PV1-3: Assigned Patient Location (NEW LOCATION)
        var newLocation = pv1.AssignedPatientLocation;

        newLocation.PointOfCare.Value =
            transfer.DepartmentCode;

        newLocation.Room.Value =
            transfer.RoomNumber;

        newLocation.Bed.Value =
            transfer.BedNumber;

        // PV1-19: Visit Number
        pv1.VisitNumber.IDNumber.Value =
            transfer.VisitNumber;
    }

    // ==========================================
    // Validation
    // ==========================================
    private static void ValidateTransfer(
        CanonicalAdtA02 transfer)
    {
        if (string.IsNullOrWhiteSpace(transfer.MessageId))
            throw new ArgumentException("Message ID is required.");

        if (string.IsNullOrWhiteSpace(transfer.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (string.IsNullOrWhiteSpace(transfer.VisitNumber))
            throw new ArgumentException("Visit number is required.");

        if (transfer.TransferDate == default)
            throw new ArgumentException("Transfer date is required.");

        if (string.IsNullOrWhiteSpace(transfer.DepartmentCode))
            throw new ArgumentException("Department code is required.");

        if (string.IsNullOrWhiteSpace(transfer.RoomNumber))
            throw new ArgumentException("Room number is required.");

        if (string.IsNullOrWhiteSpace(transfer.BedNumber))
            throw new ArgumentException("Bed number is required.");
    }
}
