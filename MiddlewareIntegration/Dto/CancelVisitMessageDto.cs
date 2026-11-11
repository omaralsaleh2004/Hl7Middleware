namespace MiddlewareIntegration.Dto
{
    public class CancelVisitMessageDto
    {
        public string MessageType { get; set; } = string.Empty;

        public CancelVisitPayloadDto? Payload { get; set; }
    }
}
