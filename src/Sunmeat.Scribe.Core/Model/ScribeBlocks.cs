namespace Sunmeat.Scribe;

/// <summary>Horizontal alignment shared by paragraphs, table cells and images.</summary>
public enum ScribeTextAlignment
{
    Left,
    Center,
    Right,
    Justify,
}

/// <summary>Base type for every format-neutral document block.</summary>
public abstract record ScribeBlock;

/// <summary>A heading. Levels 1 to 6 form the document outline.</summary>
public sealed record ScribeHeading : ScribeBlock
{
    public ScribeHeading()
    {
    }

    public ScribeHeading(string text, int level = 1)
    {
        Text = text ?? string.Empty;
        Level = level;
    }

    public string Text { get; init; } = string.Empty;

    public int Level { get; init; } = 1;

    public bool IncludeInTableOfContents { get; init; } = true;
}

/// <summary>Dynamic text fields that a renderer resolves when paging is known.</summary>
public enum ScribeTextFieldKind
{
    None,
    PageNumber,
    TotalPages,
    DocumentTitle,
    CurrentDate,
}

/// <summary>A formatted text span. A null link means ordinary text.</summary>
public sealed record ScribeTextRun
{
    public ScribeTextRun()
    {
    }

    public ScribeTextRun(string text)
    {
        Text = text ?? string.Empty;
    }

    public string Text { get; init; } = string.Empty;

    public bool Bold { get; init; }

    public bool Italic { get; init; }

    public bool Underline { get; init; }

    public bool Strikethrough { get; init; }

    public bool IsCode { get; init; }

    public string? FontFamily { get; init; }

    public double? FontSize { get; init; }

    public ScribeColor? Color { get; init; }

    /// <summary>An absolute HTTP(S) URL, a mailto/tel link or an in-document #anchor.</summary>
    public string? Link { get; init; }

    /// <summary>A dynamic field resolved by the renderer inside headers and footers.</summary>
    public ScribeTextFieldKind Field { get; init; }

    /// <summary>Optional prefix shown before a field value, for example "Page ".</summary>
    public string? FieldPrefix { get; init; }

    /// <summary>Optional suffix shown after a field value, for example " of ".</summary>
    public string? FieldSuffix { get; init; }
}

/// <summary>A paragraph made of styled text runs.</summary>
public sealed record ScribeParagraph : ScribeBlock
{
    public ScribeParagraph()
    {
    }

    public ScribeParagraph(string text)
    {
        Runs = [new ScribeTextRun(text ?? string.Empty)];
    }

    public ScribeParagraph(IEnumerable<ScribeTextRun> runs)
    {
        ArgumentNullException.ThrowIfNull(runs);
        Runs = runs.ToArray();
    }

    public IReadOnlyList<ScribeTextRun> Runs { get; init; } = [];

    public ScribeTextAlignment Alignment { get; init; } = ScribeTextAlignment.Left;

    public double? SpaceAfter { get; init; }

    public ScribeColor? Color { get; init; }

    public string PlainText => string.Concat(Runs.Select(run => run.Text));
}

/// <summary>An item in a bulleted, numbered or checklist block.</summary>
public sealed record ScribeListItem
{
    public ScribeListItem()
    {
    }

    public ScribeListItem(string text, int level = 0)
    {
        Text = text ?? string.Empty;
        Level = level;
    }

    public string Text { get; init; } = string.Empty;

    public int Level { get; init; }

    public bool IsChecked { get; init; }
}

/// <summary>A bulleted, numbered or checklist list. Checklist items use IsChecked.</summary>
public sealed record ScribeList : ScribeBlock
{
    public IReadOnlyList<ScribeListItem> Items { get; init; } = [];

    public bool Ordered { get; init; }

    public bool Checklist { get; init; }
}

/// <summary>A quotation with optional attribution.</summary>
public sealed record ScribeBlockQuote : ScribeBlock
{
    public ScribeBlockQuote()
    {
    }

    public ScribeBlockQuote(string text, string? attribution = null)
    {
        Runs = [new ScribeTextRun(text ?? string.Empty)];
        Attribution = attribution;
    }

    public IReadOnlyList<ScribeTextRun> Runs { get; init; } = [];

    public string? Attribution { get; init; }

    public string PlainText => string.Concat(Runs.Select(run => run.Text));
}

/// <summary>A block of source code. Highlighting is a best-effort presentation aid.</summary>
public sealed record ScribeCodeBlock : ScribeBlock
{
    public ScribeCodeBlock()
    {
    }

    public ScribeCodeBlock(string code, string? language = null)
    {
        Code = code ?? string.Empty;
        Language = language;
    }

    public string Code { get; init; } = string.Empty;

    public string? Language { get; init; }

    public bool ShowLineNumbers { get; init; }

    public bool DarkTheme { get; init; }
}

/// <summary>A raster image embedded in the document.</summary>
public sealed record ScribeImage : ScribeBlock
{
    public ScribeImage()
    {
    }

    public ScribeImage(byte[] data, string mediaType)
    {
        Data = data ?? throw new ArgumentNullException(nameof(data));
        MediaType = mediaType ?? throw new ArgumentNullException(nameof(mediaType));
    }

    public byte[] Data { get; init; } = [];

    public string MediaType { get; init; } = "application/octet-stream";

    /// <summary>Optional display width in points. Aspect ratio is preserved unless Height is also set.</summary>
    public double? Width { get; init; }

    public double? Height { get; init; }

    public ScribeTextAlignment Alignment { get; init; } = ScribeTextAlignment.Center;

    public string? AltText { get; init; }

    public string? Caption { get; init; }

    /// <summary>When false, the image is placed without upscaling beyond its intrinsic size.</summary>
    public bool AllowUpscale { get; init; } = true;
}

/// <summary>A page break request. Renderers that paginate on their own may ignore it with a warning.</summary>
public sealed record ScribePageBreak : ScribeBlock;

/// <summary>A thematic horizontal rule.</summary>
public sealed record ScribeHorizontalRule : ScribeBlock;

/// <summary>Marks where renderers insert a generated table of contents.</summary>
public sealed record ScribeTableOfContents : ScribeBlock
{
    public string? Title { get; init; }

    public int MaxLevel { get; init; } = 3;
}

/// <summary>Supported linear barcode symbologies.</summary>
public enum ScribeBarcodeFormat
{
    Code128,
    Code39,
    Ean13,
    Ean8,
    UpcA,
}

/// <summary>A QR code request. Data is embedded verbatim without authentication claims.</summary>
public sealed record ScribeQrCode : ScribeBlock
{
    public ScribeQrCode()
    {
    }

    public ScribeQrCode(string data)
    {
        Data = data ?? throw new ArgumentNullException(nameof(data));
    }

    public string Data { get; init; } = string.Empty;

    public double Size { get; init; } = 96;

    public ScribeColor Color { get; init; } = ScribeColor.Parse("#000000");

    public ScribeColor BackgroundColor { get; init; } = ScribeColor.Parse("#FFFFFF");
}

/// <summary>A linear barcode request.</summary>
public sealed record ScribeBarcode : ScribeBlock
{
    public ScribeBarcode()
    {
    }

    public ScribeBarcode(string data, ScribeBarcodeFormat format = ScribeBarcodeFormat.Code128)
    {
        Data = data ?? throw new ArgumentNullException(nameof(data));
        Format = format;
    }

    public string Data { get; init; } = string.Empty;

    public ScribeBarcodeFormat Format { get; init; } = ScribeBarcodeFormat.Code128;

    public double Width { get; init; } = 180;

    public double Height { get; init; } = 56;

    public bool ShowText { get; init; } = true;
}

/// <summary>A single KPI or summary card value.</summary>
public sealed record ScribeMetric
{
    public ScribeMetric()
    {
    }

    public ScribeMetric(string label, string value, string? hint = null)
    {
        Label = label ?? string.Empty;
        Value = value ?? string.Empty;
        Hint = hint;
    }

    public string Label { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;

    public string? Hint { get; init; }
}

/// <summary>A row of summary cards.</summary>
public sealed record ScribeMetricCards : ScribeBlock
{
    public IReadOnlyList<ScribeMetric> Metrics { get; init; } = [];
}

/// <summary>A chart block.</summary>
public sealed record ScribeChartBlock : ScribeBlock
{
    public ScribeChartBlock()
    {
    }

    public ScribeChartBlock(ScribeChartDefinition chart)
    {
        Chart = chart ?? throw new ArgumentNullException(nameof(chart));
    }

    public ScribeChartDefinition Chart { get; init; } = new();
}

/// <summary>An application-defined block. Unknown renderers must report it in strict mode.</summary>
public sealed record ScribeCustomBlock : ScribeBlock
{
    public ScribeCustomBlock()
    {
    }

    public ScribeCustomBlock(string name, object? data = null)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Data = data;
    }

    public string Name { get; init; } = string.Empty;

    public object? Data { get; init; }
}

/// <summary>An explicit watermark. Scribe never adds watermarks on its own.</summary>
public sealed record ScribeWatermark
{
    public string? Text { get; init; }

    public byte[]? ImageData { get; init; }

    public string? ImageMediaType { get; init; }

    public double Opacity { get; init; } = 0.15;

    public double Angle { get; init; } = -35;

    public ScribeColor Color { get; init; } = ScribeColor.Parse("#6B7280");

    public double FontSize { get; init; } = 64;
}

/// <summary>Header or footer content.</summary>
public sealed record ScribeHeaderFooter
{
    public static ScribeHeaderFooter Empty { get; } = new();

    public IReadOnlyList<ScribeBlock> Blocks { get; init; } = [];

    public bool ShowOnFirstPage { get; init; } = true;

    /// <summary>When supported by a renderer, place this on odd pages only.</summary>
    public bool OddPagesOnly { get; init; }

    /// <summary>When supported by a renderer, place this on even pages only.</summary>
    public bool EvenPagesOnly { get; init; }

    public bool IsEmpty => Blocks.Count == 0;
}

/// <summary>A section groups blocks and optional headers and footers.</summary>
public sealed record ScribeSection
{
    public string? Name { get; init; }

    public IReadOnlyList<ScribeBlock> Blocks { get; init; } = [];

    public ScribeHeaderFooter? Header { get; init; }

    public ScribeHeaderFooter? Footer { get; init; }
}
