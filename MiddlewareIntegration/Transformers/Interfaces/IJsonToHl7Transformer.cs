using System.Text.Json;

namespace MiddlewareIntegration.Transformers.Interfaces
{
    public interface IJsonToHl7Transformer
    {
        string MessageType { get; }

        string Transform(JsonElement json);
    }
}
