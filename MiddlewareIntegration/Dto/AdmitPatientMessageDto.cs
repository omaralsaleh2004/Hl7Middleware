using MiddlewareIntegration.Dto;

namespace MiddlewareIntegration.Dto
{
    public class AdmitPatientMessageDto
    {
        public string MessageType { get; set; } = "ADT^A01";

        public AdmitPatientPayloadDto Payload { get; set; } = new();
    }
}
