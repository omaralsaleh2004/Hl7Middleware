
using MiddlewareIntegration.Communication;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Factories;
using MiddlewareIntegration.Messaging;
using MiddlewareIntegration.Transformers.Hl7ToJson;
using NHapi.Base.Parser;
using System.Text.Json;

namespace MiddlewareIntegration.Engine;

public class IntegrationEngine
{
    private readonly MessageRouter _router;
    private readonly IntegrationSender _sender;
    private readonly IConfiguration _configuration;

    private readonly AdtAckTransformer _ackTransformer;

    private readonly Hl7AckFactory _ackFactory;
    private readonly RabbitMqPublisher _publisher;

    public IntegrationEngine(
        MessageRouter router,
        IntegrationSender sender,
        IConfiguration configuration,
        AdtAckTransformer ackTransformer,
        Hl7AckFactory ackFactory,
        RabbitMqPublisher publisher)
    {
        _router = router;
        _sender = sender;
        _configuration = configuration;
        _ackTransformer = ackTransformer;
        _ackFactory = ackFactory;
        _publisher = publisher;
    }

    // System 1 JSON → System 2 HL7
    public async Task<IntegrationResponseDto> ProcessJsonAsync(
        string sourceSystem,
        string messageType,
        JsonElement payload)
    {
        Console.WriteLine("Payload: " + payload);

        // 1. Transform JSON into HL7.
        var hl7Message = _router.TransformJsonToHl7(
            sourceSystem,
            messageType,
            payload);

        // 2. Publish HL7 to RabbitMQ.
        await _publisher.PublishAsync(
            "hl7-queue",
            hl7Message);

        Console.WriteLine("HL7 message published to hl7-queue.");

        // 3. Return Pending to System1.
        return new IntegrationResponseDto
        {
            MessageId = payload.GetProperty("messageId").GetString() ?? "",
            Message = "Message accepted by Middleware and queued for System2.",
            Status = IntegrationStatus.Pending,
            AckCode = ""
        };
    }

    // System 2 HL7 → System 1 JSON
    public async Task<string> ProcessHl7Async(
        string hl7Message)
    {
        // 1. Parse the incoming HL7 message.
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        var msh = (NHapi.Model.V251.Segment.MSH)
            parsedMessage.GetStructure("MSH");

        var messageId = msh.MessageControlID.Value;

        var messageType =
            $"{msh.MessageType.MessageCode.Value}^" +
            $"{msh.MessageType.TriggerEvent.Value}";

        // 2. Transform HL7 → Canonical → System1 JSON.
        var json = _router.TransformHl7ToJson(
            "System1",
            hl7Message);

        Console.WriteLine("JSON: " + json.GetRawText());

        // 3. Publish JSON to System1's queue.
        await _publisher.PublishAsync(
            "json-queue",
            json.GetRawText());

        Console.WriteLine("JSON message published to json-queue.");

        // 4. Return HL7 ACK to System2.
        return _ackFactory.Create(
            messageId,
            messageType,
            "AA",
            "Message accepted by Middleware and queued for System1.");
    }
}
