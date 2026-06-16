namespace IntwoPulse.Infrastructure.Dynamics;

public sealed class DynamicsOptions
{
    public const string SectionName = "Dynamics";

    public bool DemoMode { get; set; }

    public string OboCertificateSecretName { get; set; } = "intwo-obo-cert";

    public int MetadataCacheMinutes { get; set; } = 45;
}
