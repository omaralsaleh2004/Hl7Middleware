using MiddlewareIntegration.Mapping;
using MiddlewareIntegration.Transformers;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Segment;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MiddlewareIntegration.Engine;

public class MessageRouter
{
    private readonly Dictionary<string, IJsonToHl7Transformer>
        _jsonToHl7Transformers;

    private readonly Dictionary<string, IHl7ToJsonTransformer>
        _hl7ToJsonTransformers;

    private readonly Dictionary<string, IHl7ToCanonicalTransformer>
        _hl7ToCanonicalTransformers;

    private readonly JsonMappingEngine _mappingEngine;
    private readonly MappingConfigurationLoader _configurationLoader;

    public MessageRouter(
        IEnumerable<IJsonToHl7Transformer> jsonToHl7Transformers,
        IEnumerable<IHl7ToJsonTransformer> hl7ToJsonTransformers,
        IEnumerable<IHl7ToCanonicalTransformer> hl7ToCanonicalTransformers,
        JsonMappingEngine mappingEngine,
        MappingConfigurationLoader configurationLoader)
    {
        _jsonToHl7Transformers = jsonToHl7Transformers.ToDictionary(
            x => x.MessageType,
            StringComparer.OrdinalIgnoreCase);

        _hl7ToJsonTransformers = hl7ToJsonTransformers.ToDictionary(
            x => x.MessageType,
            StringComparer.OrdinalIgnoreCase);

        _hl7ToCanonicalTransformers =
            hl7ToCanonicalTransformers.ToDictionary(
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
        if (!_jsonToHl7Transformers.TryGetValue(
                messageType, out var transformer))
        {
            throw new NotSupportedException(
                $"No JSON-to-HL7 transformer registered for {messageType}");
        }

        var fileName =
            $"{sourceSystem}{messageType.Replace("^", "")}Mapping.json";

        var configPath = Path.Combine(
            AppContext.BaseDirectory,
            "Mapping",
            "Configurations",
            fileName);

        var configuration = _configurationLoader.Load(configPath);

        return transformer.Transform(
            payload,
            configuration,
            _mappingEngine);
    }

    // HL7 → Canonical Model
    public object TransformHl7ToCanonical(string hl7Message)
    {
        var parser = new PipeParser();
        var message = parser.Parse(hl7Message);

        var msh = (MSH)message.GetStructure("MSH");

        var messageType =
            $"{msh.MessageType.MessageCode.Value}^" +
            $"{msh.MessageType.TriggerEvent.Value}";

        if (!_hl7ToCanonicalTransformers.TryGetValue(
                messageType, out var transformer))
        {
            throw new NotSupportedException(
                $"No HL7-to-canonical transformer registered for {messageType}");
        }

        return transformer.TransformToCanonicalObject(hl7Message);
    }

    // NEW: HL7 → Canonical Model → Destination JSON
    public JsonElement TransformHl7ToJson(
        string destinationSystem,
        string hl7Message)
    {
        var parser = new PipeParser();
        var message = parser.Parse(hl7Message);

        var msh = (MSH)message.GetStructure("MSH");

        var messageType =
            $"{msh.MessageType.MessageCode.Value}^" +
            $"{msh.MessageType.TriggerEvent.Value}";

        // 1. Find the HL7-to-canonical transformer.
        if (!_hl7ToCanonicalTransformers.TryGetValue(
                messageType, out var transformer))
        {
            throw new NotSupportedException(
                $"No HL7-to-canonical transformer registered for {messageType}");
        }

        // 2. Convert HL7 into a canonical model.
        var canonical = transformer.TransformToCanonicalObject(hl7Message);

        // 3. Load the destination-specific outbound mapping.
        var fileName =
            $"{destinationSystem}{messageType.Replace("^", "")}OutboundMapping.json";

        var configPath = Path.Combine(
            AppContext.BaseDirectory,
            "Mapping",
            "Configurations",
            fileName);

        var configuration = _configurationLoader.Load(configPath);

        // 4. Convert canonical model into destination JSON.
        var mappedJson = _mappingEngine.MapToJson(
            canonical,
            configuration);

        // 5. Add the message type separately.
        var jsonObject = JsonNode.Parse(mappedJson.GetRawText())!.AsObject();

        jsonObject["messageType"] = messageType;

        return JsonSerializer.SerializeToElement(jsonObject);
    }

    // OLD: HL7 → JSON (keep until the new path is tested)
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