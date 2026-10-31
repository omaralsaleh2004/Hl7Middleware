using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Text.Json;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA01ToHl7Transformer
    : IJsonToHl7Transformer
{
    public string MessageType => "ADT^A01";

    public string Transform(JsonElement json)
    {
        var request = json.Deserialize<IntegrationRequestDto>()
            ?? throw new ArgumentException("Invalid integration request.");

        ArgumentNullException.ThrowIfNull(request.Patient);

        ValidatePatient(request.Patient);

        var message = new ADT_A01();

        SetMessageHeader(message, request.MessageId);
        SetEventInformation(message);
        SetPatientInformation(message, request.Patient);
        SetPatientVisit(message);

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
        msh.MessageType.TriggerEvent.Value = "A01";
        msh.MessageType.MessageStructure.Value = "ADT_A01";

        msh.MessageControlID.Value =
            string.IsNullOrWhiteSpace(messageId)
                ? Guid.NewGuid().ToString("N")
                : messageId;

        msh.ProcessingID.ProcessingID.Value = "P";
        msh.VersionID.VersionID.Value = "2.5.1";
    }

    private static void SetEventInformation(ADT_A01 message)
    {
        message.EVN.EventTypeCode.Value = "A01";

        message.EVN.RecordedDateTime.Time.Value =
            DateTime.UtcNow.ToString("yyyyMMddHHmmss");
    }

    private static void SetPatientInformation(
        ADT_A01 message,
        PatientPayloadDto patient)
    {
        var pid = message.PID;

        // PID-1: Set ID
        pid.SetIDPID.Value = "1";

        // PID-3: Patient identifier
        pid.GetPatientIdentifierList(0).IDNumber.Value =
            patient.SourcePatientId;

        // PID-5: Patient name
        pid.GetPatientName(0).GivenName.Value =
            patient.FirstName;

        pid.GetPatientName(0).FamilyName.Surname.Value =
            patient.LastName;

        // PID-7: Date of birth (optional)
        if (patient.DateOfBirth.HasValue)
        {
            pid.DateTimeOfBirth.Time.Value =
                patient.DateOfBirth.Value.ToString("yyyyMMdd");
        }

        // PID-8: Administrative sex (optional)
        if (!string.IsNullOrWhiteSpace(patient.Gender))
        {
            pid.AdministrativeSex.Value = patient.Gender;
        }

        // PID-11: Address (optional)
        if (!string.IsNullOrWhiteSpace(patient.Address))
        {
            pid.GetPatientAddress(0)
                .StreetAddress
                .StreetOrMailingAddress
                .Value = patient.Address;
        }

        // PID-13: Phone number (optional)
        if (!string.IsNullOrWhiteSpace(patient.PhoneNumber))
        {
            pid.GetPhoneNumberHome(0).TelephoneNumber.Value =
                patient.PhoneNumber;
        }
    }

    private static void SetPatientVisit(ADT_A01 message)
    {
        // PV1-1: Set ID
        message.PV1.SetIDPV1.Value = "1";

        // PV1-2: Patient class (I = inpatient)
        message.PV1.PatientClass.Value = "I";
    }

    private static void ValidatePatient(PatientPayloadDto patient)
    {
        if (string.IsNullOrWhiteSpace(patient.SourcePatientId))
        {
            throw new ArgumentException("Patient ID is required.");
        }

        if (string.IsNullOrWhiteSpace(patient.FirstName))
        {
            throw new ArgumentException("First name is required.");
        }

        if (string.IsNullOrWhiteSpace(patient.LastName))
        {
            throw new ArgumentException("Last name is required.");
        }
    }
}