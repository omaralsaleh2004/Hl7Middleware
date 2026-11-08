
using System.Globalization;
using System.Text.Json;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.Hl7ToJson.ADT;

public class AdtA08ToJsonTransformer : IHl7ToJsonTransformer
{
    public string MessageType => "ADT^A08";

    public JsonElement Transform(string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse the HL7 message.
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        // 2. A08 uses ADT_A01 in HL7 v2.5.1.
        if (parsedMessage is not ADT_A01 adt)
        {
            throw new ArgumentException(
                "Invalid message structure for ADT^A08.");
        }

        // 3. Extract Message ID (MSH-10).
        var messageId = adt.MSH.MessageControlID.Value;

        // 4. Extract Patient ID (PID-3).
        var sourcePatientId =
            adt.PID.GetPatientIdentifierList(0).IDNumber.Value;

        if (string.IsNullOrWhiteSpace(sourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        // 5. Extract Patient Name (PID-5).
        var patientName = adt.PID.GetPatientName(0);

        var firstName = patientName.GivenName.Value;
        var lastName = patientName.FamilyName.Surname.Value;

        // 6. Extract Date of Birth (PID-7).
        var dateOfBirthText = adt.PID.DateTimeOfBirth.Time.Value;

        DateTime dateOfBirth = default;

        if (!string.IsNullOrWhiteSpace(dateOfBirthText))
        {
            if (!DateTime.TryParseExact(
                    dateOfBirthText,
                    "yyyyMMdd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out dateOfBirth))
            {
                throw new ArgumentException("Invalid date of birth.");
            }
        }

        // 7. Extract Gender (PID-8).
        var genderCode = adt.PID.AdministrativeSex.Value;

        var gender = genderCode switch
        {
            "M" => "Male",
            "F" => "Female",
            "U" => "Unknown",
            "" => string.Empty,
            _ => throw new ArgumentException("Invalid gender value.")
        };

        // 8. Extract Address (PID-11).
        var address = adt.PID
            .GetPatientAddress(0)
            .StreetAddress
            .StreetOrMailingAddress.Value;

        // 9. Extract Phone Number (PID-13).
        var phoneNumber = adt.PID
            .GetPhoneNumberHome(0)
            .TelephoneNumber.Value;

        // 10. Build the JSON DTO.
        var response = new UpdatePatientMessageDto
        {
            MessageType = "ADT^A08",

            Payload = new UpdatePatientPayloadDto
            {
                MessageId = messageId,
                SourcePatientId = sourcePatientId,
                FirstName = firstName ?? string.Empty,
                LastName = lastName ?? string.Empty,
                DateOfBirth = dateOfBirth,
                Gender = gender,
                PhoneNumber = phoneNumber ?? string.Empty,
                Address = address ?? string.Empty
            }
        };

        // 11. Convert DTO into JsonElement.
        return JsonSerializer.SerializeToElement(
            response,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }
}
