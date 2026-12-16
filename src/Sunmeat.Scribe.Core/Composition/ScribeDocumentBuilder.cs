using System.Globalization;

namespace Sunmeat.Scribe;

/// <summary>Fluent builder that composes a format-neutral ScribeDocument.</summary>
public sealed class ScribeDocumentBuilder
{
    private readonly List<ScribeBlock> _blocks = [];
    private ScribeMetadata _metadata = ScribeMetadata.Empty;
    private ScribeTheme _theme = ScribeTheme.Default;
    private ScribePageSettings _page = new();
    private ScribeHeaderFooter _header = ScribeHeaderFooter.Empty;
    private ScribeHeaderFooter _footer = ScribeHeaderFooter.Empty;
    private ScribeWatermark? _watermark;
    private CultureInfo _culture = CultureInfo.InvariantCulture;

    /// <summary>Creates an empty document builder with the default theme.</summary>
    public ScribeDocumentBuilder()
    {
    }

    internal IReadOnlyList<ScribeBlock> Blocks => _blocks;

    internal CultureInfo CurrentCulture => _culture;

    /// <summary>Uses a specific culture for values materialized by subsequent table calls.</summary>
    public ScribeDocumentBuilder Culture(CultureInfo culture)
    {
        _culture = culture ?? throw new ArgumentNullException(nameof(culture));
        return this;
    }

    /// <summary>Uses a specific culture name for values materialized by subsequent table calls.</summary>
    public ScribeDocumentBuilder Culture(string cultureName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cultureName);
        _culture = ScribeRenderOptions.ResolveCulture(cultureName);
        return this;
    }

    /// <summary>Adds a document title heading (level 1).</summary>
    public ScribeDocumentBuilder Title(string text) => Heading(text, 1);

    /// <summary>Adds a muted subtitle paragraph.</summary>
    public ScribeDocumentBuilder Subtitle(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _blocks.Add(new ScribeParagraph([new ScribeTextRun(text) { Italic = true, Color = _theme.MutedTextColor }]));
        return this;
    }

    /// <summary>Adds a heading of the given level (1-6).</summary>
    public ScribeDocumentBuilder Heading(string text, int level = 2)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (level is < 1 or > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(level), "Heading levels are 1 through 6.");
        }

        _blocks.Add(new ScribeHeading(text, level));
        return this;
    }

    /// <summary>Adds a paragraph with plain text.</summary>
    public ScribeDocumentBuilder Paragraph(string text, ScribeTextAlignment alignment = ScribeTextAlignment.Left)
    {
        ArgumentNullException.ThrowIfNull(text);
        _blocks.Add(new ScribeParagraph(text) { Alignment = alignment });
        return this;
    }

    /// <summary>Adds a rich paragraph configured through the builder.</summary>
    public ScribeDocumentBuilder Paragraph(Action<ParagraphBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var paragraph = new ParagraphBuilder();
        configure(paragraph);
        _blocks.Add(paragraph.Build());
        return this;
    }

    /// <summary>Adds a bulleted list.</summary>
    public ScribeDocumentBuilder Bullets(params string[] items) => Bullets((IEnumerable<string>)items);

    /// <summary>Adds a bulleted list.</summary>
    public ScribeDocumentBuilder Bullets(IEnumerable<string> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _blocks.Add(new ScribeList { Ordered = false, Items = items.Select(item => new ScribeListItem(item ?? string.Empty)).ToArray() });
        return this;
    }

    /// <summary>Adds a numbered list.</summary>
    public ScribeDocumentBuilder Numbered(params string[] items) => Numbered((IEnumerable<string>)items);

    /// <summary>Adds a numbered list.</summary>
    public ScribeDocumentBuilder Numbered(IEnumerable<string> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _blocks.Add(new ScribeList { Ordered = true, Items = items.Select(item => new ScribeListItem(item ?? string.Empty)).ToArray() });
        return this;
    }

    /// <summary>Adds a checklist.</summary>
    public ScribeDocumentBuilder Checklist(params string[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _blocks.Add(new ScribeList { Checklist = true, Items = items.Select(item => new ScribeListItem(item ?? string.Empty)).ToArray() });
        return this;
    }

    /// <summary>Adds a quoted block with an optional attribution.</summary>
    public ScribeDocumentBuilder Quote(string text, string? attribution = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        _blocks.Add(new ScribeBlockQuote(text, attribution));
        return this;
    }

    /// <summary>Adds a source code block. Language is a presentation hint, never executed.</summary>
    public ScribeDocumentBuilder CodeBlock(string code, string? language = null, bool lineNumbers = false)
    {
        ArgumentNullException.ThrowIfNull(code);
        _blocks.Add(new ScribeCodeBlock(code, language) { ShowLineNumbers = lineNumbers });
        return this;
    }

    /// <summary>Alias of CodeBlock.</summary>
    public ScribeDocumentBuilder Code(string code, string? language = null) => CodeBlock(code, language);

    /// <summary>Adds a typed table using explicit columns when configured, otherwise scalar properties discovered automatically.</summary>
    public ScribeDocumentBuilder Table<T>(IEnumerable<T> rows, Action<TableBuilder<T>>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var builder = new TableBuilder<T>(rows);
        configure?.Invoke(builder);
        _blocks.Add(builder.ToTable(_culture));
        return this;
    }

    /// <summary>Adds a typed table with custom cell factories.</summary>
    public ScribeDocumentBuilder Table<T>(IEnumerable<T> rows, Func<T, IReadOnlyList<ScribeTableCell>> cells, Action<TableBuilder<T>>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(cells);
        var builder = new TableBuilder<T>(rows, cells);
        configure?.Invoke(builder);
        _blocks.Add(builder.ToTable(_culture));
        return this;
    }

    /// <summary>Adds a pre-built table.</summary>
    public ScribeDocumentBuilder Table(ScribeTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        _blocks.Add(table);
        return this;
    }

    /// <summary>Adds a table copied from a DataTable.</summary>
    public ScribeDocumentBuilder Table(System.Data.DataTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        _blocks.Add(ScribeTableFrom.DataTable(table, _culture));
        return this;
    }

    /// <summary>Adds a raster image loaded from a local file with configured limits.</summary>
    public ScribeDocumentBuilder Image(string path, Action<ImageOptionsBuilder>? configure = null)
    {
        var image = ScribeImageLoader.FromFile(path);
        return AddImage(image, configure);
    }

    /// <summary>Adds a raster image from bytes.</summary>
    public ScribeDocumentBuilder Image(byte[] data, Action<ImageOptionsBuilder>? configure = null)
    {
        var image = ScribeImageLoader.FromBytes(data);
        return AddImage(image, configure);
    }

    /// <summary>Adds a raster image from a stream.</summary>
    public ScribeDocumentBuilder Image(Stream stream, Action<ImageOptionsBuilder>? configure = null)
    {
        var image = ScribeImageLoader.FromStream(stream);
        return AddImage(image, configure);
    }

    private ScribeDocumentBuilder AddImage(ScribeImage image, Action<ImageOptionsBuilder>? configure)
    {
        var options = new ImageOptionsBuilder(image);
        configure?.Invoke(options);
        _blocks.Add(options.Build());
        return this;
    }

    /// <summary>Adds a chart using a fluent chart builder.</summary>
    public ScribeDocumentBuilder Chart(Action<ChartBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new ChartBuilder();
        configure(builder);
        return Chart(builder.Build());
    }

    /// <summary>Adds a chart from an already built chart builder.</summary>
    public ScribeDocumentBuilder Chart(ChartBuilder chart)
    {
        ArgumentNullException.ThrowIfNull(chart);
        return Chart(chart.Build());
    }

    /// <summary>Adds a chart from an immutable chart definition.</summary>
    public ScribeDocumentBuilder Chart(ScribeChartDefinition chart)
    {
        ArgumentNullException.ThrowIfNull(chart);
        _blocks.Add(new ScribeChartBlock(chart));
        return this;
    }

    /// <summary>Adds a QR code that encodes the supplied data verbatim.</summary>
    public ScribeDocumentBuilder QrCode(string data, double size = 96)
    {
        ArgumentException.ThrowIfNullOrEmpty(data);
        if (!double.IsFinite(size) || size is < 16 or > 2000)
        {
            throw new ArgumentOutOfRangeException(nameof(size), "QR code size must be between 16 and 2000 points.");
        }

        _blocks.Add(new ScribeQrCode(data) { Size = size });
        return this;
    }

    /// <summary>Adds a linear barcode.</summary>
    public ScribeDocumentBuilder Barcode(string data, ScribeBarcodeFormat format = ScribeBarcodeFormat.Code128)
    {
        ArgumentException.ThrowIfNullOrEmpty(data);
        _blocks.Add(new ScribeBarcode(data, format));
        return this;
    }

    /// <summary>Adds a page break request.</summary>
    public ScribeDocumentBuilder PageBreak()
    {
        _blocks.Add(new ScribePageBreak());
        return this;
    }

    /// <summary>Adds a thematic horizontal rule.</summary>
    public ScribeDocumentBuilder HorizontalRule()
    {
        _blocks.Add(new ScribeHorizontalRule());
        return this;
    }

    /// <summary>Inserts a generated table of contents at this position.</summary>
    public ScribeDocumentBuilder TableOfContents(int maxLevel = 3, string? title = null)
    {
        if (maxLevel is < 1 or > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(maxLevel), "TOC depth must be between 1 and 6.");
        }

        _blocks.Add(new ScribeTableOfContents { MaxLevel = maxLevel, Title = title });
        return this;
    }

    /// <summary>Adds a summary-card row.</summary>
    public ScribeDocumentBuilder SummaryCards(IEnumerable<ScribeMetric> metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        _blocks.Add(new ScribeMetricCards { Metrics = metrics.ToArray() });
        return this;
    }

    /// <summary>Appends the blocks of a reusable component as immutable copies.</summary>
    public ScribeDocumentBuilder Add(ScribeComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);
        foreach (var block in component.Blocks)
        {
            _blocks.Add(block);
        }

        return this;
    }

    /// <summary>Configures document metadata.</summary>
    public ScribeDocumentBuilder Metadata(Action<MetadataBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new MetadataBuilder(_metadata);
        configure(builder);
        _metadata = builder.Build();
        return this;
    }

    public ScribeDocumentBuilder Theme(ScribeTheme theme)
    {
        _theme = theme ?? throw new ArgumentNullException(nameof(theme));
        return this;
    }

    public ScribeDocumentBuilder PageSize(PageSize size)
    {
        _page = _page with { Size = size };
        return this;
    }

    /// <summary>Sets a custom page size in points.</summary>
    public ScribeDocumentBuilder PageSize(double widthPoints, double heightPoints) => PageSize(Sunmeat.Scribe.PageSize.Custom(widthPoints, heightPoints));

    public ScribeDocumentBuilder Orientation(ScribeOrientation orientation)
    {
        _page = _page with { Orientation = orientation };
        return this;
    }

    public ScribeDocumentBuilder Landscape() => Orientation(ScribeOrientation.Landscape);

    public ScribeDocumentBuilder Portrait() => Orientation(ScribeOrientation.Portrait);

    /// <summary>Sets equal margins in points.</summary>
    public ScribeDocumentBuilder Margins(double points) => Margins(ScribeMargins.All(points));

    public ScribeDocumentBuilder Margins(double top, double right, double bottom, double left) => Margins(new ScribeMargins(top, right, bottom, left));

    public ScribeDocumentBuilder Margins(ScribeMargins margins)
    {
        _page = _page with { Margins = margins };
        return this;
    }

    /// <summary>Sets the page background color.</summary>
    public ScribeDocumentBuilder BackgroundColor(string hexColor)
    {
        _page = _page with { BackgroundColor = ScribeColor.Parse(hexColor) };
        return this;
    }

    /// <summary>Configures a header for the document.</summary>
    public ScribeDocumentBuilder Header(Action<HeaderFooterBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new HeaderFooterBuilder();
        configure(builder);
        _header = builder.Build();
        return this;
    }

    /// <summary>Configures a footer for the document.</summary>
    public ScribeDocumentBuilder Footer(Action<HeaderFooterBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new HeaderFooterBuilder();
        configure(builder);
        _footer = builder.Build();
        return this;
    }

    /// <summary>Adds a footer displaying the current page number and the total number of pages.</summary>
    public ScribeDocumentBuilder PageNumbers()
    {
        return Footer(footer => footer
            .Align(ScribeTextAlignment.Center)
            .PageNumber("Page ")
            .TotalPages(" of "));
    }

    /// <summary>Adds an explicitly requested diagonal text watermark.</summary>
    public ScribeDocumentBuilder Watermark(string text, double opacity = 0.15, double angle = -35)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        if (!double.IsFinite(opacity) || opacity is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(opacity), "Watermark opacity must be between 0 and 1.");
        }

        _watermark = new ScribeWatermark { Text = text, Opacity = opacity, Angle = angle };
        return this;
    }

    /// <summary>Creates an immutable document snapshot; later builder changes do not affect it.</summary>
    public ScribeDocument Build()
    {
        var document = new ScribeDocument
        {
            Metadata = _metadata,
            Theme = _theme,
            Page = _page,
            Sections = [new ScribeSection { Blocks = _blocks.ToArray() }],
            Header = _header,
            Footer = _footer,
            Watermark = _watermark,
        };
        ScribeDocumentValidator.Validate(document);
        return document;
    }

    /// <summary>Builds the document and writes it to the file format inferred from the extension.</summary>
    public ScribeRenderResult Save(string path) => ScribeExporter.Save(Build(), path);

    /// <summary>Builds the document and writes it to the file format inferred from the extension.</summary>
    public Task<ScribeRenderResult> SaveAsync(string path, CancellationToken cancellationToken = default)
        => ScribeExporter.SaveAsync(Build(), path, cancellationToken: cancellationToken);

    /// <summary>Exports the built document to a stream in the chosen format.</summary>
    public ScribeRenderResult Export(ScribeFormat format, Stream destination, ScribeRenderOptions? options = null)
        => ScribeExporter.Export(Build(), format, destination, options);

    /// <summary>Exports the built document asynchronously to a stream in the chosen format.</summary>
    public ValueTask<ScribeRenderResult> ExportAsync(ScribeFormat format, Stream destination, CancellationToken cancellationToken = default, ScribeRenderOptions? options = null)
        => ScribeExporter.ExportAsync(Build(), format, destination, options, cancellationToken);

    /// <summary>Exports the built document to a byte array in the chosen format.</summary>
    public byte[] ToBytes(ScribeFormat format, ScribeRenderOptions? options = null) => ScribeExporter.ToBytes(Build(), format, options);

    /// <summary>Exports the built document to a UTF-8 text string.</summary>
    public string ToString(ScribeFormat format, ScribeRenderOptions? options = null) => ScribeExporter.ToString(Build(), format, options);

    /// <summary>Exports the built document to PDF (requires the PDF renderer package).</summary>
    public byte[] ToPdf(ScribeRenderOptions? options = null) => ToBytes(ScribeFormat.Pdf, options);

    /// <summary>Exports the built document to HTML.</summary>
    public string ToHtml(ScribeRenderOptions? options = null) => ToString(ScribeFormat.Html, options);

    /// <summary>Exports the built document to Markdown.</summary>
    public string ToMarkdown(ScribeRenderOptions? options = null) => ToString(ScribeFormat.Markdown, options);
}

/// <summary>Fluent builder for a rich text paragraph.</summary>
public sealed class ParagraphBuilder
{
    private readonly List<ScribeTextRun> _runs = [];
    private ScribeTextAlignment _alignment = ScribeTextAlignment.Left;
    private double? _spaceAfter;
    private ScribeColor? _color;

    public ParagraphBuilder Text(string text)
    {
        _runs.Add(new ScribeTextRun(text ?? string.Empty) { Color = _color });
        return this;
    }

    public ParagraphBuilder Bold(string text)
    {
        _runs.Add(new ScribeTextRun(text ?? string.Empty) { Bold = true, Color = _color });
        return this;
    }

    public ParagraphBuilder Italic(string text)
    {
        _runs.Add(new ScribeTextRun(text ?? string.Empty) { Italic = true, Color = _color });
        return this;
    }

    public ParagraphBuilder Underline(string text)
    {
        _runs.Add(new ScribeTextRun(text ?? string.Empty) { Underline = true, Color = _color });
        return this;
    }

    public ParagraphBuilder Code(string text)
    {
        _runs.Add(new ScribeTextRun(text ?? string.Empty) { IsCode = true, Color = _color });
        return this;
    }

    public ParagraphBuilder Link(string text, string url)
    {
        ScribeLinkGuard.Validate(url);
        _runs.Add(new ScribeTextRun(text ?? string.Empty) { Link = url, Underline = true, Color = _color ?? ScribeColor.Parse("#4338CA") });
        return this;
    }

    public ParagraphBuilder Align(ScribeTextAlignment alignment)
    {
        _alignment = alignment;
        return this;
    }

    public ParagraphBuilder SpaceAfter(double points)
    {
        if (!double.IsFinite(points) || points < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(points), "Spacing cannot be negative.");
        }

        _spaceAfter = points;
        return this;
    }

    public ParagraphBuilder Color(string hexColor)
    {
        _color = ScribeColor.Parse(hexColor);
        return this;
    }

    internal ScribeParagraph Build() => new(_runs.ToArray()) { Alignment = _alignment, SpaceAfter = _spaceAfter };
}

/// <summary>Fluent image options builder.</summary>
public sealed class ImageOptionsBuilder
{
    private readonly ScribeImage _image;
    private double? _width;
    private double? _height;
    private ScribeTextAlignment _alignment = ScribeTextAlignment.Center;
    private string? _altText;
    private string? _caption;
    private bool _allowUpscale = true;

    internal ImageOptionsBuilder(ScribeImage image)
    {
        _image = image;
    }

    public ImageOptionsBuilder Width(double points)
    {
        if (!double.IsFinite(points) || points <= 0 || points > 10000)
        {
            throw new ArgumentOutOfRangeException(nameof(points), "Image width must be between 0 and 10000 points.");
        }

        _width = points;
        return this;
    }

    public ImageOptionsBuilder Height(double points)
    {
        if (!double.IsFinite(points) || points <= 0 || points > 10000)
        {
            throw new ArgumentOutOfRangeException(nameof(points), "Image height must be between 0 and 10000 points.");
        }

        _height = points;
        return this;
    }

    /// <summary>Fits the image to the available content width while preserving aspect ratio.</summary>
    public ImageOptionsBuilder Fit()
    {
        _width = null;
        _height = null;
        _allowUpscale = true;
        return this;
    }

    public ImageOptionsBuilder Align(ScribeTextAlignment alignment)
    {
        _alignment = alignment;
        return this;
    }

    public ImageOptionsBuilder AlignCenter() => Align(ScribeTextAlignment.Center);

    public ImageOptionsBuilder AltText(string text)
    {
        _altText = text;
        return this;
    }

    public ImageOptionsBuilder Caption(string text)
    {
        _caption = text;
        return this;
    }

    internal ScribeImage Build() => _image with
    {
        Width = _width,
        Height = _height,
        Alignment = _alignment,
        AltText = _altText,
        Caption = _caption,
        AllowUpscale = _allowUpscale,
    };
}

/// <summary>Fluent builder for document metadata.</summary>
public sealed class MetadataBuilder
{
    private ScribeMetadata _metadata;

    internal MetadataBuilder(ScribeMetadata metadata)
    {
        _metadata = metadata;
    }

    public MetadataBuilder Title(string? title) => Update(metadata => metadata with { Title = title });

    public MetadataBuilder Author(string? author) => Update(metadata => metadata with { Author = author });

    public MetadataBuilder Subject(string? subject) => Update(metadata => metadata with { Subject = subject });

    public MetadataBuilder Description(string? description) => Update(metadata => metadata with { Description = description });

    public MetadataBuilder Language(string? language) => Update(metadata => metadata with { Language = language });

    public MetadataBuilder CreatedAt(DateTimeOffset? value) => Update(metadata => metadata with { CreatedAt = value });

    public MetadataBuilder ModifiedAt(DateTimeOffset? value) => Update(metadata => metadata with { ModifiedAt = value });

    public MetadataBuilder Keywords(params string[] keywords)
        => Update(metadata => metadata with { Keywords = keywords.Where(keyword => !string.IsNullOrWhiteSpace(keyword)).Select(keyword => keyword.Trim()).ToArray() });

    public MetadataBuilder Property(string key, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return Update(metadata =>
        {
            var properties = new Dictionary<string, string>(metadata.CustomProperties, StringComparer.Ordinal) { [key] = value ?? string.Empty };
            return metadata with { CustomProperties = properties };
        });
    }

    private MetadataBuilder Update(Func<ScribeMetadata, ScribeMetadata> change)
    {
        _metadata = change(_metadata);
        return this;
    }

    internal ScribeMetadata Build() => _metadata;
}

/// <summary>Fluent header and footer builder.</summary>
public sealed class HeaderFooterBuilder
{
    private readonly List<ScribeBlock> _blocks = [];
    private readonly List<ScribeTextRun> _inline = [];
    private ScribeTextAlignment _alignment = ScribeTextAlignment.Left;
    private bool _showOnFirstPage = true;
    private bool _oddOnly;
    private bool _evenOnly;

    public HeaderFooterBuilder Text(string text)
    {
        _inline.Add(new ScribeTextRun(text ?? string.Empty));
        return this;
    }

    public HeaderFooterBuilder Bold(string text)
    {
        _inline.Add(new ScribeTextRun(text ?? string.Empty) { Bold = true });
        return this;
    }

    public HeaderFooterBuilder Align(ScribeTextAlignment alignment)
    {
        _alignment = alignment;
        return this;
    }

    public HeaderFooterBuilder PageNumber(string prefix = "")
    {
        _inline.Add(new ScribeTextRun { Field = ScribeTextFieldKind.PageNumber, FieldPrefix = prefix });
        return this;
    }

    public HeaderFooterBuilder TotalPages(string prefix = " of ")
    {
        _inline.Add(new ScribeTextRun { Field = ScribeTextFieldKind.TotalPages, FieldPrefix = prefix });
        return this;
    }

    public HeaderFooterBuilder Image(string path, double? widthPoints = null, string? altText = null)
    {
        var image = ScribeImageLoader.FromFile(path);
        _blocks.Add(image with { Width = widthPoints, AltText = altText, Alignment = _alignment });
        return this;
    }

    public HeaderFooterBuilder HideOnFirstPage()
    {
        _showOnFirstPage = false;
        return this;
    }

    public HeaderFooterBuilder OddPagesOnly()
    {
        _oddOnly = true;
        return this;
    }

    public HeaderFooterBuilder EvenPagesOnly()
    {
        _evenOnly = true;
        return this;
    }

    internal ScribeHeaderFooter Build()
    {
        if (_oddOnly && _evenOnly)
        {
            throw new ScribeValidationException("A header or footer cannot be both odd-pages-only and even-pages-only.");
        }

        var blocks = new List<ScribeBlock>();
        if (_inline.Count > 0)
        {
            blocks.Add(new ScribeParagraph(_inline.ToArray()) { Alignment = _alignment });
        }

        blocks.AddRange(_blocks);
        return new ScribeHeaderFooter
        {
            Blocks = blocks.ToArray(),
            ShowOnFirstPage = _showOnFirstPage,
            OddPagesOnly = _oddOnly,
            EvenPagesOnly = _evenOnly,
        };
    }
}

/// <summary>Reusable, immutable-by-copy document component.</summary>
public sealed class ScribeComponent
{
    internal ScribeComponent(IReadOnlyList<ScribeBlock> blocks)
    {
        Blocks = blocks;
    }

    internal IReadOnlyList<ScribeBlock> Blocks { get; }

    /// <summary>Starts building a reusable component.</summary>
    public static ScribeComponentBuilder Create() => new();
}

/// <summary>Builder for reusable components such as headers, footers and repeated sections.</summary>
public sealed class ScribeComponentBuilder
{
    private readonly ScribeDocumentBuilder _builder = new();

    public ScribeComponentBuilder Heading(string text, int level = 2) { _builder.Heading(text, level); return this; }

    public ScribeComponentBuilder Paragraph(string text) { _builder.Paragraph(text); return this; }

    public ScribeComponentBuilder Image(string path, Action<ImageOptionsBuilder>? configure = null) { _builder.Image(path, configure); return this; }

    public ScribeComponentBuilder Table<T>(IEnumerable<T> rows, Action<TableBuilder<T>>? configure = null) { _builder.Table(rows, configure); return this; }

    public ScribeComponentBuilder Bullets(params string[] items) { _builder.Bullets(items); return this; }

    public ScribeComponentBuilder CodeBlock(string code, string? language = null) { _builder.CodeBlock(code, language); return this; }

    public ScribeComponentBuilder Add(ScribeComponent component) { _builder.Add(component); return this; }

    internal ScribeComponent Build() => new(_builder.Blocks.ToArray());
}

/// <summary>Validates hyperlink targets accepted by builders.</summary>
public static class ScribeLinkGuard
{
    /// <summary>Accepts http(s), mailto, tel and in-document anchors; rejects script and file schemes.</summary>
    public static void Validate(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new ArgumentException("A hyperlink target cannot be empty.", nameof(url));
        }

        if (url.StartsWith('#'))
        {
            return;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https" or "mailto" or "tel"))
        {
            throw new ArgumentException($"Unsupported link scheme in '{url}'. Use http, https, mailto, tel or an in-document #anchor.", nameof(url));
        }
    }
}
