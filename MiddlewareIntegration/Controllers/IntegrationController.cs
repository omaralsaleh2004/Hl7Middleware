
using Microsoft.AspNetCore.Mvc;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Engine;
using MiddlewareIntegration.Factories;
using NHapi.Base.Parser;
using NHapi.Model.V251.Segment;
using System.Text.Json;

namespace MiddlewareIntegration.Controllers;

[ApiController]
[Route("api/integration")]
public class IntegrationController : ControllerBase
{
    private readonly IntegrationEngine _engine;

    public IntegrationController(IntegrationEngine engine)
    {
        _engine = engine;
    }

    // System 1 JSON → Middleware → System 2 HL7
    [HttpPost("json")]
    [Consumes("application/json")]
    [Produces("application/json")]
    public async Task<IActionResult> ReceiveJson(
        [FromBody] JsonElement request,
        CancellationToken cancellationToken)
    {
        try
        {
            var messageType =
                request.GetProperty("messageType").GetString();

            var payload =
                request.GetProperty("payload");

            if (string.IsNullOrWhiteSpace(messageType))
            {
                return BadRequest(new IntegrationResponseDto
                {
                    MessageId = payload.TryGetProperty(
                        "messageId", out var messageId)
                            ? messageId.GetString() ?? ""
                            : "",

                    Message = "Message Type was not Provided",
                    Status = IntegrationStatus.Failed,
                    AckCode = "AE"
                });
            }

            // Identify the source system.
            var sourceSystem = Request.Headers["X-System-Id"].ToString();

            Console.WriteLine("source System :" + sourceSystem);
            if (string.IsNullOrWhiteSpace(sourceSystem))
                return BadRequest("Source system is required.");

            var response = await _engine.ProcessJsonAsync(
                sourceSystem,
                messageType,
                payload);

            if (response.Status == IntegrationStatus.Pending ||
                response.Status == IntegrationStatus.Completed)
            {
                return Ok(response);
            }

            return StatusCode(
                StatusCodes.Status502BadGateway,
                response);
        }
        catch (Exception ex)
        {
            return BadRequest(new IntegrationResponseDto
            {
                MessageId = "",
                Message = ex.Message,
                Status = IntegrationStatus.Failed,
                AckCode = "AE"
            });
        }
    }

    // System 2 HL7 → Middleware → System 1 JSON
    [HttpPost("hl7")]
    [Consumes("text/plain")]
    public async Task<IActionResult> ReceiveHl7()
    {
        using var reader = new StreamReader(Request.Body);
        var hl7Message = await reader.ReadToEndAsync();

        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        var msh = (MSH)parsedMessage.GetStructure("MSH");

        var messageId = msh.MessageControlID.Value;

        var messageType =
            $"{msh.MessageType.MessageCode.Value}^" +
            $"{msh.MessageType.TriggerEvent.Value}";

        try
        {
            if (string.IsNullOrWhiteSpace(hl7Message))
                return BadRequest("HL7 message is required.");

            var ack = await _engine.ProcessHl7Async(hl7Message);

            Console.WriteLine("ACK: " + ack);

            return Content(ack, "text/plain");
        }
        catch (Exception ex)
        {
            Hl7AckFactory factory = new Hl7AckFactory();

            var errorAck = factory.Create(
                messageId,
                messageType,
                "AE",
                ex.Message);

            return Content(errorAck, "text/plain");
        }
    }
}
