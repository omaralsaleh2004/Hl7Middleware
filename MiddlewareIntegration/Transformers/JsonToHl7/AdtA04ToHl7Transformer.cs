
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Text.Json;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA04ToHl7Transformer : IJsonToHl7Transformer
{
    public string MessageType => "ADT^A04";

    public string Transform(JsonElement json)
    {
        // 1. Deserialize JSON into our DTO
        var request = json.Deserialize<IntegrationRequestDto>(
      new JsonSerializerOptions(JsonSerializerDefaults.Web))
      ?? throw new ArgumentException("Invalid payload.");

        ArgumentNullException.ThrowIfNull(request.Patient);

        // 2. Validate patient information
        ValidatePatient(request.Patient);

        // 3. Create an ADT_A01 message structure
        // A04 uses ADT_A01 structure in HL7 v2.5.1
        var message = new ADT_A01();

        // 4. Populate HL7 segments
        SetMessageHeader(message, request.MessageId);
        SetEventInformation(message);
        SetPatientInformation(message, request.Patient);
        SetPatientVisit(message, request.Patient);

        // 5. Convert HL7 message object into HL7 text
        var parser = new PipeParser();
        var hl7Message = parser.Encode(message);

        Console.WriteLine("Message : " + hl7Message);

        return hl7Message;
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
        msh.MessageType.TriggerEvent.Value = "A04";
        msh.MessageType.MessageStructure.Value = "ADT_A01";

        msh.MessageControlID.Value =
            string.IsNullOrWhiteSpace(messageId)
                ? Guid.NewGuid().ToString("N")
                : messageId;

        msh.ProcessingID.ProcessingID.Value = "P";
        msh.VersionID.VersionID.Value = "2.5.1";
    }

    // ==========================================
    // EVN - Event Information
    // ==========================================
    private static void SetEventInformation(ADT_A01 message)
    {
        message.EVN.EventTypeCode.Value = "A04";

        message.EVN.RecordedDateTime.Time.Value =
            DateTime.UtcNow.ToString("yyyyMMddHHmmss");
    }

    // ==========================================
    // PID - Patient Information
    // ==========================================
    private static void SetPatientInformation(
        ADT_A01 message,
        PatientPayloadDto patient)
    {
        var pid = message.PID;

        // PID-1: Set ID
        pid.SetIDPID.Value = "1";

        // PID-3: Patient Identifier
        pid.GetPatientIdentifierList(0).IDNumber.Value =
            patient.SourcePatientId;

        // PID-5: Patient Name
        pid.GetPatientName(0).GivenName.Value =
            patient.FirstName;

        pid.GetPatientName(0).FamilyName.Surname.Value =
            patient.LastName;

        // PID-7: Date of Birth
        if (patient.DateOfBirth.HasValue)
        {
            pid.DateTimeOfBirth.Time.Value =
                patient.DateOfBirth.Value.ToString("yyyyMMdd");
        }

        // PID-8: Administrative Sex
        if (!string.IsNullOrWhiteSpace(patient.Gender))
        {
            pid.AdministrativeSex.Value = patient.Gender;
        }

        // PID-11: Patient Address
        if (!string.IsNullOrWhiteSpace(patient.Address))
        {
            pid.GetPatientAddress(0)
                .StreetAddress
                .StreetOrMailingAddress
                .Value = patient.Address;
        }

        // PID-13: Phone Number
        if (!string.IsNullOrWhiteSpace(patient.PhoneNumber))
        {
            pid.GetPhoneNumberHome(0).TelephoneNumber.Value =
                patient.PhoneNumber;
        }
    }

    // ==========================================
    // PV1 - Patient Visit Information
    // ==========================================
    private static void SetPatientVisit(
        ADT_A01 message,
        PatientPayloadDto patient)
    {
        var pv1 = message.PV1;

        // PV1-1: Set ID
        pv1.SetIDPV1.Value = "1";

        // PV1-2: Patient Class
        // A04 supports outpatient or emergency registration.
        pv1.PatientClass.Value = patient.PatientClass switch
        {
            "OutPatient" => "O",
            "Emergency" => "E",

            _ => throw new ArgumentException(
                $"A04 supports OutPatient or Emergency. Received: {patient.PatientClass}")
        };

        // PV1-3: Assigned Patient Location
        if (!string.IsNullOrWhiteSpace(patient.AssignedLocation))
        {
            var locationParts = patient.AssignedLocation.Split('^');

            var location = pv1.AssignedPatientLocation;

            if (locationParts.Length > 0)
                location.PointOfCare.Value = locationParts[0];

            if (locationParts.Length > 1)
                location.Room.Value = locationParts[1];

            if (locationParts.Length > 2)
                location.Bed.Value = locationParts[2];

            if (locationParts.Length > 3)
                location.Facility.NamespaceID.Value = locationParts[3];
        }

        // PV1-7: Attending Doctor
        if (!string.IsNullOrWhiteSpace(patient.DoctorExternalId))
        {
            pv1.GetAttendingDoctor(0).IDNumber.Value =
                patient.DoctorExternalId;
        }

        // PV1-19: Visit Number
        if (!string.IsNullOrWhiteSpace(patient.VisitNumber))
        {
            pv1.VisitNumber.IDNumber.Value =
                patient.VisitNumber;
        }
    }

    // ==========================================
    // Validation
    // ==========================================
    private static void ValidatePatient(PatientPayloadDto patient)
    {
        if (string.IsNullOrWhiteSpace(patient.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (string.IsNullOrWhiteSpace(patient.FirstName))
            throw new ArgumentException("First name is required.");

        if (string.IsNullOrWhiteSpace(patient.LastName))
            throw new ArgumentException("Last name is required.");

        if (string.IsNullOrWhiteSpace(patient.PatientClass))
            throw new ArgumentException("Patient class is required.");

        if (patient.PatientClass != "OutPatient" &&
            patient.PatientClass != "Emergency")
        {
            throw new ArgumentException(
                "A04 supports only OutPatient or Emergency.");
        }
    }
}
