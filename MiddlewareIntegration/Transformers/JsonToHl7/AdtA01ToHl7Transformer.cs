
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Text.Json;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA01ToHl7Transformer : IJsonToHl7Transformer
{
    public string MessageType => "ADT^A01";

    public string Transform(JsonElement json)
    {
        // 1. Deserialize JSON into our DTO
        var request = json.Deserialize<AdmitPatientPayloadDto>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new ArgumentException("Invalid admission request.");

        ArgumentNullException.ThrowIfNull(request.Admission);

        // 2. Validate admission information
        ValidateAdmission(request);

        // 3. Create an ADT_A01 message
        var message = new ADT_A01();

        // 4. Populate HL7 segments
        SetMessageHeader(message, request.MessageId);
        SetEventInformation(message);
        SetPatientIdentification(message, request.Admission.SourcePatientId);
        SetPatientVisit(message, request.Admission);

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
        AdmissionDto admission)
    {
        var pv1 = message.PV1;

        // PV1-1: Set ID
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
        location.Room.Value = admission.RoomNumber;
        location.Bed.Value = admission.BedNumber;

        // PV1-7: Attending Doctor
        if (!string.IsNullOrWhiteSpace(admission.DoctorExternalId))
        {
            pv1.GetAttendingDoctor(0).IDNumber.Value =
                admission.DoctorExternalId;
        }

        // PV1-19: Visit Number
        // Use a unique admission/encounter identifier here
        // when your DTO and interface specification provide one.


        pv1.VisitNumber.IDNumber.Value = admission.VisitNumber;
        // PV1-44: Admit Date/Time
        pv1.AdmitDateTime.Time.Value =
            admission.AdmissionDate.ToString("yyyyMMddHHmmss");
    }

    // ==========================================
    // Validation
    // ==========================================
    private static void ValidateAdmission(
        AdmitPatientPayloadDto request)
    {
        if (string.IsNullOrWhiteSpace(request.MessageId))
            throw new ArgumentException("Message ID is required.");

        if (string.IsNullOrWhiteSpace(request.Admission.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (request.Admission.AdmissionDate == default)
            throw new ArgumentException("Admission date is required.");

        if (string.IsNullOrWhiteSpace(request.Admission.DepartmentCode))
            throw new ArgumentException("Department code is required.");
    }
}
