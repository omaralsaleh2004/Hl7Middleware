
using Microsoft.EntityFrameworkCore;
using MiddlewareIntegration.Data;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Models;

namespace MiddlewareIntegration.Services;

public class IntegrationAuditService
{
    private readonly DataContext _context;

    public IntegrationAuditService(DataContext context)
    {
        _context = context;
    }

    public async Task<IntegrationAudit> CreateAsync(
      string messageId,
      string messageType,
      string sourceSystem,
      string destinationSystem,
      string direction)
    {
        // Check whether this message already has an audit record.
        var existingAudit = await _context.IntegrationAudits
            .FirstOrDefaultAsync(a => a.MessageId == messageId);

        if (existingAudit != null)
        {
            throw new InvalidOperationException(
                $"MessageId '{messageId}' already exists.");
        }

        // Create a new audit record.
        var audit = new IntegrationAudit
        {
            MessageId = messageId,
            MessageType = messageType,
            SourceSystem = sourceSystem,
            DestinationSystem = destinationSystem,
            Direction = direction,
            Status = IntegrationStatus.Pending,
            ReceivedAt = DateTime.UtcNow
        };

        _context.IntegrationAudits.Add(audit);

        await _context.SaveChangesAsync();

        return audit;
    }

    public async Task UpdateStatusAsync(
        string messageId,
        IntegrationStatus status,
        string? errorMessage = null)
    {
        var audit = await _context.IntegrationAudits
            .FirstOrDefaultAsync(a => a.MessageId == messageId);

        if (audit == null)
            throw new InvalidOperationException(
                $"Audit record not found for MessageId: {messageId}");

        audit.Status = status;
        audit.ErrorMessage = errorMessage;

        if (status == IntegrationStatus.Completed ||
            status == IntegrationStatus.Failed)
        {
            audit.CompletedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
    }

}
