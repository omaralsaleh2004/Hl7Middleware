
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA03ToHl7Transformer
    : JsonToHl7Transformer<CanonicalAdtA03>
{
    public override string MessageType => "ADT^A03";

    protected override string TransformCanonical(
        CanonicalAdtA03 canonical)
    {
        // 1. Validate discharge information.
        ValidateDischarge(canonical);

        // 2. Create an ADT_A03 message.
        var message = new ADT_A03();

        // 3. Populate HL7 segments.
        SetMessageHeader(message, canonical.MessageId);
        SetEventInformation(message, canonical.DischargeDate);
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
        ADT_A03 message,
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
        msh.MessageType.TriggerEvent.Value = "A03";
        msh.MessageType.MessageStructure.Value = "ADT_A03";

        msh.MessageControlID.Value = messageId;

        msh.ProcessingID.ProcessingID.Value = "P";
        msh.VersionID.VersionID.Value = "2.5.1";
    }

    // ==========================================
    // EVN - Event Information
    // ==========================================
    private static void SetEventInformation(
        ADT_A03 message,
        DateTime dischargeDate)
    {
        message.EVN.EventTypeCode.Value = "A03";

        // EVN-2: Recorded Date/Time
        message.EVN.RecordedDateTime.Time.Value =
            dischargeDate.ToString("yyyyMMddHHmmss");
    }

    // ==========================================
    // PID - Patient Identification
    // ==========================================
    private static void SetPatientIdentification(
        ADT_A03 message,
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
        ADT_A03 message,
        CanonicalAdtA03 discharge)
    {
        var pv1 = message.PV1;

        // PV1-1: Set ID
        pv1.SetIDPV1.Value = "1";

        // PV1-2: Patient Class
        // A03 is used here for inpatient discharge.
        pv1.PatientClass.Value = "I";

        // PV1-19: Visit Number
        pv1.VisitNumber.IDNumber.Value =
            discharge.VisitNumber;
    }

    // ==========================================
    // Validation
    // ==========================================
    private static void ValidateDischarge(
        CanonicalAdtA03 discharge)
    {
        if (string.IsNullOrWhiteSpace(discharge.MessageId))
            throw new ArgumentException("Message ID is required.");

        if (string.IsNullOrWhiteSpace(discharge.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (string.IsNullOrWhiteSpace(discharge.VisitNumber))
            throw new ArgumentException("Visit number is required.");

        if (discharge.DischargeDate == default)
            throw new ArgumentException("Discharge date is required.");
    }
}
