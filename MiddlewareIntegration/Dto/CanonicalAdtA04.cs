
using MiddlewareIntegration.Dto;

namespace MiddlewareIntegration.CanonicalModels.ADT;

public class CanonicalAdtA04
{
    // Message information
    public string MessageId { get; set; } = "";

    // Patient information
    public string SourcePatientId { get; set; } = "";

    public string FirstName { get; set; } = "";

    public string LastName { get; set; } = "";

    public DateOnly? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }

    // Visit information
    public string DoctorExternalId { get; set; } = "";

    public PatientClass PatientClass { get; set; }

    public string? AssignedLocation { get; set; }

    public string? VisitNumber { get; set; }
}
