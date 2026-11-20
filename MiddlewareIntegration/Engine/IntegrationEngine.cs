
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

        var registeredSystems = _configuration
        .GetSection("IntegrationEndpoints:NonHl7Systems");

        if (!registeredSystems.Exists() ||
            !registeredSystems.GetChildren()
                .Any(system => system.Key.Equals(
                    sourceSystem,
                    StringComparison.OrdinalIgnoreCase)))
        {
            return new IntegrationResponseDto
            {
                MessageId = payload.GetProperty("messageId").GetString() ?? "",
                Message = "Unknown or unregistered source system.",
                Status = IntegrationStatus.Failed,
                AckCode = "AE"
            };
        }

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
    public async Task<string> ProcessHl7Async(string hl7Message)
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

        // 2. Extract destination system from MSH-3.
        var destinationSystem =
            msh.SendingApplication.NamespaceID.Value?.Trim();

        Console.WriteLine(
            "Destination System is: " + destinationSystem);

        // 3. Validate destination system.
        var registeredSystems = _configuration
            .GetSection("IntegrationEndpoints:NonHl7Systems");

        if (string.IsNullOrWhiteSpace(destinationSystem) ||
            !registeredSystems.GetChildren().Any(system =>
                system.Key.Equals(
                    destinationSystem,
                    StringComparison.OrdinalIgnoreCase)))
        {
            return _ackFactory.Create(
                messageId,
                messageType,
                "AR",
                "Missing or unknown destination system.");
        }

        // 4. Transform HL7 → Canonical → destination-specific JSON.
        var json = _router.TransformHl7ToJson(
            destinationSystem,
            hl7Message);

        Console.WriteLine("JSON: " + json.GetRawText());

        var queueName = $"{destinationSystem.ToLowerInvariant()}-json-queue";
        // 5. Publish JSON to the JSON queue.
        await _publisher.PublishAsync(
            queueName,
            json.GetRawText());

        Console.WriteLine(
            $"JSON message published for {destinationSystem}.");

        // 6. Return HL7 ACK.
        return _ackFactory.Create(
            messageId,
            messageType,
            "AA",
            $"Message accepted by Middleware and queued for {destinationSystem}.");
    }
}
