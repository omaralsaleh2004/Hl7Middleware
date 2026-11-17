using System.Text.Json;
using MiddlewareIntegration.Mapping;
using MiddlewareIntegration.Mapping.Models;

namespace MiddlewareIntegration.Transformers.Interfaces;

public interface IJsonToHl7Transformer
{
    string MessageType { get; }

    string Transform(
        JsonElement json,
        MappingConfiguration configuration,
        JsonMappingEngine mappingEngine);
}