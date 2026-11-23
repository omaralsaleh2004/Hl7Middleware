
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiddlewareIntegration.Data;

namespace MiddlewareIntegration.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditController : ControllerBase
{
    private readonly DataContext _context;

    public AuditController(DataContext context)
    {
        _context = context;
    }

    [HttpGet("recent")]
    public async Task<IActionResult> GetRecentMessages(
        [FromQuery] int count = 5)
    {
        count = Math.Clamp(count, 1, 50);

        var messages = await _context.IntegrationAudits
            .AsNoTracking()
            .OrderByDescending(a => a.ReceivedAt)
            .Take(count)
            .Select(a => new
            {
                a.Id,
                a.MessageId,
                a.MessageType,
                a.SourceSystem,
                a.DestinationSystem,
                Status = a.Status.ToString(),
                a.Direction,
                a.ErrorMessage,
                a.ReceivedAt,
                a.CompletedAt
            })
            .ToListAsync();

        return Ok(messages);
    }
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var statusCounts = await _context.IntegrationAudits
            .AsNoTracking()
            .GroupBy(a => a.Status)
            .Select(g => new
            {
                Status = g.Key.ToString(),
                Count = g.Count()
            })
            .ToListAsync();

        var total = await _context.IntegrationAudits.CountAsync();

        return Ok(new
        {
            Total = total,
            Completed = statusCounts
                .FirstOrDefault(x => x.Status == "Completed")?.Count ?? 0,
            Pending = statusCounts
                .FirstOrDefault(x => x.Status == "Pending")?.Count ?? 0,
            Failed = statusCounts
                .FirstOrDefault(x => x.Status == "Failed")?.Count ?? 0
        });
    }
    [HttpGet("activity")]
    public async Task<IActionResult> GetMessageActivity(
    [FromQuery] int days = 7)
    {
        days = Math.Clamp(days, 1, 30);

        var today = DateTime.Today;
        var startDate = today.AddDays(-(days - 1));

        var dailyCounts = await _context.IntegrationAudits
            .AsNoTracking()
            .Where(a =>
                a.ReceivedAt >= startDate &&
                a.ReceivedAt < today.AddDays(1))
            .GroupBy(a => new
            {
                Date = a.ReceivedAt.Date,
                a.Status
            })
            .Select(g => new
            {
                g.Key.Date,
                Status = g.Key.Status.ToString(),
                Count = g.Count()
            })
            .ToListAsync();

        var activity = Enumerable.Range(0, days)
            .Select(i =>
            {
                var date = startDate.AddDays(i);

                var dayCounts = dailyCounts
                    .Where(x => x.Date == date)
                    .ToList();

                return new
                {
                    Day = date.ToString("ddd"),
                    Completed = dayCounts
                        .Where(x => x.Status == "Completed")
                        .Sum(x => x.Count),
                    Failed = dayCounts
                        .Where(x => x.Status == "Failed")
                        .Sum(x => x.Count)
                };
            })
            .ToList();

        return Ok(activity);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllMessages(
     [FromQuery] int page = 1,
     [FromQuery] int pageSize = 10,
     [FromQuery] string? status = null,
     [FromQuery] string? direction = null,
     [FromQuery] string? search = null)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _context.IntegrationAudits
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(a => a.Status.ToString() == status);
        }

        if (!string.IsNullOrWhiteSpace(direction))
        {
            query = query.Where(a => a.Direction == direction);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(a => a.MessageId.Contains(search));
        }


        var totalCount = await query.CountAsync();

        var messages = await query
            .OrderByDescending(a => a.ReceivedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new
            {
                a.Id,
                a.MessageId,
                a.MessageType,
                a.SourceSystem,
                a.DestinationSystem,
                Status = a.Status.ToString(),
                a.Direction,
                a.ErrorMessage,
                a.ReceivedAt,
                a.CompletedAt
            })
            .ToListAsync();

        return Ok(new
        {
            Data = messages,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }
}
