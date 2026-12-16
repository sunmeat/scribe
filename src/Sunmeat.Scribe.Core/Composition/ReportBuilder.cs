using System.Globalization;

namespace Sunmeat.Scribe;

/// <summary>Fluent report builder built on the same format-neutral document model used by every renderer.</summary>
public sealed class ReportBuilder
{
    private readonly ScribeDocumentBuilder _document = new();
    private readonly List<ScribeMetric> _pendingMetrics = [];
    private CultureInfo _culture = CultureInfo.InvariantCulture;

    /// <summary>Sets the report title.</summary>
    public ReportBuilder Title(string title)
    {
        FlushMetrics();
        _document.Title(title);
        return this;
    }

    public ReportBuilder Subtitle(string subtitle)
    {
        FlushMetrics();
        _document.Subtitle(subtitle);
        return this;
    }

    public ReportBuilder Heading(string text, int level = 2)
    {
        FlushMetrics();
        _document.Heading(text, level);
        return this;
    }

    public ReportBuilder Paragraph(string text)
    {
        FlushMetrics();
        _document.Paragraph(text);
        return this;
    }

    public ReportBuilder Bullets(params string[] items)
    {
        FlushMetrics();
        _document.Bullets(items);
        return this;
    }

    /// <summary>Adds a quoted block with an optional attribution.</summary>
    public ReportBuilder Quote(string text, string? attribution = null)
    {
        FlushMetrics();
        _document.Quote(text, attribution);
        return this;
    }

    /// <summary>Adds a KPI card. Consecutive Metric calls are grouped into one summary row.</summary>
    public ReportBuilder Metric(string label, object? value, string? hint = null, string? format = null)
    {
        var text = ScribeFormatting.FormatValue(value, format, _culture);
        _pendingMetrics.Add(new ScribeMetric(label, text, hint));
        return this;
    }

    public ReportBuilder SummaryCards(IEnumerable<ScribeMetric> metrics)
    {
        FlushMetrics();
        _document.SummaryCards(metrics);
        return this;
    }

    public ReportBuilder Chart(Action<ChartBuilder> configure)
    {
        FlushMetrics();
        _document.Chart(configure);
        return this;
    }

    public ReportBuilder Chart(ScribeChartDefinition chart)
    {
        FlushMetrics();
        _document.Chart(chart);
        return this;
    }

    public ReportBuilder Chart(ChartBuilder chart)
    {
        FlushMetrics();
        _document.Chart(chart);
        return this;
    }

    public ReportBuilder Table<T>(IEnumerable<T> rows, Action<TableBuilder<T>>? configure = null)
    {
        FlushMetrics();
        _document.Table(rows, configure);
        return this;
    }

    public ReportBuilder Table(ScribeTable table)
    {
        FlushMetrics();
        _document.Table(table);
        return this;
    }

    /// <summary>Adds a table with local search, sorting, filtering and pagination in the HTML renderer.</summary>
    public ReportBuilder SearchableTable<T>(IEnumerable<T> rows, Action<TableBuilder<T>>? configure = null)
    {
        FlushMetrics();
        _document.Table(rows, table =>
        {
            table.Searchable().Sortable().Filterable().Paginate();
            configure?.Invoke(table);
        });
        return this;
    }

    public ReportBuilder Image(string path, Action<ImageOptionsBuilder>? configure = null)
    {
        FlushMetrics();
        _document.Image(path, configure);
        return this;
    }

    public ReportBuilder CodeBlock(string code, string? language = null)
    {
        FlushMetrics();
        _document.CodeBlock(code, language);
        return this;
    }

    /// <summary>Adds a narrative summary paragraph at the end of the report.</summary>
    public ReportBuilder Summary(string text) => Paragraph(text);

    public ReportBuilder Notes(string text) => Paragraph(text);

    public ReportBuilder Theme(ScribeTheme theme)
    {
        _document.Theme(theme);
        return this;
    }

    public ReportBuilder PageSize(PageSize size)
    {
        _document.PageSize(size);
        return this;
    }

    public ReportBuilder Landscape()
    {
        _document.Landscape();
        return this;
    }

    public ReportBuilder Margins(double points)
    {
        _document.Margins(points);
        return this;
    }

    public ReportBuilder PageNumbers()
    {
        _document.PageNumbers();
        return this;
    }

    public ReportBuilder Watermark(string text, double opacity = 0.15)
    {
        _document.Watermark(text, opacity);
        return this;
    }

    public ReportBuilder PageBreak()
    {
        FlushMetrics();
        _document.PageBreak();
        return this;
    }

    public ReportBuilder Metadata(Action<MetadataBuilder> configure)
    {
        _document.Metadata(configure);
        return this;
    }

    /// <summary>Sets the culture used for formatted metric values.</summary>
    public ReportBuilder Culture(string cultureName)
    {
        _culture = ScribeRenderOptions.ResolveCulture(cultureName);
        _document.Culture(_culture);
        return this;
    }

    /// <summary>Creates the immutable report document.</summary>
    public ScribeDocument Build()
    {
        FlushMetrics();
        return _document.Build();
    }

    public ScribeRenderResult Save(string path) => ScribeExporter.Save(Build(), path);

    public Task<ScribeRenderResult> SaveAsync(string path, CancellationToken cancellationToken = default)
        => ScribeExporter.SaveAsync(Build(), path, cancellationToken: cancellationToken);

    public byte[] ToPdf(ScribeRenderOptions? options = null) => ScribeExporter.ToBytes(Build(), ScribeFormat.Pdf, options);

    public string ToHtml(ScribeRenderOptions? options = null) => ScribeExporter.ToString(Build(), ScribeFormat.Html, options);

    public string ToMarkdown(ScribeRenderOptions? options = null) => ScribeExporter.ToString(Build(), ScribeFormat.Markdown, options);

    public byte[] ToBytes(ScribeFormat format, ScribeRenderOptions? options = null) => ScribeExporter.ToBytes(Build(), format, options);

    private void FlushMetrics()
    {
        if (_pendingMetrics.Count == 0)
        {
            return;
        }

        _document.SummaryCards(_pendingMetrics.ToArray());
        _pendingMetrics.Clear();
    }
}
