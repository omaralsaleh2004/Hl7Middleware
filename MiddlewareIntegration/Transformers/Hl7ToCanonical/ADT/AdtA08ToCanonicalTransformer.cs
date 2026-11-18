
using System.Globalization;
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.HL7ToCanonical.ADT;

public class AdtA08ToCanonicalTransformer
    : Hl7ToCanonicalTransformer<CanonicalAdtA08>
{
    public override string MessageType => "ADT^A08";

    public override CanonicalAdtA08 TransformToCanonical(
        string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse HL7 message
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A01 adt)
        {
            throw new ArgumentException(
                "Invalid message structure for ADT^A08.");
        }

        // 2. Extract patient ID
        var pid = adt.PID;

        var sourcePatientId =
            pid.GetPatientIdentifierList(0)?.IDNumber?.Value;

        if (string.IsNullOrWhiteSpace(sourcePatientId))
        {
            throw new ArgumentException("Patient ID is required.");
        }

        // 3. Extract patient name
        var patientName = pid.GetPatientName(0);

        var firstName =
            patientName?.GivenName?.Value ?? "";

        var lastName =
            patientName?.FamilyName?.Surname?.Value ?? "";

        // 4. Extract date of birth (PID-7)
        var dateOfBirthText =
            pid.DateTimeOfBirth?.Time?.Value;

        DateOnly? dateOfBirth = null;

        if (!string.IsNullOrWhiteSpace(dateOfBirthText))
        {
            if (!DateOnly.TryParseExact(
                    dateOfBirthText,
                    "yyyyMMdd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedDate))
            {
                throw new ArgumentException(
                    "Invalid date of birth.");
            }

            dateOfBirth = parsedDate;
        }

        // 5. Extract gender (PID-8)
        var genderCode = pid.AdministrativeSex?.Value;

        var gender = genderCode switch
        {
            "M" => "Male",
            "F" => "Female",
            "U" => "Unknown",
            null or "" => null,

            _ => throw new ArgumentException(
                $"Invalid gender value: {genderCode}")
        };

        // 6. Extract address (PID-11)
        var address =
            pid.GetPatientAddress(0)?
                .StreetAddress?
                .StreetOrMailingAddress?.Value;

        // 7. Extract phone number (PID-13)
        var phoneNumber =
            pid.GetPhoneNumberHome(0)?
                .TelephoneNumber?.Value;

        // 8. Build canonical model
        return new CanonicalAdtA08
        {
            MessageId = adt.MSH.MessageControlID.Value ?? "",
            SourcePatientId = sourcePatientId,
            FirstName = firstName,
            LastName = lastName,
            DateOfBirth = dateOfBirth,
            Gender = gender,
            Address = address,
            PhoneNumber = phoneNumber
        };
    }
}
