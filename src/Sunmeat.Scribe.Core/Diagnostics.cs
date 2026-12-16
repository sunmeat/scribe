using System.Globalization;

namespace Sunmeat.Scribe;

/// <summary>Base exception for all Scribe-specific failures.</summary>
public class ScribeException : Exception
{
    public ScribeException(string message)
        : base(message)
    {
    }

    public ScribeException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Thrown when a document model or an argument violates a Scribe rule.</summary>
public class ScribeValidationException : ScribeException
{
    public ScribeValidationException(string message)
        : base(message)
    {
    }

    public ScribeValidationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Thrown when a renderer cannot produce a valid document.</summary>
public class ScribeRenderException : ScribeException
{
    public ScribeRenderException(string message)
        : base(message)
    {
    }

    public ScribeRenderException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Thrown in strict export mode when an element or a capability is not supported by the target format.</summary>
public class ScribeUnsupportedException : ScribeException
{
    public ScribeUnsupportedException(string message, IReadOnlyList<ScribeWarning>? warnings = null)
        : base(message)
    {
        Warnings = warnings ?? Array.Empty<ScribeWarning>();
    }

    public IReadOnlyList<ScribeWarning> Warnings { get; }
}

/// <summary>A structured diagnostic emitted during validation, export or conversion.</summary>
public sealed record ScribeWarning(string Code, string Message, string? ElementType = null, string? Strategy = null);

/// <summary>Export policy for elements that the destination format cannot represent.</summary>
public enum ScribeUnsupportedBehavior
{
    /// <summary>Fail with ScribeUnsupportedException before writing output.</summary>
    Strict,

    /// <summary>Render what is possible and collect warnings in the result.</summary>
    BestEffort,

    /// <summary>Use a documented fallback strategy and record it in the result.</summary>
    Fallback,
}

/// <summary>Options that control a single render operation.</summary>
public sealed record ScribeRenderOptions
{
    public ScribeUnsupportedBehavior Unsupported { get; init; } = ScribeUnsupportedBehavior.BestEffort;

    public CultureInfo Culture { get; init; } = CultureInfo.InvariantCulture;

    public bool IncludeDocumentMetadata { get; init; } = true;

    /// <summary>Optional base URL used to resolve relative hyperlinks; no network access is performed.</summary>
    public Uri? BaseUri { get; init; }

    /// <summary>For Markdown output: avoids raw HTML such as underline tags and emits only README/NuGet-compatible markup.</summary>
    public bool NuGetCompatibleMarkdown { get; init; }

    public static ScribeRenderOptions Default { get; } = new();

    internal static CultureInfo ResolveCulture(string? cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return CultureInfo.InvariantCulture;
        }

        try
        {
            return CultureInfo.GetCultureInfo(cultureName);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}
