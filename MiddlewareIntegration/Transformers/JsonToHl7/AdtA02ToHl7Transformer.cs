using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Text.Json;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA02ToHl7Transformer : IJsonToHl7Transformer
{
    public string MessageType => "ADT^A02";

    public string Transform(JsonElement json)
    {
        // 1. Deserialize JSON into our DTO
        var request = json.Deserialize<TransferPatientPayloadDto>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new ArgumentException("Invalid transfer request.");

        ArgumentNullException.ThrowIfNull(request.NewLocation);

        // 2. Validate transfer information
        ValidateTransfer(request);

        // 3. Create an ADT_A02 message
        var message = new ADT_A02();

        // 4. Populate HL7 segments
        SetMessageHeader(message, request.MessageId);
        SetEventInformation(message, request.TransferDate);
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
        TransferPatientPayloadDto transfer)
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
            transfer.NewLocation.DepartmentCode;

        newLocation.Room.Value =
            transfer.NewLocation.RoomNumber;

        newLocation.Bed.Value =
            transfer.NewLocation.BedNumber;

        // PV1-19: Visit Number
        pv1.VisitNumber.IDNumber.Value =
            transfer.VisitNumber;
    }

    // ==========================================
    // Validation
    // ==========================================
    private static void ValidateTransfer(
        TransferPatientPayloadDto request)
    {
        if (string.IsNullOrWhiteSpace(request.MessageId))
            throw new ArgumentException("Message ID is required.");

        if (string.IsNullOrWhiteSpace(request.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (string.IsNullOrWhiteSpace(request.VisitNumber))
            throw new ArgumentException("Visit number is required.");

        if (request.TransferDate == default)
            throw new ArgumentException("Transfer date is required.");

        if (string.IsNullOrWhiteSpace(
            request.NewLocation.DepartmentCode))
            throw new ArgumentException("Department code is required.");

        if (string.IsNullOrWhiteSpace(
            request.NewLocation.RoomNumber))
            throw new ArgumentException("Room number is required.");

        if (string.IsNullOrWhiteSpace(
            request.NewLocation.BedNumber))
            throw new ArgumentException("Bed number is required.");
    }
}