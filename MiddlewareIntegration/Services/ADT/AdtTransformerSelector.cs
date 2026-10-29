using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers;

namespace MiddlewareIntegration.Services.ADT
{
    public class AdtTransformerSelector : IAdtATransformer
    {
        private readonly Dictionary<
        string,
         IJsonToHl7Transformer<IntegrationRequestDto>> _transformers;

        public AdtTransformerSelector(
      IEnumerable<IJsonToHl7Transformer<IntegrationRequestDto>>
          transformers)
        {
            _transformers = transformers.ToDictionary(
                transformer => transformer.MessageType,
                StringComparer.OrdinalIgnoreCase);
        }

        public string Transform(
      string messageType,
      IntegrationRequestDto request)
        {
            if (!_transformers.TryGetValue(
                    messageType, out var transformer))
            {
                throw new ArgumentException(
                    $"Unsupported ADT message type: {messageType}");
            }

            return transformer.Transform(request);
        }
    }
}
