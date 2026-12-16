using System.Runtime.CompilerServices;
using System.Text;

namespace Sunmeat.Scribe;

internal static class ScribeFacadePackage
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        ScribeRendererRegistry.EnsureBuiltInsLoaded();
    }
}

/// <summary>Settings for a configured Scribe client returned by Scribe.Create.</summary>
public sealed class ScribeOptions
{
    /// <summary>Theme applied to new builders unless overridden explicitly.</summary>
    public ScribeTheme? DefaultTheme { get; set; }

    /// <summary>Culture name used for new builders (for example "uk-UA").</summary>
    public string? DefaultCulture { get; set; }

    /// <summary>Registers a custom document renderer process-wide.</summary>
    public void AddRenderer(IScribeRenderer renderer) => ScribeRendererRegistry.Register(renderer);

    /// <summary>Registers a custom workbook renderer process-wide.</summary>
    public void AddWorkbookRenderer(IWorkbookRenderer renderer) => ScribeRendererRegistry.Register(renderer);

    /// <summary>Registers a custom presentation renderer process-wide.</summary>
    public void AddPresentationRenderer(IPresentationRenderer renderer) => ScribeRendererRegistry.Register(renderer);
}

/// <summary>A Scribe entry point with preconfigured defaults and optional custom renderer registrations.</summary>
public sealed class ScribeClient
{
    private readonly ScribeOptions _options;

    internal ScribeClient(ScribeOptions options)
    {
        _options = options;
    }

    /// <summary>Creates a configured document builder.</summary>
    public ScribeDocumentBuilder Document()
    {
        var builder = new ScribeDocumentBuilder();
        if (_options.DefaultTheme is not null) { builder.Theme(_options.DefaultTheme); }
        if (!string.IsNullOrWhiteSpace(_options.DefaultCulture)) { builder.Culture(_options.DefaultCulture!); }
        return builder;
    }

    public ScribeDocumentBuilder Pdf() => Document();

    public ScribeDocumentBuilder Word() => Document();

    public ScribeDocumentBuilder Html() => Document();

    public ScribeDocumentBuilder Markdown() => Document();

    public ReportBuilder Report()
    {
        var report = new ReportBuilder();
        if (_options.DefaultTheme is not null) { report.Theme(_options.DefaultTheme); }
        if (!string.IsNullOrWhiteSpace(_options.DefaultCulture)) { report.Culture(_options.DefaultCulture!); }
        return report;
    }

    public ExcelBuilder Excel()
    {
        var builder = new ExcelBuilder();
        if (_options.DefaultTheme is not null) { builder.ApplyTheme(_options.DefaultTheme); }
        if (!string.IsNullOrWhiteSpace(_options.DefaultCulture)) { builder.Culture(_options.DefaultCulture!); }
        return builder;
    }

    public PresentationBuilder Presentation()
    {
        var builder = new PresentationBuilder();
        if (_options.DefaultTheme is not null) { builder.Theme(_options.DefaultTheme); }
        if (!string.IsNullOrWhiteSpace(_options.DefaultCulture)) { builder.Culture(_options.DefaultCulture!); }
        return builder;
    }

    public ScribeCsvBuilder Csv() => new();

    public ChartBuilder Chart() => new();
}

/// <summary>The primary fluent entry point of Sunmeat.Scribe. Write once, publish anywhere.</summary>
public static class Scribe
{
    /// <summary>Creates a format-neutral document builder.</summary>
    public static ScribeDocumentBuilder Document()
    {
        ScribeRendererRegistry.EnsureBuiltInsLoaded();
        return new ScribeDocumentBuilder();
    }

    /// <summary>Creates a document builder for PDF output (add .PageSize/.Margins/.PageNumbers as needed).</summary>
    public static ScribeDocumentBuilder Pdf() => Document();

    /// <summary>Creates a document builder for Word output.</summary>
    public static ScribeDocumentBuilder Word() => Document();

    /// <summary>Creates a document builder for HTML output.</summary>
    public static ScribeDocumentBuilder Html() => Document();

    /// <summary>Creates a document builder for Markdown output.</summary>
    public static ScribeDocumentBuilder Markdown() => Document();

    /// <summary>Creates a workbook builder for XLSX output.</summary>
    public static ExcelBuilder Excel()
    {
        ScribeRendererRegistry.EnsureBuiltInsLoaded();
        return new ExcelBuilder();
    }

    /// <summary>Creates a presentation builder for PPTX output.</summary>
    public static PresentationBuilder Presentation()
    {
        ScribeRendererRegistry.EnsureBuiltInsLoaded();
        return new PresentationBuilder();
    }

    /// <summary>Creates a report builder that exports to any document format.</summary>
    public static ReportBuilder Report()
    {
        ScribeRendererRegistry.EnsureBuiltInsLoaded();
        return new ReportBuilder();
    }

    /// <summary>Creates a certificate builder.</summary>
    public static CertificateBuilder Certificate() => new();

    /// <summary>Creates an invoice builder with explicit decimal calculations.</summary>
    public static InvoiceBuilder Invoice() => new();

    /// <summary>Creates a chart builder for SVG, PNG or embedding into documents.</summary>
    public static ChartBuilder Chart() => new();

    /// <summary>Creates a reusable component builder.</summary>
    public static ScribeComponentBuilder Component() => ScribeComponent.Create();

    /// <summary>Creates a CSV/TSV configurator.</summary>
    public static ScribeCsvBuilder Csv() => new();

    /// <summary>Opens a DOCX template for safe placeholder rendering and batch generation.</summary>
    public static ScribeTemplate Template(string path) => new(path);

    /// <summary>Creates an entry point with default theme, culture and custom renderers.</summary>
    public static ScribeClient Create(Action<ScribeOptions>? configure = null)
    {
        ScribeRendererRegistry.EnsureBuiltInsLoaded();
        var options = new ScribeOptions();
        configure?.Invoke(options);
        return new ScribeClient(options);
    }

    /// <summary>Exports a collection of objects to a file format inferred from the extension (XLSX, CSV, TSV, JSON, HTML, Markdown, PDF, DOCX).</summary>
    public static ScribeRenderResult Export<T>(IEnumerable<T> data, string path)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!ScribeFormats.TryGetFormat(path, out var format))
        {
            throw new ScribeUnsupportedException($"Unsupported export format for '{Path.GetFileName(path)}'.");
        }

        switch (format)
        {
            case ScribeFormat.Xlsx:
                return new ExcelBuilder().Sheet("Sheet1").Table(data).Save(path);
            case ScribeFormat.Csv:
                return new ScribeCsvBuilder().Delimiter(',').Write(data, path) with { Format = ScribeFormat.Csv };
            case ScribeFormat.Tsv:
                return new ScribeCsvBuilder().Delimiter('\t').Write(data, path) with { Format = ScribeFormat.Tsv };
            case ScribeFormat.Json:
                return ScribeConvert.WriteJsonAtomic(ScribeTables.ToJson(ScribeTables.From(data), indented: true), path);
            case ScribeFormat.Html:
            case ScribeFormat.Markdown:
            case ScribeFormat.Pdf:
            case ScribeFormat.Docx:
                ScribeRendererRegistry.EnsureBuiltInsLoaded();
                return new ScribeDocumentBuilder().Table(data).Save(path);
            default:
                throw new ScribeUnsupportedException($"Collection export to {format} is not implemented. Supported: XLSX, CSV, TSV, JSON, HTML, Markdown, PDF and DOCX.");
        }
    }

    /// <summary>Exports a collection of objects into a chosen document format on a stream.</summary>
    public static ScribeRenderResult Export<T>(IEnumerable<T> data, Stream destination, ScribeFormat format)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(destination);
        switch (format)
        {
            case ScribeFormat.Xlsx:
                var workbookBuilder = new ExcelBuilder();
                workbookBuilder.Sheet("Sheet1").Table(data);
                return ScribeExporter.ExportWorkbook(workbookBuilder.Build(), format, destination);
            case ScribeFormat.Csv:
            case ScribeFormat.Tsv:
                return new ScribeCsvBuilder().Delimiter(format == ScribeFormat.Tsv ? '\t' : ',').Write(data, destination) with { Format = format };
            case ScribeFormat.Json:
                var bytes = new UTF8Encoding(false).GetBytes(ScribeTables.ToJson(ScribeTables.From(data), indented: true));
                destination.Write(bytes, 0, bytes.Length);
                return new ScribeRenderResult(format, [], null, bytes.Length);
            case ScribeFormat.Html:
            case ScribeFormat.Markdown:
            case ScribeFormat.Pdf:
            case ScribeFormat.Docx:
                return ScribeExporter.Export(new ScribeDocumentBuilder().Table(data).Build(), format, destination);
            default:
                throw new ScribeUnsupportedException($"Collection export to {format} is not implemented.");
        }
    }

    /// <summary>Returns true when a structural converter is available for the source and destination pair.</summary>
    public static bool CanConvert(ScribeFormat source, ScribeFormat destination) => ScribeConvert.CanConvert(source, destination);

    /// <summary>Returns all structural conversion pairs implemented by Scribe (without external engines).</summary>
    public static IReadOnlyList<ScribeConversionCapability> ConversionCapabilities => ScribeConvert.Capabilities;

    /// <summary>Converts a supported document to another format and reports formatting losses and warnings.</summary>
    public static Task<ConversionResult> ConvertAsync(string sourcePath, string destinationPath, CancellationToken cancellationToken = default)
        => ScribeConvert.ConvertAsync(sourcePath, destinationPath, cancellationToken);

    /// <summary>Creates a configured Scribe client.</summary>
    public static class Formats
    {
        /// <summary>Returns the declared capabilities of a format.</summary>
        public static ScribeFormatCapabilities GetCapabilities(ScribeFormat format) => ScribeFormats.GetCapabilities(format);

        /// <summary>Maps a file path or extension to a format.</summary>
        public static bool TryGetFormat(string pathOrExtension, out ScribeFormat format) => ScribeFormats.TryGetFormat(pathOrExtension, out format);

        /// <summary>Formats that have an active renderer in this process.</summary>
        public static IReadOnlyList<ScribeFormat> Available => ScribeFormats.GetAvailableFormats();

        public static string GetExtension(ScribeFormat format) => ScribeFormats.GetExtension(format);

        public static string GetContentType(ScribeFormat format) => ScribeFormats.GetContentType(format);
    }

    /// <summary>Localized built-in templates for invoices, receipts, certificates, diplomas and reports.</summary>
    public static class Templates
    {
        public static InvoiceBuilder Invoice(string language = "en") => ScribeTemplates.Invoice(language);

        public static InvoiceBuilder Receipt(string language = "en") => ScribeTemplates.Receipt(language);

        public static CertificateBuilder Certificate(string language = "en") => ScribeTemplates.Certificate(language);

        public static CertificateBuilder Diploma(string language = "en") => ScribeTemplates.Diploma(language);

        public static ReportBuilder Report(string language = "en") => ScribeTemplates.Report(language);
    }
}
