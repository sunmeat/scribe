namespace Sunmeat.Scribe;

/// <summary>Excludes a property from automatic column discovery. Never required for explicit columns.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class ScribeIgnoreAttribute : Attribute;

/// <summary>Override for the header used by automatic column discovery.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class ScribeColumnAttribute : Attribute
{
    public ScribeColumnAttribute(string header)
    {
        Header = header;
    }

    public string Header { get; }
}
