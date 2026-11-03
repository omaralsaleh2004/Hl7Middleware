using System.Globalization;
using System.Text.Json;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.ADT;

public class AdtA01ToJsonTransformer : IHl7ToJsonTransformer
{
    public string MessageType => "ADT^A01";

    public JsonElement Transform(string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse HL7 message
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A01 adt)
        {
            throw new ArgumentException("Expected ADT_A01 message.");
        }

        // 2. Extract patient information
        var pid = adt.PID;

        var patient = new PatientPayloadDto
        {
            // PID-3: Patient ID
            SourcePatientId =
                pid.GetPatientIdentifierList(0)?.IDNumber?.Value ?? "",

            // PID-5: Patient name
            FirstName =
                pid.GetPatientName(0)?.GivenName?.Value ?? "",

            LastName =
                pid.GetPatientName(0)?.FamilyName?.Surname?.Value ?? "",

            // PID-7: Date of birth
            DateOfBirth =
                ParseDateOfBirth(pid.DateTimeOfBirth?.Time?.Value),

            // PID-8: Gender
            Gender =
                pid.AdministrativeSex?.Value,

            // PID-11: Address
            Address =
                pid.GetPatientAddress(0)?.StreetAddress
                    ?.StreetOrMailingAddress?.Value,

            // PID-13: Phone
            PhoneNumber =
                pid.GetPhoneNumberHome(0)?.TelephoneNumber?.Value
        };
        Console.WriteLine("PID : " + patient.SourcePatientId);
        // 3. Extract visit information
        var pv1 = adt.PV1;

        // PV1-2: Patient class
        patient.PatientClass = pv1.PatientClass?.Value switch
        {
            "I" => "InPatient",
            "O" => "OutPatient",
            "E" => "Emergency",
            "P" => "Preadmit",
            null or "" => "",
            var code => throw new ArgumentException(
                $"Unsupported patient class: {code}")
        };

        // PV1-3: Assigned location
        var location = pv1.AssignedPatientLocation;

        var locationParts = new[]
        {
            location?.PointOfCare?.Value,
            location?.Room?.Value,
            location?.Bed?.Value,
            location?.Facility?.NamespaceID?.Value
        };

        patient.AssignedLocation =
            locationParts.All(string.IsNullOrWhiteSpace)
                ? null
                : string.Join("^", locationParts.Select(x => x ?? ""));

        // PV1-7: Attending doctor
        patient.DoctorExternalId =
            pv1.GetAttendingDoctor(0)?.IDNumber?.Value ?? "";

        // PV1-19: Visit number
        patient.VisitNumber =
            pv1.VisitNumber?.IDNumber?.Value;

       
        // 4. Extract message ID from MSH-10
        var result = new IntegrationRequestDto
        {
            MessageId = adt.MSH.MessageControlID.Value ?? "",
            MessageType = MessageType,
            Patient = patient
        };

        // 5. Convert DTO to JSON
        Console.WriteLine(
            $"TRANSFORMER EXTRACTED ID: [{patient.SourcePatientId}]");
        Console.WriteLine(JsonSerializer.SerializeToElement(result));
        return JsonSerializer.SerializeToElement(result);
    }

    private static DateOnly? ParseDateOfBirth(string? value)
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