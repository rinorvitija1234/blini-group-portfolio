using System.Text.Json;
using BliniGroup.Api.Data;
using BliniGroup.Api.Domain;

namespace BliniGroup.Api.Services;

public sealed class AuditService(AppDbContext db, IHttpContextAccessor? accessor = null)
{
    public async Task WriteAsync(Guid? userId, string action, string entityType, Guid? entityId, object? oldValue = null, object? newValue = null)
    {
        var http = accessor?.HttpContext;
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId, Action = action, EntityType = entityType, EntityId = entityId,
            OldValue = oldValue is null ? null : JsonSerializer.Serialize(oldValue),
            NewValue = newValue is null ? null : JsonSerializer.Serialize(newValue),
            IpAddress = http?.Connection.RemoteIpAddress?.ToString(),
            UserAgent = http?.Request.Headers.UserAgent.ToString()
        });
        await db.SaveChangesAsync();
    }
}
