using System.Text.Json;
using MiddlewareIntegration.Mapping.Models;

namespace MiddlewareIntegration.Mapping;

public class MappingConfigurationLoader
{
    public MappingConfiguration Load(string filePath)
    {
        var json = File.ReadAllText(filePath);

        var configuration =
            JsonSerializer.Deserialize<MappingConfiguration>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

        return configuration
            ?? throw new InvalidOperationException(
                "Failed to load mapping configuration.");
    }
}