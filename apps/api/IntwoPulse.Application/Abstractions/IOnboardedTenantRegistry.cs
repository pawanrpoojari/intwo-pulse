namespace IntwoPulse.Application.Abstractions;

public interface IOnboardedTenantRegistry
{
    bool IsIssuerAllowed(string issuer);
}
