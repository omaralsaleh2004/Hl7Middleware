using System.Text.Json;

namespace MiddlewareIntegration.Transformers.Interfaces
{
    public interface IHl7ToJsonTransformer
    {
        string MessageType { get; }
        JsonElement Transform(string hl7Message);
    }
}
