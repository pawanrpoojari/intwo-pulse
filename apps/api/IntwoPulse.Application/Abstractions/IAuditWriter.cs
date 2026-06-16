namespace IntwoPulse.Application.Abstractions;

public interface IAuditWriter
{
    Task WriteAsync(
        Guid? customerId,
        Guid? userId,
        string action,
        string? targetType,
        string? targetId,
        string? detail,
        CancellationToken cancellationToken);
}
