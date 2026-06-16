namespace IntwoPulse.Api.Filters;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Delegate)]
public sealed class RequiredFeatureAttribute(string key) : Attribute
{
    public string Key { get; } = key;
}
