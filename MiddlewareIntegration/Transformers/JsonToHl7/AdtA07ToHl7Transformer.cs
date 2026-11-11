
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Text.Json;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA07ToHl7Transformer : IJsonToHl7Transformer
{
    public string MessageType => "ADT^A07";

    public string Transform(JsonElement json)
    {
        // 1. Deserialize JSON into our DTO
        var request = json.Deserialize<ChangePatientClassPayloadDto>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new ArgumentException("Invalid patient class change request.");

        // 2. Validate request information
        ValidateRequest(request);

        // 3. Create an ADT_A01 message structure
        // NHapi v2.5.1 uses ADT_A01 for this trigger event.
        var message = new ADT_A01();

        // 4. Populate HL7 segments
        SetMessageHeader(message, request.MessageId);
        SetEventInformation(message, request.ChangeDate);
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

    // ==========================================
    // EVN - Event Information
    // ==========================================
    private static void SetEventInformation(
        ADT_A01 message,
        DateTime changeDate)
    {
        message.EVN.EventTypeCode.Value = "A07";

        message.EVN.RecordedDateTime.Time.Value =
            changeDate.ToString("yyyyMMddHHmmss");
    }

    // ==========================================
    // PID - Patient Identification
    // ==========================================
    private static void SetPatientIdentification(
        ADT_A01 message,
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
        ADT_A01 message,
        ChangePatientClassPayloadDto request)
    {
        var pv1 = message.PV1;

        // PV1-1: Set ID
        pv1.SetIDPV1.Value = "1";

        // PV1-2: Patient Class
        // A07 changes the patient from inpatient to outpatient.
        pv1.PatientClass.Value = "O";

        // PV1-3: Assigned Patient Location
        var location = pv1.AssignedPatientLocation;

        location.PointOfCare.Value =
            request.NewLocation.DepartmentCode;

        location.Room.Value =
            request.NewLocation.RoomNumber;

        location.Bed.Value =
            request.NewLocation.BedNumber;

        // PV1-19: Existing Visit Number
        pv1.VisitNumber.IDNumber.Value =
            request.VisitNumber;
    }

    // ==========================================
    // Validation
    // ==========================================
    private static void ValidateRequest(
        ChangePatientClassPayloadDto request)
    {
        if (string.IsNullOrWhiteSpace(request.MessageId))
            throw new ArgumentException("Message ID is required.");

        if (string.IsNullOrWhiteSpace(request.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (string.IsNullOrWhiteSpace(request.VisitNumber))
            throw new ArgumentException("Visit number is required.");

        if (request.ChangeDate == default)
            throw new ArgumentException("Change date is required.");

        if (request.NewLocation == null)
            throw new ArgumentException("New location is required.");

        if (string.IsNullOrWhiteSpace(request.NewLocation.DepartmentCode))
            throw new ArgumentException("Department code is required.");

        if (string.IsNullOrWhiteSpace(request.NewLocation.RoomNumber))
            throw new ArgumentException("Room number is required.");

        if (string.IsNullOrWhiteSpace(request.NewLocation.BedNumber))
            throw new ArgumentException("Bed number is required.");
    }
}
