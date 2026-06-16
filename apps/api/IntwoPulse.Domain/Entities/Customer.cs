namespace IntwoPulse.Domain.Entities;

public sealed class Customer
{
    public Guid CustomerId { get; set; }

    public required string Name { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedUtc { get; set; }

    public DateTime ModifiedUtc { get; set; }

    public ICollection<CustomerDynamicsConfig> DynamicsConfigs { get; set; } = [];

    public ICollection<User> Users { get; set; } = [];
}
