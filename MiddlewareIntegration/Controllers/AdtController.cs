using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR.Protocol;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Services.ADT;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Text;

namespace MiddlewareIntegration.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdtController : ControllerBase
{
    private readonly IAdtATransformer _selector;
    private readonly HttpClient _httpClient;

    private readonly IConfiguration _configuration;

    public AdtController(
        IAdtATransformer selector, HttpClient httpClient, IConfiguration configuration)
    {
        _selector = selector;
        _httpClient = httpClient;
        _configuration = configuration;
    }

    [HttpPost("adt-a01")]
    [Consumes("application/json")]
    [Produces("application/json")]
    public async Task<IActionResult> CreateAdtA01(
        [FromBody] IntegrationRequestDto request)
    {
        try
        {
            var hl7Message = _selector.Transform("ADT^A01", request);

            var content = new StringContent(
                hl7Message, Encoding.UTF8, "text/plain");

            var hl7SystemUrl =
              _configuration["IntegrationEndpoints:Hl7System"]!;

            var targetedUrl = hl7SystemUrl + "/api/Patients/Messages";
            var response = await _httpClient.PostAsync(targetedUrl, content);

            var ackMessage = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode(502, new
                {
                    status = "Failed",
                    message = "The receiving system returned an HTTP error.",
                    receiverStatusCode = (int)response.StatusCode,
                    ackMessage
                });
            }

            var parser = new PipeParser();
            var parsedMessage = parser.Parse(ackMessage);


            if (parsedMessage is not ACK ack)
            {
                return StatusCode(502, new
                {
                    status = "Failed",
                    message = "The receiving system returned an invalid HL7 ACK."
                });
            }

            var ackCode = ack.MSA.AcknowledgmentCode.Value;

            if (ackCode != "AA")
            {
                return StatusCode(502, new
                {
                    status = "Failed",
                    message = "The receiving system did not accept the HL7 message.",
                    messageId = request.MessageId,
                    ackCode
                });
            }


            return Ok(new
            {
                status = "Completed",
                message = "Patient processed successfully.",
                messageId = request.MessageId,
                ackCode
            });
        }
        catch (Exception)
        {
            return StatusCode(502, new
            {
                status = "Failed",
                message = "Could not parse the HL7 acknowledgement.",
            });
        }

    }
}