
using MiddlewareIntegration.Mapping;
using MiddlewareIntegration.Transformers;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Segment;
using System.Text.Json;

namespace MiddlewareIntegration.Engine;

public class MessageRouter
{
    private readonly Dictionary<string, IJsonToHl7Transformer>
        _jsonToHl7Transformers;

    private readonly Dictionary<string, IHl7ToJsonTransformer>
        _hl7ToJsonTransformers;

    private readonly JsonMappingEngine _mappingEngine;
    private readonly MappingConfigurationLoader _configurationLoader;

    public MessageRouter(
        IEnumerable<IJsonToHl7Transformer> jsonToHl7Transformers,
        IEnumerable<IHl7ToJsonTransformer> hl7ToJsonTransformers,
        JsonMappingEngine mappingEngine,
        MappingConfigurationLoader configurationLoader)
    {
        _jsonToHl7Transformers = jsonToHl7Transformers.ToDictionary(
            x => x.MessageType,
            StringComparer.OrdinalIgnoreCase);

        _hl7ToJsonTransformers = hl7ToJsonTransformers.ToDictionary(
            x => x.MessageType,
            StringComparer.OrdinalIgnoreCase);

        _mappingEngine = mappingEngine;
        _configurationLoader = configurationLoader;
    }

    // JSON → Canonical Model → HL7
    public string TransformJsonToHl7(
        string sourceSystem,
        string messageType,
        JsonElement payload)
    {
        // 1. Find the appropriate HL7 transformer.
        if (!_jsonToHl7Transformers.TryGetValue(
                messageType, out var transformer))
        {
            throw new NotSupportedException(
                $"No JSON-to-HL7 transformer registered for {messageType}");
        }

        // 2. Build the mapping configuration file path.
        var fileName =
            $"{sourceSystem}{messageType.Replace("^", "")}Mapping.json";

        var configPath = Path.Combine(
            AppContext.BaseDirectory,
            "Mapping",
            "Configurations",
            fileName);

        // 3. Load the source system's mapping configuration.
        var configuration = _configurationLoader.Load(configPath);

        // 4. Map JSON into the transformer's own canonical model
        // and generate HL7.
        return transformer.Transform(
            payload,
            configuration,
            _mappingEngine);
    }

    // HL7 → JSON
    public JsonElement TransformHl7ToJson(string hl7Message)
    {
        var parser = new PipeParser();
        var message = parser.Parse(hl7Message);

        var msh = (MSH)message.GetStructure("MSH");

        var messageType =
            $"{msh.MessageType.MessageCode.Value}^" +
            $"{msh.MessageType.TriggerEvent.Value}";

        if (!_hl7ToJsonTransformers.TryGetValue(
                messageType, out var transformer))
        {
            throw new NotSupportedException(
                $"No HL7-to-JSON transformer registered for {messageType}");
        }

        return transformer.Transform(hl7Message);
    }
}
