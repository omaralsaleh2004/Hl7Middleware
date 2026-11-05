using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using System.Text.Json;

namespace MiddlewareIntegration.Engine;

public class MessageRouter
{
    private readonly Dictionary<string, IJsonToHl7Transformer>
        _jsonToHl7Transformers;

    private readonly Dictionary<string, IHl7ToJsonTransformer>
        _hl7ToJsonTransformers;

    public MessageRouter(
        IEnumerable<IJsonToHl7Transformer> jsonToHl7Transformers,
        IEnumerable<IHl7ToJsonTransformer> hl7ToJsonTransformers)
    {
        _jsonToHl7Transformers = jsonToHl7Transformers.ToDictionary(
            x => x.MessageType,
            StringComparer.OrdinalIgnoreCase);

        _hl7ToJsonTransformers = hl7ToJsonTransformers.ToDictionary(
            x => x.MessageType,
            StringComparer.OrdinalIgnoreCase);
    }

    public string TransformJsonToHl7(
        string messageType,
        JsonElement payload)
    {
        if (!_jsonToHl7Transformers.TryGetValue(
                messageType, out var transformer))
        {
            throw new NotSupportedException(
                $"No JSON-to-HL7 transformer registered for {messageType}");
        }

        return transformer.Transform(payload);
    }

    public JsonElement TransformHl7ToJson(string hl7Message)
    {
        var parser = new NHapi.Base.Parser.PipeParser();
        var message = parser.Parse(hl7Message);

        var msh = (NHapi.Model.V251.Segment.MSH)
            message.GetStructure("MSH");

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