namespace IntwoPulse.Application.Abstractions;

public interface IOboTokenService
{
    Task<string> AcquireForD365Async(
        string userAssertion,
        Guid customerId,
        string userOid,
        CancellationToken cancellationToken);
}
