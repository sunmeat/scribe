using System.Globalization;

namespace Sunmeat.Scribe;

/// <summary>Slide dimensions in points.</summary>
public readonly record struct ScribeSlideSize(double WidthPoints, double HeightPoints)
{
    /// <summary>13.333 × 7.5 inch widescreen (16:9).</summary>
    public static ScribeSlideSize Widescreen16x9 => new(960, 540);

    /// <summary>10 × 7.5 inch standard (4:3).</summary>
    public static ScribeSlideSize Standard4x3 => new(720, 540);

    /// <summary>Creates a custom slide size in points.</summary>
    public static ScribeSlideSize Custom(double widthPoints, double heightPoints)
    {
        if (!double.IsFinite(widthPoints) || !double.IsFinite(heightPoints) || widthPoints < 72 || heightPoints < 72 || widthPoints > 4032 || heightPoints > 4032)
        {
            throw new ScribeValidationException("Slide dimensions must be between 72 and 4032 points (1 to 56 inches).");
        }

        return new ScribeSlideSize(widthPoints, heightPoints);
    }
}

/// <summary>Built-in slide layout kinds.</summary>
public enum ScribeSlideLayout
{
    Title,
    TitleAndContent,
    TwoColumns,
    ThreeColumns,
    ImageWithText,
    FullScreenImage,
    SectionDivider,
    Quote,
    Timeline,
    Comparison,
    Statistics,
    Chart,
    Table,
    CodeExample,
    Conclusion,
}

/// <summary>Immutable presentation slide model.</summary>
public sealed record ScribeSlide
{
    public ScribeSlideLayout Layout { get; init; } = ScribeSlideLayout.TitleAndContent;

    public string? Title { get; init; }

    public string? Subtitle { get; init; }

    public IReadOnlyList<ScribeBlock> Blocks { get; init; } = [];

    public IReadOnlyList<ScribeBlock> LeftBlocks { get; init; } = [];

    public IReadOnlyList<ScribeBlock> CenterBlocks { get; init; } = [];

    public IReadOnlyList<ScribeBlock> RightBlocks { get; init; } = [];

    public string? SpeakerNotes { get; init; }
}

/// <summary>Immutable presentation model with its own theme and slide size.</summary>
public sealed record ScribePresentation
{
    public ScribeTheme Theme { get; init; } = ScribeTheme.Default;

    public ScribeMetadata Metadata { get; init; } = ScribeMetadata.Empty;

    public ScribeSlideSize Size { get; init; } = ScribeSlideSize.Widescreen16x9;

    public IReadOnlyList<ScribeSlide> Slides { get; init; } = [];
}

/// <summary>Fluent presentation builder.</summary>
public sealed class PresentationBuilder
{
    private readonly List<SlideBuilder> _slides = [];
    private ScribeTheme _theme = ScribeTheme.Default;
    private ScribeMetadata _metadata = ScribeMetadata.Empty;
    private ScribeSlideSize _size = ScribeSlideSize.Widescreen16x9;
    private CultureInfo _culture = CultureInfo.InvariantCulture;

    /// <summary>Sets the presentation title stored in document metadata.</summary>
    public PresentationBuilder Title(string title)
    {
        _metadata = _metadata with { Title = title };
        return this;
    }

    public PresentationBuilder Theme(ScribeTheme theme)
    {
        _theme = theme ?? throw new ArgumentNullException(nameof(theme));
        return this;
    }

    public PresentationBuilder Size(ScribeSlideSize size)
    {
        _size = ScribeSlideSize.Custom(size.WidthPoints, size.HeightPoints);
        return this;
    }

    public PresentationBuilder Widescreen() => Size(ScribeSlideSize.Widescreen16x9);

    public PresentationBuilder Standard() => Size(ScribeSlideSize.Standard4x3);

    public PresentationBuilder Culture(string cultureName)
    {
        _culture = ScribeRenderOptions.ResolveCulture(cultureName);
        return this;
    }

    public PresentationBuilder Metadata(Action<MetadataBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new MetadataBuilder(_metadata);
        configure(builder);
        _metadata = builder.Build();
        return this;
    }

    /// <summary>Adds a slide configured by the callback.</summary>
    public PresentationBuilder Slide(Action<SlideBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var slide = new SlideBuilder(_culture);
        configure(slide);
        _slides.Add(slide);
        return this;
    }

    /// <summary>Adds a preconfigured slide builder.</summary>
    public PresentationBuilder Slide(SlideBuilder slide)
    {
        ArgumentNullException.ThrowIfNull(slide);
        _slides.Add(slide);
        return this;
    }

    /// <summary>Creates an immutable snapshot.</summary>
    public ScribePresentation Build()
    {
        if (_slides.Count == 0)
        {
            throw new ScribeValidationException("A presentation needs at least one slide.");
        }

        if (_slides.Count > 2000)
        {
            throw new ScribeValidationException("A presentation cannot contain more than 2000 slides in this release.");
        }

        return new ScribePresentation
        {
            Theme = _theme,
            Metadata = _metadata,
            Size = _size,
            Slides = _slides.Select(slide => slide.Build()).ToArray(),
        };
    }

    /// <summary>Saves the presentation to a PPTX file.</summary>
    public ScribeRenderResult Save(string path) => ScribeExporter.SavePresentation(Build(), path);

    /// <summary>Saves the presentation asynchronously.</summary>
    public Task<ScribeRenderResult> SaveAsync(string path, CancellationToken cancellationToken = default)
        => ScribeExporter.SavePresentationAsync(Build(), path, cancellationToken: cancellationToken);

    /// <summary>Exports the presentation to a stream.</summary>
    public ScribeRenderResult Export(Stream destination, ScribeRenderOptions? options = null) => ScribeExporter.ExportPresentation(Build(), ScribeFormat.Pptx, destination, options);

    /// <summary>Exports the presentation to bytes.</summary>
    public byte[] ToBytes(ScribeRenderOptions? options = null) => ScribeExporter.ToPresentationBytes(Build(), ScribeFormat.Pptx, options);
}

/// <summary>Fluent builder for a slide.</summary>
public sealed class SlideBuilder
{
    private readonly CultureInfo _culture;
    private readonly List<ScribeBlock> _blocks = [];
    private readonly List<ScribeBlock> _left = [];
    private readonly List<ScribeBlock> _center = [];
    private readonly List<ScribeBlock> _right = [];
    private ScribeSlideLayout _layout = ScribeSlideLayout.TitleAndContent;
    private string? _title;
    private string? _subtitle;
    private string? _notes;
    private bool _layoutExplicit;

    internal SlideBuilder(CultureInfo culture)
    {
        _culture = culture;
    }

    public SlideBuilder Layout(ScribeSlideLayout layout)
    {
        _layout = layout;
        _layoutExplicit = true;
        return this;
    }

    public SlideBuilder Title(string title)
    {
        _title = title;
        return this;
    }

    public SlideBuilder Subtitle(string subtitle)
    {
        _subtitle = subtitle;
        return this;
    }

    public SlideBuilder Paragraph(string text)
    {
        _blocks.Add(new ScribeParagraph(text));
        return this;
    }

    public SlideBuilder Heading(string text)
    {
        _blocks.Add(new ScribeHeading(text, 2));
        return this;
    }

    public SlideBuilder Bullets(params string[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _blocks.Add(new ScribeList { Items = items.Select(item => new ScribeListItem(item ?? string.Empty)).ToArray() });
        return this;
    }

    public SlideBuilder Numbered(params string[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _blocks.Add(new ScribeList { Ordered = true, Items = items.Select(item => new ScribeListItem(item ?? string.Empty)).ToArray() });
        return this;
    }

    public SlideBuilder Quote(string text, string? attribution = null)
    {
        _blocks.Add(new ScribeBlockQuote(text, attribution));
        return this;
    }

    public SlideBuilder Code(string code, string? language = null)
    {
        _blocks.Add(new ScribeCodeBlock(code, language));
        return this;
    }

    public SlideBuilder Image(string path, Action<ImageOptionsBuilder>? configure = null) => Image(ScribeImageLoader.FromFile(path), configure);

    public SlideBuilder Image(byte[] data, Action<ImageOptionsBuilder>? configure = null) => Image(ScribeImageLoader.FromBytes(data), configure);

    public SlideBuilder Image(ScribeImage image, Action<ImageOptionsBuilder>? configure = null)
    {
        var options = new ImageOptionsBuilder(image);
        configure?.Invoke(options);
        _blocks.Add(options.Build() with { Alignment = ScribeTextAlignment.Center });
        return this;
    }

    public SlideBuilder Table<T>(IEnumerable<T> rows, Action<TableBuilder<T>>? configure = null)
    {
        var builder = new TableBuilder<T>(rows);
        configure?.Invoke(builder);
        _blocks.Add(builder.ToTable(_culture));
        return this;
    }

    public SlideBuilder Metric(string label, string value, string? hint = null)
    {
        _blocks.Add(new ScribeMetricCards { Metrics = [new ScribeMetric(label, value, hint)] });
        return this;
    }

    public SlideBuilder Metrics(IEnumerable<ScribeMetric> metrics)
    {
        _blocks.Add(new ScribeMetricCards { Metrics = metrics.ToArray() });
        return this;
    }

    public SlideBuilder Chart(ScribeChartDefinition chart)
    {
        _blocks.Add(new ScribeChartBlock(chart));
        return this;
    }

    public SlideBuilder Chart(ChartBuilder chart)
    {
        ArgumentNullException.ThrowIfNull(chart);
        _blocks.Add(new ScribeChartBlock(chart.Build()));
        return this;
    }

    public SlideBuilder Chart(Action<ChartBuilder> configure)
    {
        var chart = new ChartBuilder();
        configure(chart);
        _blocks.Add(new ScribeChartBlock(chart.Build()));
        return this;
    }

    /// <summary>Adds a QR code image to the slide.</summary>
    public SlideBuilder QrCode(string data, double size = 96)
    {
        ArgumentException.ThrowIfNullOrEmpty(data);
        _blocks.Add(new ScribeQrCode(data) { Size = size });
        return this;
    }

    /// <summary>Adds a linear barcode image to the slide.</summary>
    public SlideBuilder Barcode(string data, ScribeBarcodeFormat format = ScribeBarcodeFormat.Code128)
    {
        ArgumentException.ThrowIfNullOrEmpty(data);
        _blocks.Add(new ScribeBarcode(data, format));
        return this;
    }

    /// <summary>Contents of the left column for two-column and comparison layouts.</summary>
    public SlideBuilder Left(Action<SlideBuilder> configure) => ConfigureRegion(_left, configure);

    /// <summary>Contents of the right column for two-column and comparison layouts.</summary>
    public SlideBuilder Right(Action<SlideBuilder> configure) => ConfigureRegion(_right, configure);

    /// <summary>Contents of the center column for three-column layouts.</summary>
    public SlideBuilder Center(Action<SlideBuilder> configure) => ConfigureRegion(_center, configure);

    private SlideBuilder ConfigureRegion(List<ScribeBlock> region, Action<SlideBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var temporary = new SlideBuilder(_culture);
        configure(temporary);
        region.AddRange(temporary._blocks);
        return this;
    }

    public SlideBuilder Notes(string notes)
    {
        _notes = notes;
        return this;
    }

    internal ScribeSlide Build() => new()
    {
        Layout = _layoutExplicit || _left.Count == 0 ? _layout : ScribeSlideLayout.TwoColumns,
        Title = _title,
        Subtitle = _subtitle,
        Blocks = _blocks.ToArray(),
        LeftBlocks = _left.ToArray(),
        CenterBlocks = _center.ToArray(),
        RightBlocks = _right.ToArray(),
        SpeakerNotes = _notes,
    };
}
