using System.Text.Json;
using MiddlewareIntegration.Mapping;
using MiddlewareIntegration.Mapping.Models;
using MiddlewareIntegration.Transformers.Interfaces;

namespace MiddlewareIntegration.Transformers;

public abstract class JsonToHl7Transformer<TCanonical>
    : IJsonToHl7Transformer
    where TCanonical : new()
{
    public abstract string MessageType { get; }

    public string Transform(
        JsonElement json,
        MappingConfiguration configuration,
        JsonMappingEngine mappingEngine)
    {
        var canonical = mappingEngine.Map<TCanonical>(
            json,
            configuration);

        return TransformCanonical(canonical);
    }

    protected abstract string TransformCanonical(
        TCanonical canonical);
}