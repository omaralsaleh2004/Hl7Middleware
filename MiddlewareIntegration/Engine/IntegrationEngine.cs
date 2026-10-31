using MiddlewareIntegration.Communication;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Hl7ToJson;
using System.Text.Json;

namespace MiddlewareIntegration.Engine;

public class IntegrationEngine
{
    private readonly MessageRouter _router;
    private readonly IntegrationSender _sender;
    private readonly IConfiguration _configuration;

    private readonly AdtAckTransformer _ackTransformer;

    public IntegrationEngine(
        MessageRouter router,
        IntegrationSender sender,
        IConfiguration configuration,
        AdtAckTransformer ackTransformer)
    {
        _router = router;
        _sender = sender;
        _configuration = configuration;
        _ackTransformer = ackTransformer;
    }

    // System 1 JSON → System 2 HL7
    public async Task<AckJsonResponse> ProcessJsonAsync(
           string messageType,
           JsonElement payload)
    {
        var hl7Message =
            _router.TransformJsonToHl7(messageType, payload);

        var destination =
            _configuration["IntegrationEndpoints:Hl7System"];

        var response = await _sender.SendHl7Async(
            $"{destination}/api/hl7/messages",
            hl7Message);

        var ack = await response.Content.ReadAsStringAsync();

        Console.WriteLine("ACK : " + ack);
        Console.WriteLine($"Transformer null: {_ackTransformer == null}");
        Console.WriteLine($"ACK length: {ack?.Length}");
        // 4. HL7 ACK → JSON
        var jsonResponse = _ackTransformer.Transform(ack);

        var AckJsonResponse = new AckJsonResponse
        {
            Status = jsonResponse.Status,
            Message = jsonResponse.Message
        };

        Console.WriteLine(AckJsonResponse);
        return AckJsonResponse;
    }

    // System 2 HL7 → System 1 JSON
    public async Task<HttpResponseMessage> ProcessHl7Async(
        string hl7Message)
    {
        var json = _router.TransformHl7ToJson(hl7Message);

        var destination =
            _configuration["IntegrationEndpoints:NonHl7System"];

        return await _sender.SendJsonAsync(
            $"{destination}/api/Patients/from-hl7",
            json);
    }
}