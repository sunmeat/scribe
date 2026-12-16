using System.Reflection;
using System.Runtime.CompilerServices;

namespace Sunmeat.Scribe;

/// <summary>Document formats known to Scribe.</summary>
public enum ScribeFormat
{
    Pdf,
    Docx,
    Xlsx,
    Pptx,
    Html,
    Markdown,
    Csv,
    Tsv,
    Rtf,
    Odt,
    Ods,
    Odp,
    Epub,
    Json,
}

/// <summary>Declarative capability report for a format. Values reflect verified implementation, not aspirations.</summary>
public sealed record ScribeFormatCapabilities
{
    public ScribeFormat Format { get; init; }

    public bool Generate { get; init; }

    public bool Read { get; init; }

    public bool Edit { get; init; }

    public bool Render { get; init; }

    public bool Text { get; init; }

    public bool RichText { get; init; }

    public bool Images { get; init; }

    public bool Tables { get; init; }

    public bool NestedTables { get; init; }

    public bool Charts { get; init; }

    public bool Hyperlinks { get; init; }

    public bool PageBreaks { get; init; }

    public bool PageNumbers { get; init; }

    public bool Headers { get; init; }

    public bool Footers { get; init; }

    public bool TableOfContents { get; init; }

    public bool Bookmarks { get; init; }

    public bool BookmarksRequireFieldUpdate { get; init; }

    public bool QrCodes { get; init; }

    public bool Barcodes { get; init; }

    public bool EmbeddedFonts { get; init; }

    public bool AccessibilityMetadata { get; init; }

    public bool Encryption { get; init; }

    public bool DigitalSignatures { get; init; }

    public IReadOnlyList<string> Limitations { get; init; } = [];
}

/// <summary>Outcome of a render operation, including honest fallback diagnostics.</summary>
public sealed record ScribeRenderResult
{
    public ScribeRenderResult(ScribeFormat format, IReadOnlyList<ScribeWarning>? warnings = null, int? pageCount = null, long? sizeBytes = null)
    {
        Format = format;
        Warnings = warnings ?? Array.Empty<ScribeWarning>();
        PageCount = pageCount;
        SizeBytes = sizeBytes;
    }

    public ScribeFormat Format { get; init; }

    public IReadOnlyList<ScribeWarning> Warnings { get; init; }

    /// <summary>Number of pages or slides when the renderer knows it exactly.</summary>
    public int? PageCount { get; init; }

    /// <summary>Bytes written when known.</summary>
    public long? SizeBytes { get; init; }

    public bool HasWarnings => Warnings.Count > 0;
}

/// <summary>Immutable renderer interface for format-neutral documents.</summary>
public interface IScribeRenderer
{
    ScribeFormat Format { get; }

    ScribeFormatCapabilities Capabilities { get; }

    ValueTask<ScribeRenderResult> RenderAsync(
        ScribeDocument document,
        Stream destination,
        ScribeRenderOptions options,
        CancellationToken cancellationToken);
}

/// <summary>Renderer for specialized workbooks (XLSX and compatible formats).</summary>
public interface IWorkbookRenderer
{
    ScribeFormat Format { get; }

    ValueTask<ScribeRenderResult> RenderAsync(
        ScribeWorkbook workbook,
        Stream destination,
        ScribeRenderOptions options,
        CancellationToken cancellationToken);
}

/// <summary>Renderer for specialized presentations (PPTX and compatible formats).</summary>
public interface IPresentationRenderer
{
    ScribeFormat Format { get; }

    ValueTask<ScribeRenderResult> RenderAsync(
        ScribePresentation presentation,
        Stream destination,
        ScribeRenderOptions options,
        CancellationToken cancellationToken);
}

/// <summary>Process-wide registry of built-in and custom renderers.</summary>
public static class ScribeRendererRegistry
{
    private static readonly object Gate = new();
    private static readonly Dictionary<ScribeFormat, IScribeRenderer> DocumentRenderers = [];
    private static readonly Dictionary<ScribeFormat, IWorkbookRenderer> WorkbookRenderers = [];
    private static readonly Dictionary<ScribeFormat, IPresentationRenderer> PresentationRenderers = [];

    /// <summary>Adds or replaces a document renderer for its declared format.</summary>
    public static void Register(IScribeRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        lock (Gate)
        {
            DocumentRenderers[renderer.Format] = renderer;
        }
    }

    /// <summary>Adds or replaces a workbook renderer for its declared format.</summary>
    public static void Register(IWorkbookRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        lock (Gate)
        {
            WorkbookRenderers[renderer.Format] = renderer;
        }
    }

    /// <summary>Adds or replaces a presentation renderer for its declared format.</summary>
    public static void Register(IPresentationRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        lock (Gate)
        {
            PresentationRenderers[renderer.Format] = renderer;
        }
    }

    /// <summary>Finds a document renderer, loading known Scribe assemblies when necessary.</summary>
    public static IScribeRenderer? FindDocumentRenderer(ScribeFormat format)
    {
        EnsureBuiltInsLoaded();
        lock (Gate)
        {
            return DocumentRenderers.GetValueOrDefault(format);
        }
    }

    /// <summary>Finds a workbook renderer.</summary>
    public static IWorkbookRenderer? FindWorkbookRenderer(ScribeFormat format)
    {
        EnsureBuiltInsLoaded();
        lock (Gate)
        {
            return WorkbookRenderers.GetValueOrDefault(format);
        }
    }

    /// <summary>Finds a presentation renderer.</summary>
    public static IPresentationRenderer? FindPresentationRenderer(ScribeFormat format)
    {
        EnsureBuiltInsLoaded();
        lock (Gate)
        {
            return PresentationRenderers.GetValueOrDefault(format);
        }
    }

    private static int _loaded;

    /// <summary>Loads optional format packages that are present next to the application.</summary>
    public static void EnsureBuiltInsLoaded()
    {
        if (Interlocked.Exchange(ref _loaded, 1) == 1)
        {
            return;
        }

        foreach (var name in new[]
                 {
                     "Sunmeat.Scribe.Html", "Sunmeat.Scribe.Markdown", "Sunmeat.Scribe.Csv",
                     "Sunmeat.Scribe.Pdf", "Sunmeat.Scribe.Word", "Sunmeat.Scribe.Excel", "Sunmeat.Scribe.PowerPoint",
                 })
        {
            try
            {
                var assembly = Assembly.Load(name);
                RuntimeHelpers.RunModuleConstructor(assembly.ManifestModule.ModuleHandle);
            }
            catch (FileNotFoundException)
            {
                // Optional package not referenced by the application.
            }
            catch (FileLoadException)
            {
                // The package exists but could not be loaded in this environment.
            }
        }
    }
}

/// <summary>Built-in format capabilities and extension mapping.</summary>
public static class ScribeFormats
{
    private static readonly Dictionary<string, ScribeFormat> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = ScribeFormat.Pdf,
        [".docx"] = ScribeFormat.Docx,
        [".xlsx"] = ScribeFormat.Xlsx,
        [".pptx"] = ScribeFormat.Pptx,
        [".html"] = ScribeFormat.Html,
        [".htm"] = ScribeFormat.Html,
        [".md"] = ScribeFormat.Markdown,
        [".markdown"] = ScribeFormat.Markdown,
        [".csv"] = ScribeFormat.Csv,
        [".tsv"] = ScribeFormat.Tsv,
        [".json"] = ScribeFormat.Json,
    };

    private static readonly Dictionary<ScribeFormat, ScribeFormatCapabilities> Capabilities = new()
    {
        [ScribeFormat.Pdf] = new()
        {
            Format = ScribeFormat.Pdf,
            Generate = true,
            Text = true,
            RichText = true,
            Images = true,
            Tables = true,
            Charts = true,
            Hyperlinks = true,
            PageBreaks = true,
            PageNumbers = true,
            Headers = true,
            Footers = true,
            TableOfContents = true,
            Bookmarks = true,
            QrCodes = true,
            AccessibilityMetadata = true,
            Limitations =
            [
                "PDFsharp 6.2.4 embeds the bundled DejaVu fonts. Custom fonts can be registered with ScribePdfFonts.Register; complex shaping, bidi and CJK glyphs are not provided.",
                "No tagged PDF/UA or PDF/A claim is made.",
                "Nested tables and shape drawing are not supported; tables can span pages with repeating headers.",
                "Text uses simple left-to-right layout. Complex shaping and bidi reordering are not performed.",
            ],
        },
        [ScribeFormat.Docx] = new()
        {
            Format = ScribeFormat.Docx,
            Generate = true,
            Read = true,
            Edit = true,
            Text = true,
            RichText = true,
            Images = true,
            Tables = true,
            Charts = true,
            Hyperlinks = true,
            PageBreaks = true,
            PageNumbers = true,
            Headers = true,
            Footers = true,
            Bookmarks = true,
            BookmarksRequireFieldUpdate = true,
            QrCodes = true,
            AccessibilityMetadata = true,
            Limitations =
            [
                "Table of contents is inserted as a Word TOC field and requires updating fields in Word or LibreOffice.",
                "No footnotes or comments generation in this release.",
                "Nested tables and shapes beyond image and chart embeddings are not generated.",
            ],
        },
        [ScribeFormat.Xlsx] = new()
        {
            Format = ScribeFormat.Xlsx,
            Generate = true,
            Read = true,
            Edit = true,
            Text = true,
            RichText = true,
            Images = false,
            Tables = true,
            Charts = false,
            Hyperlinks = true,
            PageBreaks = false,
            PageNumbers = false,
            Headers = false,
            Footers = false,
            Limitations =
            [
                "Formulas are stored as expressions; cached values are not calculated by Scribe. Excel recalculates on open.",
                "Charts in worksheets are not implemented; chart blocks and chart builders are reported as unsupported.",
                "No XLS (BIFF) support. No macros (.xlsm) are generated or executed.",
            ],
        },
        [ScribeFormat.Pptx] = new()
        {
            Format = ScribeFormat.Pptx,
            Generate = true,
            Text = true,
            RichText = true,
            Images = true,
            Tables = true,
            Charts = false,
            Hyperlinks = true,
            PageNumbers = true,
            Headers = false,
            Footers = false,
            Limitations =
            [
                "Charts inside slides are not implemented; use the chart helpers or a vector chart image.",
                "Animations, transitions, audio and video embedding are not supported.",
                "Slide layouts are supplied by Scribe with fixed title/body placeholders; no template master editing.",
            ],
        },
        [ScribeFormat.Html] = new()
        {
            Format = ScribeFormat.Html,
            Generate = true,
            Text = true,
            RichText = true,
            Images = true,
            Tables = true,
            Charts = true,
            Hyperlinks = true,
            PageBreaks = true,
            TableOfContents = true,
            QrCodes = true,
            AccessibilityMetadata = true,
            Limitations =
            [
                "Page headers/footers and page numbers are rendered as print-oriented CSS only where a browser prints them.",
            ],
        },
        [ScribeFormat.Markdown] = new()
        {
            Format = ScribeFormat.Markdown,
            Generate = true,
            Read = true,
            Text = true,
            RichText = true,
            Images = true,
            Tables = true,
            Hyperlinks = true,
            PageBreaks = true,
            Limitations =
            [
                "Charts, QR codes, barcodes and colored styling have no native Markdown representation and are reported as warnings or fallbacks.",
            ],
        },
        [ScribeFormat.Csv] = new()
        {
            Format = ScribeFormat.Csv,
            Generate = true,
            Read = true,
            Text = true,
            Tables = true,
            Headers = true,
            Limitations = ["Flat records only: one table per file, no formulas or styling."],
        },
        [ScribeFormat.Tsv] = new()
        {
            Format = ScribeFormat.Tsv,
            Generate = true,
            Read = true,
            Text = true,
            Tables = true,
            Headers = true,
            Limitations = ["Flat records only: one table per file, no formulas or styling."],
        },
        [ScribeFormat.Json] = new()
        {
            Format = ScribeFormat.Json,
            Generate = true,
            Text = true,
            Limitations = ["JSON is emitted for invoice data and flat tabular exports only; there is no generic JSON document renderer."],
        },
    };

    static ScribeFormats()
    {
        RegisterFormat(ScribeFormat.Pdf, ".pdf", "application/pdf");
        RegisterFormat(ScribeFormat.Docx, ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
        RegisterFormat(ScribeFormat.Xlsx, ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        RegisterFormat(ScribeFormat.Pptx, ".pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation");
        RegisterFormat(ScribeFormat.Html, ".html", "text/html");
        RegisterFormat(ScribeFormat.Markdown, ".md", "text/markdown");
        RegisterFormat(ScribeFormat.Csv, ".csv", "text/csv");
        RegisterFormat(ScribeFormat.Tsv, ".tsv", "text/tab-separated-values");
        RegisterFormat(ScribeFormat.Json, ".json", "application/json");
    }

    private static readonly Dictionary<ScribeFormat, (string Extension, string ContentType)> Metadata = [];

    private static void RegisterFormat(ScribeFormat format, string extension, string contentType)
        => Metadata[format] = (extension, contentType);

    /// <summary>Returns the declared capabilities of a format, including formats that are not yet implemented.</summary>
    public static ScribeFormatCapabilities GetCapabilities(ScribeFormat format)
    {
        return Capabilities.TryGetValue(format, out var capabilities)
            ? capabilities
            : new ScribeFormatCapabilities
            {
                Format = format,
                Limitations = ["Not implemented in this release."],
            };
    }

    /// <summary>Determines a format from a file extension, ignoring case.</summary>
    public static bool TryGetFormat(string pathOrExtension, out ScribeFormat format)
    {
        ArgumentNullException.ThrowIfNull(pathOrExtension);
        var extension = Path.GetExtension(pathOrExtension);
        if (string.IsNullOrEmpty(extension))
        {
            extension = pathOrExtension.StartsWith('.') ? pathOrExtension : "." + pathOrExtension;
        }

        return Extensions.TryGetValue(extension, out format);
    }

    /// <summary>Returns the canonical extension including the leading dot.</summary>
    public static string GetExtension(ScribeFormat format)
        => Metadata.TryGetValue(format, out var metadata) ? metadata.Extension : throw new ScribeUnsupportedException($"Format {format} has no registered file extension in this release.");

    /// <summary>Returns the MIME content type for a format.</summary>
    public static string GetContentType(ScribeFormat format)
        => Metadata.TryGetValue(format, out var metadata) ? metadata.ContentType : "application/octet-stream";

    /// <summary>Returns the formats that have a working document, workbook or presentation renderer in the current process.</summary>
    public static IReadOnlyList<ScribeFormat> GetAvailableFormats()
    {
        ScribeRendererRegistry.EnsureBuiltInsLoaded();
        return Metadata.Keys.Where(format =>
            ScribeRendererRegistry.FindDocumentRenderer(format) is not null ||
            ScribeRendererRegistry.FindWorkbookRenderer(format) is not null ||
            ScribeRendererRegistry.FindPresentationRenderer(format) is not null).OrderBy(format => format).ToArray();
    }
}
