using System.Globalization;
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.HL7ToCanonical.ADT;

public class AdtA04ToCanonicalTransformer
    : Hl7ToCanonicalTransformer<CanonicalAdtA04>
{
    public override string MessageType => "ADT^A04";

    public override CanonicalAdtA04 TransformToCanonical(
        string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A01 adt)
        {
            throw new ArgumentException(
                "Expected ADT_A01 message structure.");
        }

        var pid = adt.PID;
        var pv1 = adt.PV1;

        var patientClass = pv1.PatientClass?.Value switch
        {
            "O" => MiddlewareIntegration.Dto.PatientClass.OutPatient,
            "E" => MiddlewareIntegration.Dto.PatientClass.Emergency,

            var code => throw new ArgumentException(
                $"Unsupported patient class for ADT^A04: {code}")
        };

        var location = pv1.AssignedPatientLocation;

        var locationParts = new[]
        {
            location?.PointOfCare?.Value,
            location?.Room?.Value,
            location?.Bed?.Value,
            location?.Facility?.NamespaceID?.Value
        };

        var assignedLocation =
            locationParts.All(string.IsNullOrWhiteSpace)
                ? null
                : string.Join("^", locationParts.Select(x => x ?? ""));

        return new CanonicalAdtA04
        {
            MessageId = adt.MSH.MessageControlID.Value ?? "",

            SourcePatientId =
                pid.GetPatientIdentifierList(0)?.IDNumber?.Value ?? "",

            FirstName =
                pid.GetPatientName(0)?.GivenName?.Value ?? "",

            LastName =
                pid.GetPatientName(0)?.FamilyName?.Surname?.Value ?? "",

            DateOfBirth = ParseDateOfBirth(
                pid.DateTimeOfBirth?.Time?.Value),

            Gender = pid.AdministrativeSex?.Value,

            Address =
                pid.GetPatientAddress(0)?.StreetAddress
                    ?.StreetOrMailingAddress?.Value,

            PhoneNumber =
                pid.GetPhoneNumberHome(0)?.TelephoneNumber?.Value,

            PatientClass = patientClass,
            AssignedLocation = assignedLocation,

            DoctorExternalId =
                pv1.GetAttendingDoctor(0)?.IDNumber?.Value ?? "",

            VisitNumber = pv1.VisitNumber?.IDNumber?.Value
        };
    }

    private static DateOnly? ParseDateOfBirth(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 8)
            return null;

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