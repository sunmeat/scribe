# Reports

`ReportBuilder` (also `Scribe.Report()`) composes the universal document model for business, academic and operational reports.

```csharp
Scribe.Report()
    .Title("Sales Overview")
    .Subtitle("November 2026")
    .Metric("Revenue", revenue, format: "N2")
    .Metric("Orders", orderCount)
    .Metric("Customers", customerCount)
    .Chart(chart)
    .Table(orders)
    .Summary(summary)
    .Theme(ScribeTheme.Modern)
    .Metadata(m => m.Title("Sales Overview").Author("Example Company"))
    .Save("sales-report.pdf");
```

Consecutive `Metric` calls are grouped into one summary row; metrics accept labels, formatted values (`format` .NET string, culture from `ReportBuilder.Culture`) and optional hints. `SummaryCards(IEnumerable<ScribeMetric>)` adds cards directly. `Metric` never invents statistics; numbers are only what you pass.

Other methods: `Heading`, `Paragraph`, `Bullets`, `SearchableTable<T>` (adds Searchable+Sortable+Filterable+Paginate for HTML), `Table`, `Image`, `Chart`, `CodeBlock`, `Summary`, `Notes`, `Theme`, `PageSize`, `Landscape`, `Margins`, `PageNumbers`, `Watermark`, `PageBreak`, `Metadata`. `Build()` returns a `ScribeDocument`; the same report can be `.Save("report.pdf" | ".docx" | ".html" | ".md")` or converted with `.ToPdf()`, `.ToHtml()`, `.ToMarkdown()`, `.ToBytes(format)`.

Theming and layout are supplied by the target renderer; interactive HTML table features are not representable in PDF/DOCX/Markdown and are reported as warnings by those renderers where relevant. Column selection for tables uses `TableBuilder<T>` (`.Column(x => x.Name, "Name")`, `.AlternatingRows()`, `.ShowBorders()`, `.Caption(...)`, `.EmptyText(...)`, `.Interactive()`).

Invoices and certificates are specialized builders that produce the same document model and can be exported through all registered document renderers; see [invoices-certificates.md](invoices-certificates.md).
