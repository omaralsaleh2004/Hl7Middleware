using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Text.Json;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA03ToHl7Transformer : IJsonToHl7Transformer
{
    public string MessageType => "ADT^A03";

    public string Transform(JsonElement json)
    {
        // 1. Deserialize JSON into our DTO
        var request = json.Deserialize<DischargePatientPayloadDto>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new ArgumentException("Invalid discharge request.");

        // 2. Validate discharge information
        ValidateDischarge(request);

        // 3. Create an ADT_A03 message
        var message = new ADT_A03();

        // 4. Populate HL7 segments
        SetMessageHeader(message, request.MessageId);
        SetEventInformation(message, request.DischargeDate);
        SetPatientIdentification(message, request.SourcePatientId);
        SetPatientVisit(message, request);

        // 5. Convert HL7 message object into HL7 text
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
        DischargePatientPayloadDto discharge)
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
        DischargePatientPayloadDto request)
    {
        if (string.IsNullOrWhiteSpace(request.MessageId))
            throw new ArgumentException("Message ID is required.");

        if (string.IsNullOrWhiteSpace(request.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (string.IsNullOrWhiteSpace(request.VisitNumber))
            throw new ArgumentException("Visit number is required.");

        if (request.DischargeDate == default)
            throw new ArgumentException("Discharge date is required.");
    }
}