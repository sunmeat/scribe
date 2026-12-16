using System.Numerics;

namespace Sunmeat.Scribe;

/// <summary>Chart geometry kind. A chart may combine several series kinds.</summary>
public enum ScribeChartKind
{
    Bar,
    Line,
    Area,
    Pie,
    Doughnut,
    Scatter,
}

/// <summary>One series of a chart. Missing values are represented by null.</summary>
public sealed record ScribeChartSeries
{
    public string Name { get; init; } = string.Empty;

    public ScribeChartKind Kind { get; init; } = ScribeChartKind.Bar;

    public IReadOnlyList<string> Categories { get; init; } = [];

    public IReadOnlyList<double?> Values { get; init; } = [];

    public IReadOnlyList<double?> XValues { get; init; } = [];

    public IReadOnlyList<double?> YValues { get; init; } = [];
}

/// <summary>Complete, immutable chart definition.</summary>
public sealed record ScribeChartDefinition
{
    public string Title { get; init; } = string.Empty;

    public string? Subtitle { get; init; }

    public IReadOnlyList<ScribeChartSeries> Series { get; init; } = [];

    public bool ShowLegend { get; init; }

    public bool ShowValues { get; init; }

    public bool Stacked { get; init; }

    public bool Horizontal { get; init; }

    public ChartTheme Theme { get; init; } = ChartTheme.Modern;

    public double Width { get; init; } = 520;

    public double Height { get; init; } = 300;
}

/// <summary>Palette and surface colors used when drawing charts.</summary>
public sealed record ChartTheme
{
    public string Name { get; init; } = "Modern";

    public ScribeColor BackgroundColor { get; init; } = ScribeColor.Parse("#FFFFFF");

    public ScribeColor TextColor { get; init; } = ScribeColor.Parse("#1F2937");

    public ScribeColor GridColor { get; init; } = ScribeColor.Parse("#E5E7EB");

    public ScribeColor AxisColor { get; init; } = ScribeColor.Parse("#9CA3AF");

    public IReadOnlyList<ScribeColor> Palette { get; init; } =
    [
        ScribeColor.Parse("#4F46E5"),
        ScribeColor.Parse("#0EA5E9"),
        ScribeColor.Parse("#14B8A6"),
        ScribeColor.Parse("#F59E0B"),
        ScribeColor.Parse("#EC4899"),
        ScribeColor.Parse("#8B5CF6"),
        ScribeColor.Parse("#84CC16"),
    ];

    public static ChartTheme Modern => Presets.Modern;

    public static ChartTheme Corporate => Presets.Corporate;

    public static ChartTheme Minimal => Presets.Minimal;

    public static ChartTheme Dark => Presets.Dark;

    public static ChartTheme Colorful => Presets.Colorful;

    public static ChartTheme Academic => Presets.Academic;

    public static ChartTheme Elegant => Presets.Elegant;

    public static ChartTheme Monochrome => Presets.Monochrome;

    /// <summary>Creates a chart palette from a document theme.</summary>
    public static ChartTheme FromTheme(ScribeTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new ChartTheme
        {
            Name = theme.Name,
            BackgroundColor = theme.SurfaceColor,
            TextColor = theme.TextColor,
            GridColor = theme.BorderColor,
            AxisColor = theme.MutedTextColor,
            Palette = theme.ChartPalette.Count > 0 ? theme.ChartPalette : Modern.Palette,
        };
    }

    private static class Presets
    {
        internal static readonly ChartTheme Modern = new();

        internal static readonly ChartTheme Corporate = new()
        {
            Name = "Corporate",
            Palette = [ScribeColor.Parse("#0B3B70"), ScribeColor.Parse("#1D8FBE"), ScribeColor.Parse("#6B8EAF"), ScribeColor.Parse("#E0A53B"), ScribeColor.Parse("#2F6F4E")],
        };

        internal static readonly ChartTheme Minimal = new()
        {
            Name = "Minimal",
            GridColor = ScribeColor.Parse("#F0F0F0"),
            Palette = [ScribeColor.Parse("#18181B"), ScribeColor.Parse("#71717A"), ScribeColor.Parse("#A1A1AA"), ScribeColor.Parse("#D4D4D8")],
        };

        internal static readonly ChartTheme Dark = new()
        {
            Name = "Dark",
            BackgroundColor = ScribeColor.Parse("#111827"),
            TextColor = ScribeColor.Parse("#F3F4F6"),
            GridColor = ScribeColor.Parse("#374151"),
            AxisColor = ScribeColor.Parse("#9CA3AF"),
            Palette = [ScribeColor.Parse("#818CF8"), ScribeColor.Parse("#F472B6"), ScribeColor.Parse("#22D3EE"), ScribeColor.Parse("#FBBF24"), ScribeColor.Parse("#34D399")],
        };

        internal static readonly ChartTheme Colorful = new()
        {
            Name = "Colorful",
            Palette = [ScribeColor.Parse("#DB2777"), ScribeColor.Parse("#F59E0B"), ScribeColor.Parse("#10B981"), ScribeColor.Parse("#3B82F6"), ScribeColor.Parse("#8B5CF6"), ScribeColor.Parse("#EF4444"), ScribeColor.Parse("#14B8A6")],
        };

        internal static readonly ChartTheme Academic = new()
        {
            Name = "Academic",
            BackgroundColor = ScribeColor.Parse("#F8F5EE"),
            TextColor = ScribeColor.Parse("#1F2933"),
            GridColor = ScribeColor.Parse("#D6CDBB"),
            Palette = [ScribeColor.Parse("#1E3A5F"), ScribeColor.Parse("#9A6B2F"), ScribeColor.Parse("#496A81"), ScribeColor.Parse("#B79B6C")],
        };

        internal static readonly ChartTheme Elegant = new()
        {
            Name = "Elegant",
            BackgroundColor = ScribeColor.Parse("#FBF8F3"),
            TextColor = ScribeColor.Parse("#2A2330"),
            GridColor = ScribeColor.Parse("#D9CBB9"),
            Palette = [ScribeColor.Parse("#2C1B3D"), ScribeColor.Parse("#B8894A"), ScribeColor.Parse("#8E6A80"), ScribeColor.Parse("#D7BFA3")],
        };

        internal static readonly ChartTheme Monochrome = new()
        {
            Name = "Monochrome",
            Palette = [ScribeColor.Parse("#111111"), ScribeColor.Parse("#555555"), ScribeColor.Parse("#888888"), ScribeColor.Parse("#BBBBBB")],
        };
    }
}

/// <summary>Fluent chart definition builder.</summary>
public sealed class ChartBuilder
{
    private string _title = string.Empty;
    private string? _subtitle;
    private readonly List<ScribeChartSeries> _series = [];
    private bool _showLegend;
    private bool _showValues;
    private bool _stacked;
    private bool _horizontal;
    private ChartTheme _theme = ChartTheme.Modern;
    private double _width = 520;
    private double _height = 300;

    /// <summary>Sets the chart title.</summary>
    public ChartBuilder Title(string title)
    {
        _title = title ?? string.Empty;
        return this;
    }

    /// <summary>Sets an optional chart subtitle.</summary>
    public ChartBuilder Subtitle(string? subtitle)
    {
        _subtitle = subtitle;
        return this;
    }

    public ChartBuilder ShowLegend(bool show = true)
    {
        _showLegend = show;
        return this;
    }

    public ChartBuilder ShowValues(bool show = true)
    {
        _showValues = show;
        return this;
    }

    public ChartBuilder Theme(ChartTheme theme)
    {
        _theme = theme ?? throw new ArgumentNullException(nameof(theme));
        return this;
    }

    public ChartBuilder Theme(ScribeTheme theme) => Theme(ChartTheme.FromTheme(theme));

    /// <summary>Enables stacking of bar or area series.</summary>
    public ChartBuilder Stacked(bool stacked = true)
    {
        _stacked = stacked;
        return this;
    }

    /// <summary>Sets the logical chart size used by image and document renderers.</summary>
    public ChartBuilder Size(double width, double height)
    {
        if (!double.IsFinite(width) || !double.IsFinite(height) || width < 100 || height < 80 || width > 4000 || height > 4000)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Chart dimensions must be between 100×80 and 4000×4000.");
        }

        _width = width;
        _height = height;
        return this;
    }

    public ChartBuilder Bar(IEnumerable<string> categories, IEnumerable<double?> values, string? name = null)
        => AddCategorySeries(ScribeChartKind.Bar, categories, values, name);

    public ChartBuilder Bar<TValue>(IEnumerable<string> categories, IEnumerable<TValue> values, string? name = null)
        where TValue : struct, INumber<TValue>
        => AddCategorySeries(ScribeChartKind.Bar, categories, ToNullable(values), name);

    public ChartBuilder HorizontalBar(IEnumerable<string> categories, IEnumerable<double?> values, string? name = null)
    {
        _horizontal = true;
        return AddCategorySeries(ScribeChartKind.Bar, categories, values, name);
    }

    public ChartBuilder HorizontalBar<TValue>(IEnumerable<string> categories, IEnumerable<TValue> values, string? name = null)
        where TValue : struct, INumber<TValue>
    {
        _horizontal = true;
        return AddCategorySeries(ScribeChartKind.Bar, categories, ToNullable(values), name);
    }

    /// <summary>Adds a vertical column series (an alias of Bar used by spreadsheet terminology).</summary>
    public ChartBuilder Column(IEnumerable<string> categories, IEnumerable<double?> values, string? name = null)
        => AddCategorySeries(ScribeChartKind.Bar, categories, values, name);

    public ChartBuilder Line(IEnumerable<string> categories, IEnumerable<double?> values, string? name = null)
        => AddCategorySeries(ScribeChartKind.Line, categories, values, name);

    public ChartBuilder Line<TValue>(IEnumerable<string> categories, IEnumerable<TValue> values, string? name = null)
        where TValue : struct, INumber<TValue>
        => AddCategorySeries(ScribeChartKind.Line, categories, ToNullable(values), name);

    public ChartBuilder Area(IEnumerable<string> categories, IEnumerable<double?> values, string? name = null)
        => AddCategorySeries(ScribeChartKind.Area, categories, values, name);

    public ChartBuilder Area<TValue>(IEnumerable<string> categories, IEnumerable<TValue> values, string? name = null)
        where TValue : struct, INumber<TValue>
        => AddCategorySeries(ScribeChartKind.Area, categories, ToNullable(values), name);

    public ChartBuilder Pie(IEnumerable<string> labels, IEnumerable<double?> values, string? name = null)
        => AddCategorySeries(ScribeChartKind.Pie, labels, values, name);

    public ChartBuilder Pie<TValue>(IEnumerable<string> labels, IEnumerable<TValue> values, string? name = null)
        where TValue : struct, INumber<TValue>
        => AddCategorySeries(ScribeChartKind.Pie, labels, ToNullable(values), name);

    public ChartBuilder Doughnut(IEnumerable<string> labels, IEnumerable<double?> values, string? name = null)
        => AddCategorySeries(ScribeChartKind.Doughnut, labels, values, name);

    /// <summary>Adds a scatter series. X and Y arrays must have the same length.</summary>
    public ChartBuilder Scatter(string name, IEnumerable<double> xValues, IEnumerable<double> yValues)
    {
        ArgumentNullException.ThrowIfNull(xValues);
        ArgumentNullException.ThrowIfNull(yValues);
        var xs = xValues.Select(RequireFinite).ToArray();
        var ys = yValues.Select(RequireFinite).ToArray();
        if (xs.Length != ys.Length)
        {
            throw new ArgumentException("Scatter X and Y sequences must have the same length.", nameof(yValues));
        }

        _series.Add(new ScribeChartSeries
        {
            Name = name ?? string.Empty,
            Kind = ScribeChartKind.Scatter,
            XValues = xs.Select(value => (double?)value).ToArray(),
            YValues = ys.Select(value => (double?)value).ToArray(),
        });
        return this;
    }

    private ChartBuilder AddCategorySeries(ScribeChartKind kind, IEnumerable<string> categories, IEnumerable<double?> values, string? name)
    {
        ArgumentNullException.ThrowIfNull(categories);
        ArgumentNullException.ThrowIfNull(values);
        var categoryArray = categories.Select(category => category ?? string.Empty).ToArray();
        var valueArray = values.Select(value =>
        {
            if (value.HasValue)
            {
                RequireFinite(value.Value);
            }

            return value;
        }).ToArray();
        if (categoryArray.Length == 0)
        {
            throw new ArgumentException("A chart series needs at least one category.", nameof(categories));
        }

        if (categoryArray.Length != valueArray.Length)
        {
            throw new ArgumentException("Category and value sequences must have the same length.", nameof(values));
        }

        if (kind is ScribeChartKind.Pie or ScribeChartKind.Doughnut && valueArray.Any(value => value.HasValue && value.Value < 0))
        {
            throw new ArgumentException("Pie and doughnut charts cannot contain negative values.", nameof(values));
        }

        _series.Add(new ScribeChartSeries
        {
            Name = name ?? string.Empty,
            Kind = kind,
            Categories = categoryArray,
            Values = valueArray,
        });
        return this;
    }

    /// <summary>Creates an immutable chart definition.</summary>
    public ScribeChartDefinition Build()
    {
        if (_series.Count == 0)
        {
            throw new ScribeValidationException("A chart needs at least one series.");
        }

        var kinds = _series.Select(series => series.Kind).Distinct().ToArray();
        if ((_stacked || _horizontal || kinds.Contains(ScribeChartKind.Pie) || kinds.Contains(ScribeChartKind.Doughnut)) && kinds.Length > 1)
        {
            throw new ScribeValidationException("Pie, doughnut, stacked and horizontal chart modes cannot be combined with other series kinds.");
        }

        if (_series.Count(series => series.Kind == ScribeChartKind.Pie) > 1)
        {
            throw new ScribeValidationException("A pie chart supports exactly one series; use Doughnut with one series as well.");
        }

        return new ScribeChartDefinition
        {
            Title = _title,
            Subtitle = _subtitle,
            Series = _series.ToArray(),
            ShowLegend = _showLegend,
            ShowValues = _showValues,
            Stacked = _stacked,
            Horizontal = _horizontal,
            Theme = _theme,
            Width = _width,
            Height = _height,
        };
    }

    private static IEnumerable<double?> ToNullable<TValue>(IEnumerable<TValue> values)
        where TValue : struct, INumber<TValue>
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.Select(value => (double?)double.CreateChecked(value));
    }

    private static double RequireFinite(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Chart values must be finite. Use null for a missing value.");
        }

        return value;
    }
}
