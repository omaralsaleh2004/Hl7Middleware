namespace MiddlewareIntegration.Dto
{
    public class PatientPayloadDto
    {
        public string SourcePatientId { get; set; } = "";

        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";

        public DateOnly? DateOfBirth { get; set; }

        public string? Gender { get; set; }

        public string? Address { get; set; }

        public string? PhoneNumber { get; set; }

        // Visit information
        public string DoctorExternalId { get; set; } = string.Empty;
        public string PatientClass { get; set; } = string.Empty;
        public string? AssignedLocation { get; set; }
        public string? VisitNumber { get; set; }

    }
}
