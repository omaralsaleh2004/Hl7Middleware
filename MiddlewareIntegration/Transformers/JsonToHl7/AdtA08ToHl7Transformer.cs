using System.Text.Json;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA08ToHl7Transformer : IJsonToHl7Transformer
{
    public string MessageType => "ADT^A08";

    public string Transform(JsonElement json)
    {
        var request = json.Deserialize<UpdatePatientPayloadDto>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new ArgumentException("Invalid patient update request.");

        ValidateUpdate(request);

        // A08 uses the ADT_A01 message structure in HL7 v2.5.1.
        var message = new ADT_A01();

        SetMessageHeader(message, request.MessageId);
        SetEventInformation(message);
        SetPatientIdentification(message, request);

        var hl7 = new PipeParser().Encode(message);

        Console.WriteLine("ADT^A08 Message:");
        Console.WriteLine(hl7);

        return hl7;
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
        msh.MessageType.TriggerEvent.Value = "A08";
        msh.MessageType.MessageStructure.Value = "ADT_A01";

        msh.MessageControlID.Value = messageId;
        msh.ProcessingID.ProcessingID.Value = "P";
        msh.VersionID.VersionID.Value = "2.5.1";
    }

    private static void SetEventInformation(ADT_A01 message)
    {
        message.EVN.EventTypeCode.Value = "A08";

        message.EVN.RecordedDateTime.Time.Value =
            DateTime.UtcNow.ToString("yyyyMMddHHmmss");
    }

    private static void SetPatientIdentification(
        ADT_A01 message,
        UpdatePatientPayloadDto request)
    {
        var pid = message.PID;

        pid.SetIDPID.Value = "1";

        // PID-3: Patient Identifier
        pid.GetPatientIdentifierList(0).IDNumber.Value =
            request.SourcePatientId;

        // PID-5: Patient Name
        var patientName = pid.GetPatientName(0);

        patientName.FamilyName.Surname.Value = request.LastName;
        patientName.GivenName.Value = request.FirstName;

        // PID-7: Date of Birth
        pid.DateTimeOfBirth.Time.Value =
            request.DateOfBirth.ToString("yyyyMMdd");

        // PID-8: Administrative Sex
        pid.AdministrativeSex.Value = request.Gender.ToLowerInvariant() switch
        {
            "male" => "M",
            "female" => "F",
            _ => "U"
        };

        // PID-11: Patient Address
        pid.GetPatientAddress(0)
            .StreetAddress.StreetOrMailingAddress.Value = request.Address;

        // PID-13: Home Phone Number
        pid.GetPhoneNumberHome(0).TelephoneNumber.Value =
            request.PhoneNumber;
    }

    private static void ValidateUpdate(UpdatePatientPayloadDto request)
    {
        if (string.IsNullOrWhiteSpace(request.MessageId))
            throw new ArgumentException("Message ID is required.");

        if (string.IsNullOrWhiteSpace(request.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (string.IsNullOrWhiteSpace(request.FirstName))
            throw new ArgumentException("First name is required.");

        if (string.IsNullOrWhiteSpace(request.LastName))
            throw new ArgumentException("Last name is required.");

        if (request.DateOfBirth == default)
            throw new ArgumentException("Date of birth is required.");

        if (string.IsNullOrWhiteSpace(request.Gender))
            throw new ArgumentException("Gender is required.");

        if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            throw new ArgumentException("Phone number is required.");

        if (string.IsNullOrWhiteSpace(request.Address))
            throw new ArgumentException("Address is required.");
    }
}