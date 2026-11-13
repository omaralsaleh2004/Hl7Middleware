using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MiddlewareIntegration.Messaging;
using System.Text.Json;

namespace MiddlewareIntegration.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RabbitMqController : ControllerBase
    {
        private readonly RabbitMqPublisher _publisher;

        public RabbitMqController(RabbitMqPublisher publisher)
        {
            _publisher = publisher;
        }

        [HttpPost("test")]
        [Consumes("text/plain")]
        public async Task<IActionResult> TestPublish(
         CancellationToken cancellationToken)
        {
            using var reader = new StreamReader(Request.Body);

            var hl7Message = await reader.ReadToEndAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(hl7Message))
                return BadRequest("HL7 message is empty.");

            await _publisher.PublishAsync(
                "hl7-queue",
                hl7Message,
                cancellationToken);

            return Ok("HL7 message published successfully.");
        }
    }
}
