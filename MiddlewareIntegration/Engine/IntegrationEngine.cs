
using MiddlewareIntegration.Communication;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Factories;
using MiddlewareIntegration.Messaging;
using MiddlewareIntegration.Models;
using MiddlewareIntegration.Services;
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

    private readonly IntegrationAuditService _auditService;

    private readonly Hl7AckFactory _ackFactory;
    private readonly RabbitMqPublisher _publisher;

    public IntegrationEngine(
        MessageRouter router,
        IntegrationSender sender,
        IConfiguration configuration,
        AdtAckTransformer ackTransformer,
        Hl7AckFactory ackFactory,
        RabbitMqPublisher publisher,
        IntegrationAuditService auditService)
    {
        _router = router;
        _sender = sender;
        _configuration = configuration;
        _ackTransformer = ackTransformer;
        _ackFactory = ackFactory;
        _publisher = publisher;
        _auditService = auditService;
    }

    // System 1 JSON → System 2 HL7

    public async Task<IntegrationResponseDto> ProcessJsonAsync(
        string sourceSystem,
        string messageType,
        JsonElement payload)
    {
        Console.WriteLine("Payload: " + payload);

        var messageId = payload.TryGetProperty("messageId", out var id)
            ? id.GetString() ?? ""
            : "";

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
                MessageId = messageId,
                Message = "Unknown or unregistered source system.",
                Status = IntegrationStatus.Failed,
                AckCode = "AE"
            };
        }

        IntegrationAudit? audit = null;

        try
        {
            // 1. Create audit record.
            audit = await _auditService.CreateAsync(
                messageId,
                messageType,
                sourceSystem,
                _configuration["IntegrationEndpoints:Hl7System"] ?? "System2",
                "JSON → HL7");

            // 2. Transform JSON into HL7.
            var hl7Message = _router.TransformJsonToHl7(
                sourceSystem,
                messageType,
                payload);

            var messageFamily = messageType.Split('^')[0]
             .ToLowerInvariant();

            var queueName = $"system2-{messageFamily}-hl7";

            // 3. Publish HL7 to RabbitMQ.
            await _publisher.PublishAsync(
                queueName,
                hl7Message);

            Console.WriteLine($"HL7 message published to {queueName}.");

            // 4. Update audit status.
            await _auditService.UpdateStatusAsync(
            messageId,
             IntegrationStatus.Pending);

            return new IntegrationResponseDto
            {
                MessageId = messageId,
                Message = "Message accepted by Middleware and queued for System2.",
                Status = IntegrationStatus.Pending,
                AckCode = ""
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine("JSON integration error: " + ex.Message);

            if (audit != null)
            {
                await _auditService.UpdateStatusAsync(
                           messageId,
                            IntegrationStatus.Failed,
                     ex.Message);
            }

            return new IntegrationResponseDto
            {
                MessageId = messageId,
                Message = "Message processing failed: " + ex.Message,
                Status = IntegrationStatus.Failed,
                AckCode = "AE"
            };
        }
    }


    // System 2 HL7 → System 1 JSON

    public async Task<string> ProcessHl7Async(string hl7Message)
    {
        // 1. Parse the incoming HL7 message.
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        var msh = (NHapi.Model.V251.Segment.MSH)
            parsedMessage.GetStructure("MSH");

        var messageId = msh.MessageControlID.Value ?? "UNKNOWN";

        var messageType =
            $"{msh.MessageType.MessageCode.Value}^" +
            $"{msh.MessageType.TriggerEvent.Value}";

        var messageFamily = messageType.Split('^')[0]
            .ToLowerInvariant();

        // 2. Extract destination system from MSH-3.
        var destinationSystem =
            msh.SendingApplication.NamespaceID.Value?.Trim();

        Console.WriteLine(
            "Destination System is: " + destinationSystem);

        // 3. Validate destination system.
        var registeredSystems = _configuration
            .GetSection("IntegrationEndpoints:NonHl7Systems");

        if (string.IsNullOrWhiteSpace(destinationSystem) ||
            !registeredSystems.Exists() ||
            !registeredSystems.GetChildren().Any(system =>
                system.Key.Equals(
                    destinationSystem,
                    StringComparison.OrdinalIgnoreCase)))
        {
            // Create a failed audit record for the rejected message.
            await _auditService.CreateAsync(
                messageId,
                messageType,
                "System2",
                destinationSystem ?? "Unknown",
                "HL7 → JSON");

            await _auditService.UpdateStatusAsync(
                messageId,
                IntegrationStatus.Failed,
                "Missing or unknown destination system in MSH-3.");

            return _ackFactory.Create(
                messageId,
                messageType,
                "AR",
                "Missing or unknown destination system.");
        }

        // 4. Create audit record.
        await _auditService.CreateAsync(
            messageId,
            messageType,
            "System2",
            destinationSystem,
            "HL7 → JSON");

        try
        {
            // 5. Transform HL7 → Canonical → destination-specific JSON.
            var json = _router.TransformHl7ToJson(
                destinationSystem,
                hl7Message);

            Console.WriteLine("JSON: " + json.GetRawText());

            var queueName =
                 $"{destinationSystem.ToLowerInvariant()}-{messageFamily}-json";

            // 6. Publish JSON to the destination queue.
            await _publisher.PublishAsync(
                queueName,
                json.GetRawText());

            Console.WriteLine(
                $"JSON message published for {destinationSystem}.");

            // Message is queued, but destination processing is not confirmed yet.
            return _ackFactory.Create(
                messageId,
                messageType,
                "AA",
                $"Message accepted by Middleware and queued for {destinationSystem}.");
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                "HL7 integration error: " + ex.Message);

            await _auditService.UpdateStatusAsync(
                messageId,
                IntegrationStatus.Failed,
                ex.Message);

            return _ackFactory.Create(
                messageId,
                messageType,
                "AE",
                "Message processing failed: " + ex.Message);
        }
    }

}
