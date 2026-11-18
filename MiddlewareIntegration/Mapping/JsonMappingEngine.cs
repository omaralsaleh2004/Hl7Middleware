
using MiddlewareIntegration.Mapping.Models;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MiddlewareIntegration.Mapping;

public class JsonMappingEngine
{
    // JSON → Canonical
    public T Map<T>(
        JsonElement source,
        MappingConfiguration configuration)
        where T : new()
    {
        var destination = new T();

        var destinationType = typeof(T);

        foreach (var field in configuration.Fields)
        {
            var property = destinationType.GetProperty(
                field.DestinationField,
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.IgnoreCase);

            if (property == null || !property.CanWrite)
            {
                throw new InvalidOperationException(
                    $"Destination property '{field.DestinationField}' " +
                    $"was not found in {destinationType.Name}.");
            }

            if (!TryGetJsonValue(
                    source,
                    field.SourceField,
                    out var jsonValue))
            {
                continue;
            }

            if (jsonValue.ValueKind == JsonValueKind.Null)
                continue;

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

    // Canonical → JSON
    public JsonElement MapToJson(
        object source,
        MappingConfiguration configuration)
    {
        var result = new Dictionary<string, object?>();

        var sourceType = source.GetType();

        foreach (var field in configuration.Fields)
        {
            var property = sourceType.GetProperty(
                field.SourceField,
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.IgnoreCase);

            if (property == null)
            {
                var availableProperties = string.Join(
                    ", ",
                    sourceType.GetProperties()
                        .Select(p => p.Name));

                throw new InvalidOperationException(
                    $"Source property '{field.SourceField}' " +
                    $"was not found in {sourceType.Name}. " +
                    $"Available properties: {availableProperties}");
            }

            var value = property.GetValue(source);

            SetNestedValue(
                result,
                field.DestinationField,
                value);
        }

        var options = new JsonSerializerOptions(
            JsonSerializerDefaults.Web);

        options.Converters.Add(new JsonStringEnumConverter());

        return JsonSerializer.SerializeToElement(result, options);
    }

    // Creates nested JSON objects from destination paths.
    private static void SetNestedValue(
        Dictionary<string, object?> destination,
        string path,
        object? value)
    {
        var segments = path.Split('.');
        var current = destination;

        for (int i = 0; i < segments.Length - 1; i++)
        {
            var segment = segments[i];

            if (!current.TryGetValue(segment, out var nested))
            {
                var newNested = new Dictionary<string, object?>();

                current[segment] = newNested;
                current = newNested;
            }
            else
            {
                current = (Dictionary<string, object?>)nested!;
            }
        }

        current[segments[^1]] = value;
    }

    // Reads nested JSON properties using paths.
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
