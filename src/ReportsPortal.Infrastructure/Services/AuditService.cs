using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReportsPortal.Core.Entities;
using ReportsPortal.Core.Interfaces;
using ReportsPortal.Infrastructure.Data;

namespace ReportsPortal.Infrastructure.Services;

public class AuditService(IServiceScopeFactory scopeFactory, ILogger<AuditService> logger) : IAuditService
{
    public async Task LogAsync(string action, string? userId, string userName, string? entityType = null,
        string? entityId = null, string? details = null, string? ipAddress = null)
    {
        try
        {
            // Separate scope so audit writes are not lost when the caller's unit of work fails.
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AuditLogs.Add(new AuditLog
            {
                Action = action,
                UserId = userId,
                UserName = userName,
                EntityType = entityType,
                EntityId = entityId,
                Details = details,
                IpAddress = ipAddress,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to write audit log entry {Action}", action);
        }
    }
}
