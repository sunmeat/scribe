namespace Sunmeat.Scribe;

/// <summary>Visual design tokens used by every renderer.</summary>
public sealed record ScribeTheme
{
    public string Name { get; init; } = "Default";

    public ScribeColor PrimaryColor { get; init; } = ScribeColor.Parse("#312E81");

    public ScribeColor AccentColor { get; init; } = ScribeColor.Parse("#C8963E");

    public ScribeColor TextColor { get; init; } = ScribeColor.Parse("#1F2937");

    public ScribeColor BackgroundColor { get; init; } = ScribeColor.Parse("#FFFFFF");

    public ScribeColor SurfaceColor { get; init; } = ScribeColor.Parse("#F6F7FB");

    public ScribeColor MutedTextColor { get; init; } = ScribeColor.Parse("#5B6474");

    public ScribeColor BorderColor { get; init; } = ScribeColor.Parse("#D8DCE8");

    public ScribeColor TableHeaderBackground { get; init; } = ScribeColor.Parse("#312E81");

    public ScribeColor TableHeaderText { get; init; } = ScribeColor.Parse("#FFFFFF");

    public ScribeColor TableAlternatingRow { get; init; } = ScribeColor.Parse("#F3F4FA");

    public ScribeColor CodeBackground { get; init; } = ScribeColor.Parse("#F5F3FF");

    public ScribeColor CodeTextColor { get; init; } = ScribeColor.Parse("#292524");

    public ScribeColor SuccessColor { get; init; } = ScribeColor.Parse("#15803D");

    public ScribeColor WarningColor { get; init; } = ScribeColor.Parse("#B45309");

    public ScribeColor DangerColor { get; init; } = ScribeColor.Parse("#B91C1C");

    public string HeadingFont { get; init; } = "Arial";

    public string BodyFont { get; init; } = "Arial";

    public string MonospaceFont { get; init; } = "Consolas";

    public double BaseFontSize { get; init; } = 10.5;

    public double H1Scale { get; init; } = 2.25;

    public double H2Scale { get; init; } = 1.55;

    public double H3Scale { get; init; } = 1.25;

    public double H4Scale { get; init; } = 1.08;

    public double LineHeight { get; init; } = 1.42;

    public double ParagraphSpacing { get; init; } = 7;

    public double SectionSpacing { get; init; } = 14;

    public IReadOnlyList<ScribeColor> ChartPalette { get; init; } =
    [
        ScribeColor.Parse("#4F46E5"),
        ScribeColor.Parse("#0EA5E9"),
        ScribeColor.Parse("#14B8A6"),
        ScribeColor.Parse("#F59E0B"),
        ScribeColor.Parse("#EC4899"),
        ScribeColor.Parse("#8B5CF6"),
        ScribeColor.Parse("#84CC16"),
        ScribeColor.Parse("#F97316"),
    ];

    public bool IsDark { get; init; }

    public static ScribeTheme Default => Presets.Default;

    public static ScribeTheme Modern => Presets.Modern;

    public static ScribeTheme Minimal => Presets.Minimal;

    public static ScribeTheme Corporate => Presets.Corporate;

    public static ScribeTheme Academic => Presets.Academic;

    public static ScribeTheme Elegant => Presets.Elegant;

    public static ScribeTheme Classic => Presets.Classic;

    public static ScribeTheme Nord => Presets.Nord;

    public static ScribeTheme Dracula => Presets.Dracula;

    public static ScribeTheme Dark => Presets.Dark;

    public static ScribeTheme Monochrome => Presets.Monochrome;

    public static ScribeTheme Pastel => Presets.Pastel;

    public static ScribeTheme Newspaper => Presets.Newspaper;

    public static ScribeTheme Botanical => Presets.Botanical;

    public static ScribeTheme Luxury => Presets.Luxury;

    public static ScribeTheme Technology => Presets.Technology;

    public static ScribeTheme Colorful => Presets.Colorful;

    public static ScribeTheme Custom => Create().Name("Custom").Build();

    /// <summary>The names of all built-in themes in display order.</summary>
    public static IReadOnlyList<string> BuiltInNames { get; } =
    [
        "Default", "Modern", "Minimal", "Corporate", "Academic", "Elegant", "Classic",
        "Nord", "Dracula", "Dark", "Monochrome", "Pastel", "Newspaper", "Botanical",
        "Luxury", "Technology", "Colorful", "Custom",
    ];

    /// <summary>Gets a built-in theme by name, case-insensitively.</summary>
    public static ScribeTheme Get(string name) => name.Trim().ToLowerInvariant() switch
    {
        "default" => Default,
        "modern" => Modern,
        "minimal" => Minimal,
        "corporate" => Corporate,
        "academic" => Academic,
        "elegant" => Elegant,
        "classic" => Classic,
        "nord" => Nord,
        "dracula" => Dracula,
        "dark" => Dark,
        "monochrome" => Monochrome,
        "pastel" => Pastel,
        "newspaper" => Newspaper,
        "botanical" => Botanical,
        "luxury" => Luxury,
        "technology" => Technology,
        "colorful" => Colorful,
        "custom" => Custom,
        _ => throw new ArgumentException($"Unknown theme '{name}'. Available themes: {string.Join(", ", BuiltInNames)}.", nameof(name)),
    };

    /// <summary>Starts a builder for a custom theme based on Default.</summary>
    public static ThemeBuilder Create() => new(Default with { Name = "Custom" });
}

/// <summary>Fluent builder for custom design tokens.</summary>
public sealed class ThemeBuilder
{
    private ScribeTheme _theme;

    internal ThemeBuilder(ScribeTheme theme)
    {
        _theme = theme;
    }

    private ThemeBuilder Set(Func<ScribeTheme, ScribeTheme> change)
    {
        _theme = change(_theme);
        return this;
    }

    public ThemeBuilder Name(string name) => Set(theme => theme with { Name = string.IsNullOrWhiteSpace(name) ? "Custom" : name.Trim() });

    public ThemeBuilder PrimaryColor(string color) => PrimaryColor(ScribeColor.Parse(color));

    public ThemeBuilder PrimaryColor(ScribeColor color) => Set(theme => theme with { PrimaryColor = color });

    public ThemeBuilder AccentColor(string color) => AccentColor(ScribeColor.Parse(color));

    public ThemeBuilder AccentColor(ScribeColor color) => Set(theme => theme with { AccentColor = color });

    public ThemeBuilder TextColor(string color) => TextColor(ScribeColor.Parse(color));

    public ThemeBuilder TextColor(ScribeColor color) => Set(theme => theme with { TextColor = color });

    public ThemeBuilder BackgroundColor(string color) => BackgroundColor(ScribeColor.Parse(color));

    public ThemeBuilder BackgroundColor(ScribeColor color) => Set(theme => theme with { BackgroundColor = color });

    public ThemeBuilder SurfaceColor(string color) => SurfaceColor(ScribeColor.Parse(color));

    public ThemeBuilder SurfaceColor(ScribeColor color) => Set(theme => theme with { SurfaceColor = color });

    public ThemeBuilder MutedTextColor(string color) => MutedTextColor(ScribeColor.Parse(color));

    public ThemeBuilder MutedTextColor(ScribeColor color) => Set(theme => theme with { MutedTextColor = color });

    public ThemeBuilder BorderColor(string color) => BorderColor(ScribeColor.Parse(color));

    public ThemeBuilder BorderColor(ScribeColor color) => Set(theme => theme with { BorderColor = color });

    public ThemeBuilder HeadingFont(string family) => Set(theme => theme with { HeadingFont = RequireFamily(family) });

    public ThemeBuilder BodyFont(string family) => Set(theme => theme with { BodyFont = RequireFamily(family) });

    public ThemeBuilder MonospaceFont(string family) => Set(theme => theme with { MonospaceFont = RequireFamily(family) });

    public ThemeBuilder BaseFontSize(double points)
    {
        if (!double.IsFinite(points) || points is < 5 or > 48)
        {
            throw new ArgumentOutOfRangeException(nameof(points), "Base font size must be between 5 and 48 points.");
        }

        return Set(theme => theme with { BaseFontSize = points });
    }

    public ThemeBuilder LineHeight(double multiplier)
    {
        if (!double.IsFinite(multiplier) || multiplier is < 0.8 or > 3.0)
        {
            throw new ArgumentOutOfRangeException(nameof(multiplier), "Line height must be between 0.8 and 3.0.");
        }

        return Set(theme => theme with { LineHeight = multiplier });
    }

    public ThemeBuilder ChartPalette(params string[] colors) => ChartPalette(colors.Select(ScribeColor.Parse).ToArray());

    public ThemeBuilder ChartPalette(params ScribeColor[] colors)
    {
        if (colors.Length == 0)
        {
            throw new ArgumentException("A chart palette needs at least one color.", nameof(colors));
        }

        return Set(theme => theme with { ChartPalette = colors.ToArray() });
    }

    public ThemeBuilder Dark(bool enabled = true) => Set(theme => theme with { IsDark = enabled });

    /// <summary>Creates an immutable theme snapshot.</summary>
    public ScribeTheme Build() => _theme;

    private static string RequireFamily(string family)
    {
        if (string.IsNullOrWhiteSpace(family))
        {
            throw new ArgumentException("A font family cannot be empty.", nameof(family));
        }

        return family.Trim();
    }
}

internal static class Presets
{
    internal static readonly ScribeTheme Default = new();

    internal static readonly ScribeTheme Modern = Default with
    {
        Name = "Modern",
        PrimaryColor = ScribeColor.Parse("#4338CA"),
        AccentColor = ScribeColor.Parse("#EC4899"),
        TextColor = ScribeColor.Parse("#111827"),
        SurfaceColor = ScribeColor.Parse("#F5F3FF"),
        MutedTextColor = ScribeColor.Parse("#6B7280"),
        BorderColor = ScribeColor.Parse("#DDD6FE"),
        TableHeaderBackground = ScribeColor.Parse("#4338CA"),
        TableAlternatingRow = ScribeColor.Parse("#F5F3FF"),
        CodeBackground = ScribeColor.Parse("#EEF2FF"),
        ChartPalette =
        [
            ScribeColor.Parse("#4338CA"), ScribeColor.Parse("#EC4899"), ScribeColor.Parse("#06B6D4"),
            ScribeColor.Parse("#F59E0B"), ScribeColor.Parse("#10B981"), ScribeColor.Parse("#8B5CF6"),
        ],
    };

    internal static readonly ScribeTheme Minimal = Default with
    {
        Name = "Minimal",
        PrimaryColor = ScribeColor.Parse("#18181B"),
        AccentColor = ScribeColor.Parse("#71717A"),
        TextColor = ScribeColor.Parse("#27272A"),
        SurfaceColor = ScribeColor.Parse("#FAFAFA"),
        MutedTextColor = ScribeColor.Parse("#71717A"),
        BorderColor = ScribeColor.Parse("#E4E4E7"),
        TableHeaderBackground = ScribeColor.Parse("#F4F4F5"),
        TableHeaderText = ScribeColor.Parse("#18181B"),
        TableAlternatingRow = ScribeColor.Parse("#FAFAFA"),
        CodeBackground = ScribeColor.Parse("#F4F4F5"),
        ChartPalette = [ScribeColor.Parse("#18181B"), ScribeColor.Parse("#71717A"), ScribeColor.Parse("#A1A1AA"), ScribeColor.Parse("#D4D4D8")],
    };

    internal static readonly ScribeTheme Corporate = Default with
    {
        Name = "Corporate",
        PrimaryColor = ScribeColor.Parse("#0B3B70"),
        AccentColor = ScribeColor.Parse("#1D8FBE"),
        TextColor = ScribeColor.Parse("#172B4D"),
        SurfaceColor = ScribeColor.Parse("#F1F5FA"),
        MutedTextColor = ScribeColor.Parse("#4E5D78"),
        BorderColor = ScribeColor.Parse("#CBD5E1"),
        TableHeaderBackground = ScribeColor.Parse("#0B3B70"),
        TableAlternatingRow = ScribeColor.Parse("#F1F5FA"),
        CodeBackground = ScribeColor.Parse("#EAF2F8"),
        HeadingFont = "Segoe UI",
        BodyFont = "Segoe UI",
    };

    internal static readonly ScribeTheme Academic = Default with
    {
        Name = "Academic",
        PrimaryColor = ScribeColor.Parse("#1E3A5F"),
        AccentColor = ScribeColor.Parse("#9A6B2F"),
        TextColor = ScribeColor.Parse("#1F2933"),
        SurfaceColor = ScribeColor.Parse("#F8F5EE"),
        MutedTextColor = ScribeColor.Parse("#5E6470"),
        BorderColor = ScribeColor.Parse("#D6CDBB"),
        TableHeaderBackground = ScribeColor.Parse("#1E3A5F"),
        TableAlternatingRow = ScribeColor.Parse("#F8F5EE"),
        CodeBackground = ScribeColor.Parse("#F5F0E6"),
        HeadingFont = "Georgia",
        BodyFont = "Georgia",
        ChartPalette = [ScribeColor.Parse("#1E3A5F"), ScribeColor.Parse("#9A6B2F"), ScribeColor.Parse("#496A81"), ScribeColor.Parse("#B79B6C")],
    };

    internal static readonly ScribeTheme Elegant = Default with
    {
        Name = "Elegant",
        PrimaryColor = ScribeColor.Parse("#2C1B3D"),
        AccentColor = ScribeColor.Parse("#B8894A"),
        TextColor = ScribeColor.Parse("#2A2330"),
        SurfaceColor = ScribeColor.Parse("#F9F5F0"),
        MutedTextColor = ScribeColor.Parse("#766A78"),
        BorderColor = ScribeColor.Parse("#D9CBB9"),
        TableHeaderBackground = ScribeColor.Parse("#2C1B3D"),
        TableHeaderText = ScribeColor.Parse("#F6E8D5"),
        TableAlternatingRow = ScribeColor.Parse("#F7F1EA"),
        CodeBackground = ScribeColor.Parse("#F4EDE5"),
        HeadingFont = "Georgia",
        BodyFont = "Segoe UI",
        ChartPalette = [ScribeColor.Parse("#2C1B3D"), ScribeColor.Parse("#B8894A"), ScribeColor.Parse("#8E6A80"), ScribeColor.Parse("#D7BFA3")],
    };

    internal static readonly ScribeTheme Classic = Default with
    {
        Name = "Classic",
        PrimaryColor = ScribeColor.Parse("#7F1D1D"),
        AccentColor = ScribeColor.Parse("#B45309"),
        TextColor = ScribeColor.Parse("#292524"),
        SurfaceColor = ScribeColor.Parse("#FBF7F0"),
        MutedTextColor = ScribeColor.Parse("#6B5B4D"),
        BorderColor = ScribeColor.Parse("#D6C5B3"),
        TableHeaderBackground = ScribeColor.Parse("#7F1D1D"),
        TableHeaderText = ScribeColor.Parse("#FFF7ED"),
        TableAlternatingRow = ScribeColor.Parse("#FBF5EC"),
        CodeBackground = ScribeColor.Parse("#F5EDE3"),
        HeadingFont = "Georgia",
        BodyFont = "Georgia",
        ChartPalette = [ScribeColor.Parse("#7F1D1D"), ScribeColor.Parse("#B45309"), ScribeColor.Parse("#8C6D46"), ScribeColor.Parse("#A16207")],
    };

    internal static readonly ScribeTheme Nord = Default with
    {
        Name = "Nord",
        PrimaryColor = ScribeColor.Parse("#5E81AC"),
        AccentColor = ScribeColor.Parse("#88C0D0"),
        TextColor = ScribeColor.Parse("#2E3440"),
        BackgroundColor = ScribeColor.Parse("#ECEFF4"),
        SurfaceColor = ScribeColor.Parse("#E5E9F0"),
        MutedTextColor = ScribeColor.Parse("#4C566A"),
        BorderColor = ScribeColor.Parse("#C2CEDA"),
        TableHeaderBackground = ScribeColor.Parse("#5E81AC"),
        TableHeaderText = ScribeColor.Parse("#FFFFFF"),
        TableAlternatingRow = ScribeColor.Parse("#E5E9F0"),
        CodeBackground = ScribeColor.Parse("#D8DEE9"),
        HeadingFont = "Segoe UI",
        BodyFont = "Segoe UI",
        ChartPalette = [ScribeColor.Parse("#5E81AC"), ScribeColor.Parse("#88C0D0"), ScribeColor.Parse("#A3BE8C"), ScribeColor.Parse("#EBCB8B"), ScribeColor.Parse("#B48EAD")],
    };

    internal static readonly ScribeTheme Dracula = Default with
    {
        Name = "Dracula",
        IsDark = true,
        PrimaryColor = ScribeColor.Parse("#BD93F9"),
        AccentColor = ScribeColor.Parse("#FF79C6"),
        TextColor = ScribeColor.Parse("#F8F8F2"),
        BackgroundColor = ScribeColor.Parse("#282A36"),
        SurfaceColor = ScribeColor.Parse("#343746"),
        MutedTextColor = ScribeColor.Parse("#B8B9C6"),
        BorderColor = ScribeColor.Parse("#55596E"),
        TableHeaderBackground = ScribeColor.Parse("#44475A"),
        TableHeaderText = ScribeColor.Parse("#F8F8F2"),
        TableAlternatingRow = ScribeColor.Parse("#303341"),
        CodeBackground = ScribeColor.Parse("#1E1F29"),
        CodeTextColor = ScribeColor.Parse("#F8F8F2"),
        HeadingFont = "Segoe UI",
        BodyFont = "Segoe UI",
        ChartPalette = [ScribeColor.Parse("#BD93F9"), ScribeColor.Parse("#FF79C6"), ScribeColor.Parse("#8BE9FD"), ScribeColor.Parse("#50FA7B"), ScribeColor.Parse("#F1FA8C"), ScribeColor.Parse("#FFB86C")],
    };

    internal static readonly ScribeTheme Dark = Default with
    {
        Name = "Dark",
        IsDark = true,
        PrimaryColor = ScribeColor.Parse("#818CF8"),
        AccentColor = ScribeColor.Parse("#F472B6"),
        TextColor = ScribeColor.Parse("#F3F4F6"),
        BackgroundColor = ScribeColor.Parse("#111827"),
        SurfaceColor = ScribeColor.Parse("#1F2937"),
        MutedTextColor = ScribeColor.Parse("#B6BFCC"),
        BorderColor = ScribeColor.Parse("#374151"),
        TableHeaderBackground = ScribeColor.Parse("#1F2937"),
        TableHeaderText = ScribeColor.Parse("#F9FAFB"),
        TableAlternatingRow = ScribeColor.Parse("#172033"),
        CodeBackground = ScribeColor.Parse("#0B1220"),
        CodeTextColor = ScribeColor.Parse("#E5E7EB"),
        ChartPalette = [ScribeColor.Parse("#818CF8"), ScribeColor.Parse("#F472B6"), ScribeColor.Parse("#22D3EE"), ScribeColor.Parse("#FBBF24"), ScribeColor.Parse("#34D399")],
    };

    internal static readonly ScribeTheme Monochrome = Default with
    {
        Name = "Monochrome",
        PrimaryColor = ScribeColor.Parse("#111111"),
        AccentColor = ScribeColor.Parse("#555555"),
        TextColor = ScribeColor.Parse("#111111"),
        SurfaceColor = ScribeColor.Parse("#F4F4F4"),
        MutedTextColor = ScribeColor.Parse("#555555"),
        BorderColor = ScribeColor.Parse("#BDBDBD"),
        TableHeaderBackground = ScribeColor.Parse("#222222"),
        TableHeaderText = ScribeColor.Parse("#FFFFFF"),
        TableAlternatingRow = ScribeColor.Parse("#F4F4F4"),
        CodeBackground = ScribeColor.Parse("#EEEEEE"),
        ChartPalette = [ScribeColor.Parse("#111111"), ScribeColor.Parse("#555555"), ScribeColor.Parse("#888888"), ScribeColor.Parse("#BBBBBB")],
    };

    internal static readonly ScribeTheme Pastel = Default with
    {
        Name = "Pastel",
        PrimaryColor = ScribeColor.Parse("#7C6BA8"),
        AccentColor = ScribeColor.Parse("#E28FA8"),
        TextColor = ScribeColor.Parse("#3F3A4F"),
        SurfaceColor = ScribeColor.Parse("#FAF5FC"),
        MutedTextColor = ScribeColor.Parse("#776E8C"),
        BorderColor = ScribeColor.Parse("#E5D6EC"),
        TableHeaderBackground = ScribeColor.Parse("#EDE3F7"),
        TableHeaderText = ScribeColor.Parse("#443A57"),
        TableAlternatingRow = ScribeColor.Parse("#FAF5FC"),
        CodeBackground = ScribeColor.Parse("#F4ECFA"),
        ChartPalette = [ScribeColor.Parse("#A78BCE"), ScribeColor.Parse("#F2A7B5"), ScribeColor.Parse("#99D5C9"), ScribeColor.Parse("#F5D08A"), ScribeColor.Parse("#9EB8E8")],
    };

    internal static readonly ScribeTheme Newspaper = Default with
    {
        Name = "Newspaper",
        PrimaryColor = ScribeColor.Parse("#111111"),
        AccentColor = ScribeColor.Parse("#9C1C1C"),
        TextColor = ScribeColor.Parse("#1A1A1A"),
        SurfaceColor = ScribeColor.Parse("#F3EFE5"),
        MutedTextColor = ScribeColor.Parse("#5C5A53"),
        BorderColor = ScribeColor.Parse("#BBB3A3"),
        TableHeaderBackground = ScribeColor.Parse("#1A1A1A"),
        TableHeaderText = ScribeColor.Parse("#FAF7F0"),
        TableAlternatingRow = ScribeColor.Parse("#F1ECE2"),
        CodeBackground = ScribeColor.Parse("#EAE4D8"),
        HeadingFont = "Georgia",
        BodyFont = "Georgia",
        ChartPalette = [ScribeColor.Parse("#1A1A1A"), ScribeColor.Parse("#9C1C1C"), ScribeColor.Parse("#6B6458"), ScribeColor.Parse("#C2B59E")],
    };

    internal static readonly ScribeTheme Botanical = Default with
    {
        Name = "Botanical",
        PrimaryColor = ScribeColor.Parse("#2F5D50"),
        AccentColor = ScribeColor.Parse("#C18C5D"),
        TextColor = ScribeColor.Parse("#283A33"),
        SurfaceColor = ScribeColor.Parse("#F2F6EF"),
        MutedTextColor = ScribeColor.Parse("#5D7168"),
        BorderColor = ScribeColor.Parse("#CBD9CB"),
        TableHeaderBackground = ScribeColor.Parse("#2F5D50"),
        TableHeaderText = ScribeColor.Parse("#F6F1E7"),
        TableAlternatingRow = ScribeColor.Parse("#EFF4EC"),
        CodeBackground = ScribeColor.Parse("#E9F0E6"),
        HeadingFont = "Georgia",
        BodyFont = "Segoe UI",
        ChartPalette = [ScribeColor.Parse("#2F5D50"), ScribeColor.Parse("#C18C5D"), ScribeColor.Parse("#7A9E7E"), ScribeColor.Parse("#D4B483"), ScribeColor.Parse("#54776A")],
    };

    internal static readonly ScribeTheme Luxury = Default with
    {
        Name = "Luxury",
        PrimaryColor = ScribeColor.Parse("#17120E"),
        AccentColor = ScribeColor.Parse("#D4AF37"),
        TextColor = ScribeColor.Parse("#2B2118"),
        SurfaceColor = ScribeColor.Parse("#F7F1E6"),
        MutedTextColor = ScribeColor.Parse("#776653"),
        BorderColor = ScribeColor.Parse("#CDB68C"),
        TableHeaderBackground = ScribeColor.Parse("#17120E"),
        TableHeaderText = ScribeColor.Parse("#E8CF8D"),
        TableAlternatingRow = ScribeColor.Parse("#F5EDDF"),
        CodeBackground = ScribeColor.Parse("#F1E7D6"),
        HeadingFont = "Georgia",
        BodyFont = "Georgia",
        ChartPalette = [ScribeColor.Parse("#17120E"), ScribeColor.Parse("#D4AF37"), ScribeColor.Parse("#8A6A2F"), ScribeColor.Parse("#B8A78C")],
    };

    internal static readonly ScribeTheme Technology = Default with
    {
        Name = "Technology",
        PrimaryColor = ScribeColor.Parse("#0F766E"),
        AccentColor = ScribeColor.Parse("#06B6D4"),
        TextColor = ScribeColor.Parse("#102A33"),
        SurfaceColor = ScribeColor.Parse("#EFF9F8"),
        MutedTextColor = ScribeColor.Parse("#4A6670"),
        BorderColor = ScribeColor.Parse("#BFE0DE"),
        TableHeaderBackground = ScribeColor.Parse("#0F3D44"),
        TableHeaderText = ScribeColor.Parse("#ECFEFF"),
        TableAlternatingRow = ScribeColor.Parse("#EAF6F5"),
        CodeBackground = ScribeColor.Parse("#0F2930"),
        CodeTextColor = ScribeColor.Parse("#D7F5F2"),
        HeadingFont = "Segoe UI",
        BodyFont = "Segoe UI",
        MonospaceFont = "Consolas",
        ChartPalette = [ScribeColor.Parse("#0F766E"), ScribeColor.Parse("#06B6D4"), ScribeColor.Parse("#84CC16"), ScribeColor.Parse("#38BDF8"), ScribeColor.Parse("#14B8A6")],
    };

    internal static readonly ScribeTheme Colorful = Default with
    {
        Name = "Colorful",
        PrimaryColor = ScribeColor.Parse("#DB2777"),
        AccentColor = ScribeColor.Parse("#F59E0B"),
        TextColor = ScribeColor.Parse("#27272A"),
        SurfaceColor = ScribeColor.Parse("#FFF7ED"),
        MutedTextColor = ScribeColor.Parse("#6B7280"),
        BorderColor = ScribeColor.Parse("#FBCFE8"),
        TableHeaderBackground = ScribeColor.Parse("#DB2777"),
        TableHeaderText = ScribeColor.Parse("#FFFFFF"),
        TableAlternatingRow = ScribeColor.Parse("#FFF1F2"),
        CodeBackground = ScribeColor.Parse("#FEF3C7"),
        ChartPalette = [ScribeColor.Parse("#DB2777"), ScribeColor.Parse("#F59E0B"), ScribeColor.Parse("#10B981"), ScribeColor.Parse("#3B82F6"), ScribeColor.Parse("#8B5CF6"), ScribeColor.Parse("#EF4444"), ScribeColor.Parse("#14B8A6")],
    };
}
