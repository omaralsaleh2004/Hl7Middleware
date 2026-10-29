namespace MiddlewareIntegration.Dto
{
    public class IntegrationRequestDto
    {
        public string MessageId { get; set; } = "";

        //example: "ADT^01"
        public string MessageType { get; set; } = "";

        public PatientPayloadDto Patient { get; set; } = new();


    }
}
