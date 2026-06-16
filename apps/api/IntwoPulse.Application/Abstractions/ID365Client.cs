namespace IntwoPulse.Application.Abstractions;

public interface ID365Client
{
    Task<bool> IsUserActiveAsync(Domain.Entities.User user, CancellationToken cancellationToken);
}
