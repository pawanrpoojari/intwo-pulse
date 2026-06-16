using IntwoPulse.Application.Abstractions;
using IntwoPulse.Domain.Entities;

namespace IntwoPulse.Infrastructure.Dynamics;

/// <summary>
/// Phase 4 will replace this with a real D365 OData client.
/// </summary>
public sealed class StubD365Client : ID365Client
{
    public Task<bool> IsUserActiveAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult(true);
}
