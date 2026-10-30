namespace MiddlewareIntegration.Dto
{
    public class IntegrationResponseDto
    {
        public IntegrationStatus Status { get; set; }
        public string Message { get; set; }
        public string MessageId { get; set; }
        public string? AckCode { get; set; }
    }
}
