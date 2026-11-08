namespace MiddlewareIntegration.Dto
{
    public class UpdatePatientMessageDto
    {
        public string MessageType { get; set; } = "ADT^A08";

        public UpdatePatientPayloadDto Payload { get; set; } = new();
    }
}
