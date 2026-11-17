
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA01ToHl7Transformer
    : JsonToHl7Transformer<CanonicalAdtA01>
{
    public override string MessageType => "ADT^A01";

    protected override string TransformCanonical(
        CanonicalAdtA01 canonical)
    {
        ValidateAdmission(canonical);

        var message = new ADT_A01();

        SetMessageHeader(message, canonical.MessageId);
        SetEventInformation(message);
        SetPatientIdentification(message, canonical.SourcePatientId);
        SetPatientVisit(message, canonical);

        var hl7 = new PipeParser().Encode(message);

        Console.WriteLine("Message : " + hl7);

        return hl7;
    }

    // ==========================================
    // MSH - Message Header
    // ==========================================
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
        msh.MessageType.TriggerEvent.Value = "A01";
        msh.MessageType.MessageStructure.Value = "ADT_A01";

        msh.MessageControlID.Value = messageId;

        msh.ProcessingID.ProcessingID.Value = "P";
        msh.VersionID.VersionID.Value = "2.5.1";
    }

    // ==========================================
    // EVN - Event Information
    // ==========================================
    private static void SetEventInformation(ADT_A01 message)
    {
        message.EVN.EventTypeCode.Value = "A01";

        message.EVN.RecordedDateTime.Time.Value =
            DateTime.UtcNow.ToString("yyyyMMddHHmmss");
    }

    // ==========================================
    // PID - Patient Identification
    // ==========================================
    private static void SetPatientIdentification(
        ADT_A01 message,
        string sourcePatientId)
    {
        var pid = message.PID;

        pid.SetIDPID.Value = "1";

        pid.GetPatientIdentifierList(0).IDNumber.Value =
            sourcePatientId;
    }

    // ==========================================
    // PV1 - Patient Visit Information
    // ==========================================
    private static void SetPatientVisit(
        ADT_A01 message,
        CanonicalAdtA01 admission)
    {
        var pv1 = message.PV1;

        pv1.SetIDPV1.Value = "1";

        // PV1-2: Patient Class
        pv1.PatientClass.Value = admission.PatientClass switch
        {
            PatientClass.InPatient => "I",
            PatientClass.OutPatient => "O",
            PatientClass.Emergency => "E",
            PatientClass.Preadmit => "P",

            _ => throw new ArgumentException(
                $"Unsupported patient class: {admission.PatientClass}")
        };

        // PV1-3: Assigned Patient Location
        var location = pv1.AssignedPatientLocation;

        location.PointOfCare.Value = admission.DepartmentCode;

        if (!string.IsNullOrWhiteSpace(admission.RoomNumber))
            location.Room.Value = admission.RoomNumber;

        if (!string.IsNullOrWhiteSpace(admission.BedNumber))
            location.Bed.Value = admission.BedNumber;

        // PV1-7: Attending Doctor
        if (!string.IsNullOrWhiteSpace(admission.DoctorExternalId))
        {
            pv1.GetAttendingDoctor(0).IDNumber.Value =
                admission.DoctorExternalId;
        }

        // PV1-19: Visit Number
        pv1.VisitNumber.IDNumber.Value =
            admission.VisitNumber;

        // PV1-44: Admit Date/Time
        pv1.AdmitDateTime.Time.Value =
            admission.AdmissionDate.ToString("yyyyMMddHHmmss");
    }

    // ==========================================
    // Validation
    // ==========================================
    private static void ValidateAdmission(
        CanonicalAdtA01 admission)
    {
        if (string.IsNullOrWhiteSpace(admission.MessageId))
            throw new ArgumentException("Message ID is required.");

        if (string.IsNullOrWhiteSpace(admission.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (admission.AdmissionDate == default)
            throw new ArgumentException("Admission date is required.");

        if (string.IsNullOrWhiteSpace(admission.DepartmentCode))
            throw new ArgumentException("Department code is required.");

        if (!Enum.IsDefined(typeof(PatientClass), admission.PatientClass))
            throw new ArgumentException(
                $"Unsupported patient class: {admission.PatientClass}");

        if (string.IsNullOrWhiteSpace(admission.VisitNumber))
            throw new ArgumentException("Visit number is required.");
    }
}
