
using MiddlewareIntegration.Mapping.Models;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MiddlewareIntegration.Mapping;

public class JsonMappingEngine
{
    public T Map<T>(
        JsonElement source,
        MappingConfiguration configuration)
        where T : new()
    {
        var destination = new T();

        var destinationType = typeof(T);

        foreach (var field in configuration.Fields)
        {
            // Find the destination property in the canonical model.
            var property = destinationType.GetProperty(
                field.DestinationField,
                BindingFlags.Public | BindingFlags.Instance |
                BindingFlags.IgnoreCase);

            if (property == null || !property.CanWrite)
            {
                throw new InvalidOperationException(
                    $"Destination property '{field.DestinationField}' " +
                    $"was not found in {destinationType.Name}.");
            }

            // Find the source value using its JSON path.
            if (!TryGetJsonValue(
                    source,
                    field.SourceField,
                    out var jsonValue))
            {
                continue;
            }

            if (jsonValue.ValueKind == JsonValueKind.Null)
                continue;

            // Convert JSON value to the destination property type.
            var options = new JsonSerializerOptions(
      JsonSerializerDefaults.Web);

            options.Converters.Add(new JsonStringEnumConverter());

            var value = JsonSerializer.Deserialize(
                jsonValue.GetRawText(),
                property.PropertyType,
                options);

            property.SetValue(destination, value);
        }

        return destination;
    }

    private static bool TryGetJsonValue(
        JsonElement source,
        string path,
        out JsonElement result)
    {
        result = source;

        foreach (var segment in path.Split('.'))
        {
            if (result.ValueKind != JsonValueKind.Object ||
                !result.TryGetProperty(segment, out result))
            {
                return false;
            }
        }

        return true;
    }
}
