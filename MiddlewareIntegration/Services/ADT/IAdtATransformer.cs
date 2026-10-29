using MiddlewareIntegration.Dto;

namespace MiddlewareIntegration.Services.ADT
{
    public interface IAdtATransformer
    {
        string Transform(string messageType, IntegrationRequestDto request);
    }
}
