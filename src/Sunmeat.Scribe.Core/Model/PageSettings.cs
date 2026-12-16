namespace Sunmeat.Scribe;

/// <summary>Page size in PostScript points (1/72 inch).</summary>
public readonly record struct PageSize(double WidthPoints, double HeightPoints)
{
    /// <summary>ISO A4, 210 × 297 mm.</summary>
    public static PageSize A4 => new(595.276, 841.89);

    /// <summary>ISO A3, 297 × 420 mm.</summary>
    public static PageSize A3 => new(841.89, 1190.551);

    /// <summary>ISO A5, 148 × 210 mm.</summary>
    public static PageSize A5 => new(419.528, 595.276);

    /// <summary>US Letter, 8.5 × 11 inch.</summary>
    public static PageSize Letter => new(612, 792);

    /// <summary>US Legal, 8.5 × 14 inch.</summary>
    public static PageSize Legal => new(612, 1008);

    /// <summary>Creates a custom page size in points.</summary>
    public static PageSize Custom(double widthPoints, double heightPoints)
    {
        if (!double.IsFinite(widthPoints) || !double.IsFinite(heightPoints) || widthPoints <= 0 || heightPoints <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(widthPoints), "Page dimensions must be positive finite numbers.");
        }

        if (widthPoints > 14400 || heightPoints > 14400)
        {
            throw new ArgumentOutOfRangeException(nameof(widthPoints), "Page dimensions cannot exceed 200 inches (14400 points).");
        }

        return new PageSize(widthPoints, heightPoints);
    }
}

/// <summary>Page orientation.</summary>
public enum ScribeOrientation
{
    Portrait,
    Landscape,
}

/// <summary>Page margins in points.</summary>
public readonly record struct ScribeMargins(double Top, double Right, double Bottom, double Left)
{
    /// <summary>Equal margins on every side.</summary>
    public static ScribeMargins All(double points)
    {
        if (!double.IsFinite(points) || points < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(points), "Margins cannot be negative.");
        }

        return new ScribeMargins(points, points, points, points);
    }
}

/// <summary>Immutable page settings shared by document renderers.</summary>
public sealed record ScribePageSettings
{
    public PageSize Size { get; init; } = PageSize.A4;

    public ScribeOrientation Orientation { get; init; } = ScribeOrientation.Portrait;

    public ScribeMargins Margins { get; init; } = ScribeMargins.All(48);

    public ScribeColor BackgroundColor { get; init; } = ScribeColor.FromRgb(255, 255, 255);

    /// <summary>Effective page width in points after applying orientation.</summary>
    public double EffectiveWidth => Orientation == ScribeOrientation.Portrait ? Size.WidthPoints : Size.HeightPoints;

    /// <summary>Effective page height in points after applying orientation.</summary>
    public double EffectiveHeight => Orientation == ScribeOrientation.Portrait ? Size.HeightPoints : Size.WidthPoints;

    internal void Validate()
    {
        _ = PageSize.Custom(EffectiveWidth, EffectiveHeight);
        if (!double.IsFinite(Margins.Top) || !double.IsFinite(Margins.Right) || !double.IsFinite(Margins.Bottom) || !double.IsFinite(Margins.Left) ||
            Margins.Top < 0 || Margins.Right < 0 || Margins.Bottom < 0 || Margins.Left < 0)
        {
            throw new ScribeValidationException("Page margins must be finite and non-negative.");
        }

        if (Margins.Left + Margins.Right >= EffectiveWidth - 36 || Margins.Top + Margins.Bottom >= EffectiveHeight - 36)
        {
            throw new ScribeValidationException("Page margins leave no usable content area.");
        }
    }
}

/// <summary>Format-neutral document metadata. Unspecified values stay unset.</summary>
public sealed record ScribeMetadata
{
    public static ScribeMetadata Empty { get; } = new();

    public string? Title { get; init; }

    public string? Author { get; init; }

    public string? Subject { get; init; }

    public string? Description { get; init; }

    public IReadOnlyList<string> Keywords { get; init; } = Array.Empty<string>();

    public string? Language { get; init; }

    public DateTimeOffset? CreatedAt { get; init; }

    public DateTimeOffset? ModifiedAt { get; init; }

    public IReadOnlyDictionary<string, string> CustomProperties { get; init; } = new Dictionary<string, string>();
}
