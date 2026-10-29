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

    }
}
