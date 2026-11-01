using System.Globalization;
using System.Text.Json;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.ADT
{
    public class AdtA01ToJsonTransformer : IHl7ToJsonTransformer
    {
        public string MessageType => "ADT^A01";

        public JsonElement Transform(string hl7Message)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

            var parser = new PipeParser();
            var parsedMessage = parser.Parse(hl7Message);

            if (parsedMessage is not ADT_A01 adt)
            {
                throw new ArgumentException("Expected ADT^A04.");
            }


            var pid = adt.PID;

            var patient = new PatientPayloadDto
            {
                SourcePatientId =
           pid.GetPatientIdentifierList(0)?.IDNumber?.Value ?? "",

                FirstName =
           pid.GetPatientName(0)?.GivenName?.Value ?? "",

                LastName =
           pid.GetPatientName(0)?.FamilyName?.Surname?.Value ?? "",

                DateOfBirth =
           ParseDateOfBirth(pid.DateTimeOfBirth?.Time?.Value),

                Gender =
           pid.AdministrativeSex?.Value,

                Address =
           pid.GetPatientAddress(0)?.StreetAddress
               ?.StreetOrMailingAddress?.Value,

                PhoneNumber =
           pid.GetPhoneNumberHome(0)?.TelephoneNumber?.Value
            };
            Console.WriteLine(
    $"TRANSFORMER EXTRACTED ID: [{patient.SourcePatientId}]");
            return JsonSerializer.SerializeToElement(patient);
        }

        private static DateOnly? ParseDateOfBirth(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length < 8)
            {
                return null;
            }

            return DateOnly.TryParseExact(
                value[..8],
                "yyyyMMdd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date)
                ? date
                : null;
        }
    }
}
