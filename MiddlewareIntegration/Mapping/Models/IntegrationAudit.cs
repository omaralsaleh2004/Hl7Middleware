
using MiddlewareIntegration.Dto;

namespace MiddlewareIntegration.Models;

public class IntegrationAudit
{
    public int Id { get; set; }

    public string MessageId { get; set; } = string.Empty;

    public string MessageType { get; set; } = string.Empty;

    public string SourceSystem { get; set; } = string.Empty;

    public string DestinationSystem { get; set; } = string.Empty;

    public string Direction { get; set; } = string.Empty;

    public IntegrationStatus Status { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
