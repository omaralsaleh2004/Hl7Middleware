using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using MiddlewareIntegration.Engine;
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

    // JSON → HL7
    [HttpPost("json")]
    [Consumes("application/json")]
    public async Task<IActionResult> ReceiveJson(
        [FromBody] JsonElement request)
    {
        var messageType =
            request.GetProperty("messageType").GetString();

        var payload =
            request.GetProperty("payload");

        if (string.IsNullOrWhiteSpace(messageType))
            return BadRequest("Message type is required.");

        var response = await _engine.ProcessJsonAsync(
            messageType, payload);

        if (response.Status == 1)
            return Ok(response);

        return StatusCode(
            StatusCodes.Status502BadGateway,
            response);
    }

    // HL7 → JSON
    [HttpPost("hl7")]
    [Consumes("text/plain")]
    public async Task<IActionResult> ReceiveHl7()
    {
        using var reader = new StreamReader(Request.Body);

        var hl7Message = await reader.ReadToEndAsync();

        if (string.IsNullOrWhiteSpace(hl7Message))
            return BadRequest("HL7 message is required.");

        var response =
            await _engine.ProcessHl7Async(hl7Message);

        var responseBody =
            await response.Content.ReadAsStringAsync();

        return StatusCode(
            (int)response.StatusCode,
            responseBody);
    }
}