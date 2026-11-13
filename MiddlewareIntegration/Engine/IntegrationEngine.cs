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
       string messageType,
       JsonElement payload)
    {
        Console.WriteLine("Payload: " + payload);

        // 1. Transform JSON into HL7.
        var hl7Message =
            _router.TransformJsonToHl7(messageType, payload);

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

        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        var msh = (NHapi.Model.V251.Segment.MSH)
            parsedMessage.GetStructure("MSH");

        var messageId = msh.MessageControlID.Value;
        var messageType =
            $"{msh.MessageType.MessageCode.Value}^" +
            $"{msh.MessageType.TriggerEvent.Value}";

        var json = _router.TransformHl7ToJson(hl7Message);

        Console.WriteLine("Josn : " + json);

        var destinationPath = GetDestination(messageType);
        var destination =
            _configuration["IntegrationEndpoints:NonHl7System"]!;

        var response = await _sender.SendJsonAsync(
            $"{destination}{destinationPath}",
            json);

        Console.WriteLine("Response :" + response);

        var responseBody = await response.Content.ReadAsStringAsync();

        var system1Result =
       JsonSerializer.Deserialize<System1ResponseDto>(
           responseBody,
           new JsonSerializerOptions(
               JsonSerializerDefaults.Web));

        if (!response.IsSuccessStatusCode ||
       system1Result == null ||
       !system1Result.Success)
        {
            return _ackFactory.Create(
                messageId,
                messageType,
                "AE",
                system1Result?.Message ?? "System1 processing failed.");
        }

        return _ackFactory.Create(
       messageId,
       messageType,
       "AA",
       system1Result.Message);
    }


    public string GetDestination(string messageType)
    {
        return messageType switch
        {
            "ADT^A01" => "/api/Patients/from-hl7",
            "ADT^A02" => "/api/Patients/transfer/from-hl7",
            "ADT^A04" => "/api/Patients/register/from-hl7",
            "ADT^A03" => "/api/Patients/discharge/from-hl7",
            "ADT^A06" => "/api/Patients/change-class/from-hl7",
            "ADT^A07" => "/api/Patients/change-class-to-outpatient/from-hl7",
            "ADT^A11" => "/api/Patients/cancel-admission/from-hl7",
            "ADT^A12" => "/api/Patients/cancel-transfer/from-hl7",
            "ADT^A13" => "/api/Patients/cancel-discharge/from-hl7",
            "ADT^A08" => "/api/Patients/update/from-hl7",
            "ORM^O01" => "/api/Orders/from-hl7",
            "ORU^R01" => "/api/Results/from-hl7",

            _ => throw new NotSupportedException(
                $"Message type {messageType} is not supported.")
        };
    }
}