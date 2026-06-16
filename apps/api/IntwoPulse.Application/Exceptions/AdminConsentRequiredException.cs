namespace IntwoPulse.Application.Exceptions;

public sealed class AdminConsentRequiredException(Guid customerId, string customerName)
    : Exception($"Admin consent is required for customer '{customerName}'. Ask the customer's Global Administrator to complete the Intwo Pulse admin-consent step in the onboarding portal.")
{
    public Guid CustomerId { get; } = customerId;

    public string CustomerName { get; } = customerName;
}
