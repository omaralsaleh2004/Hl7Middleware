
using Microsoft.EntityFrameworkCore;
using MiddlewareIntegration.Models;

namespace MiddlewareIntegration.Data;

public class DataContext : DbContext
{
    public DataContext(DbContextOptions<DataContext> options)
        : base(options)
    {
    }

    public DbSet<IntegrationAudit> IntegrationAudits { get; set; }
}
