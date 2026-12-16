namespace Sunmeat.Scribe;

/// <summary>Structured outcome of a document conversion attempt.</summary>
public sealed record ConversionResult
{
    public ScribeFormat SourceFormat { get; init; }

    public ScribeFormat DestinationFormat { get; init; }

    public bool Success { get; init; }

    public IReadOnlyList<ScribeWarning> Warnings { get; init; } = [];

    public IReadOnlyList<string> UnsupportedElements { get; init; } = [];

    public IReadOnlyList<string> FormattingLosses { get; init; } = [];

    public string? RequiredExternalEngine { get; init; }

    public TimeSpan Duration { get; init; }

    public string? OutputPath { get; init; }

    public string? Error { get; init; }
}

/// <summary>A conversion pair advertised by the built-in structural converters.</summary>
public sealed record ScribeConversionCapability
{
    public ScribeFormat Source { get; init; }

    public ScribeFormat Destination { get; init; }

    public string Fidelity { get; init; } = "structural";

    public bool RequiresExternalEngine { get; init; }
}
