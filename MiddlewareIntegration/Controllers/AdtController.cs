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

            Console.WriteLine(hl7Message);
            var content = new StringContent(
                hl7Message, Encoding.UTF8, "text/plain");

            var hl7SystemUrl =
              _configuration["IntegrationEndpoints:Hl7System"]!;

            var targetedUrl = hl7SystemUrl + "/api/Patients/Messages";
            var response = await _httpClient.PostAsync(targetedUrl, content);

            var ackMessage = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode(502, new IntegrationResponseDto
                {
                    Status = IntegrationStatus.Failed,
                    Message = "The receiving system returned an HTTP error.",
                    MessageId = request.MessageId,
                    AckCode = null
                });
            }

            var parser = new PipeParser();
            var parsedMessage = parser.Parse(ackMessage);



            if (parsedMessage is not ACK ack)
            {
                return StatusCode(502, new IntegrationResponseDto
                {
                    Status = IntegrationStatus.Failed,
                    Message = "The receiving system returned an invalid HL7 acknowledgement.",
                    MessageId = request.MessageId,
                    AckCode = null
                });
            }

            var message = ack.MSA.TextMessage.Value;

            var ackCode = ack.MSA.AcknowledgmentCode.Value;

            if (ackCode != AckCode.AA.ToString())
            {
                return StatusCode(502, new IntegrationResponseDto
                {
                    Status = IntegrationStatus.Failed,
                    Message = $"The receiving system returned an error: {message}",
                    MessageId = request.MessageId,
                    AckCode = ackCode
                }
                );
            }


            return Ok(new IntegrationResponseDto
            {
                Status = IntegrationStatus.Completed,
                Message = message,
                MessageId = request.MessageId,
                AckCode = ackCode
            }
            );
        }
        catch (Exception ex)
        {
            return StatusCode(502, new IntegrationResponseDto
            {
                Status = IntegrationStatus.Failed,
                Message = "An error occurred while processing the request." + ex.Message,
                MessageId = request.MessageId,
                AckCode = null
            });
        }

    }
}