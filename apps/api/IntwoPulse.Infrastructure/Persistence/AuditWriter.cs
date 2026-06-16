using IntwoPulse.Application.Abstractions;
using IntwoPulse.Domain.Entities;
using IntwoPulse.Infrastructure.Persistence;

namespace IntwoPulse.Infrastructure.Persistence;

public sealed class AuditWriter(AppDbContext db) : IAuditWriter
{
    public async Task WriteAsync(
        Guid? customerId,
        Guid? userId,
        string action,
        string? targetType,
        string? targetId,
        string? detail,
        CancellationToken cancellationToken)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            CustomerId = customerId,
            UserId = userId,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            Detail = detail,
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
