# HTML reports

HTML output is included in the single `Sunmeat.Scribe` package (internal module assembly `Sunmeat.Scribe.Html`). It produces one autonomous HTML file: inline CSS, inline JavaScript, base64 images and inline SVG charts. No CDN, fonts, stylesheets, analytics or network calls are required.

```csharp
Scribe.Report()
    .Title("Application Statistics")
    .Metric("Revenue", revenue)
    .SummaryCards(metrics)
    .Chart(chart)
    .SearchableTable(records)
    .Theme(ScribeTheme.Modern)
    .Save("report.html");
```

## Document elements

Headings map to `<h1>`–`<h6>` with deterministic anchors; paragraphs use `<p>` with `<strong>`, `<em>`, `<u>`, `<s>`, `<code>`, `<a>`; lists are `<ul>`/`<ol>` with nested level classes; checklists show accessible checkbox glyphs and text; quotes use `<blockquote>`; code blocks are `<pre><code>` with a local tokenizer for C#, C++, Java, Kotlin, Python, JavaScript, TypeScript, SQL, JSON, YAML, TOML, Bash and PowerShell (an approximate lexical highlighter, not a compiler-grade parser); HTML/XML/CSS are escaped verbatim. Images are `<figure><img src="data:...">` with `alt` and optional caption/alignment/dimensions. Tables have `<caption>`, header cells with `scope="col"`, per-cell inline styles for text/background/bold/italic/alignment; totals and empty state text.

## Interactive tables

`ScribeTable.Searchable/Sortable/Filterable/Paginate` (set by `TableBuilder.Searchable()`, `.Interactive()`, `ReportBuilder.SearchableTable()`) emits a wrapper with a search input, filter selectors, export button, row info status, previous/next buttons where enabled. Embedded vanilla JS implements:

- case-insensitive full-row search;
- per-column filters when a column has at most 40 distinct values;
- sorting (numeric-aware when both cells parse as numbers, otherwise locale-aware text; ascending/descending toggle; `aria-sort`);
- optional pagination and row count;
- CSV export of currently filtered rows with RFC quoting and formula-risk prefixing;
- light/dark theme switch persisted in `localStorage` when available.

When JavaScript is disabled, all rows remain visible in the table; controls are simple HTML inputs/buttons. No remote request is made by these features.

## Escaping and security

- All user text and attributes go through HTML encoding; values are never inserted as raw HTML.
- Raw HTML in Markdown is stripped; no raw HTML injection API exists in the HTML renderer in 1.0.0.
- Link targets are emitted as anchors only for `http`, `https`, `mailto`, `tel` or `#anchor`; other schemes are rendered as plain text. External links use `rel="noopener noreferrer"`.
- Chart SVG labels are escaped inside `<title>` tooltips.
- Page headers/footers are not representable in flowed HTML: BestEffort skips them with warnings; Fallback renders header/footer blocks once at the top/bottom. Page number fields inside such fallback blocks render without page numbers.
- Image watermarks only (no text) are not drawn. Text watermark is a fixed, non-interactive repeated overlay.

## Styling

Theme colors are compiled into CSS custom properties for light and dark modes. Typography uses CSS font stacks from theme heading/body fonts; monospace stack is Consolas/Cascadia Mono/Courier New/monospace. Print CSS hides controls and uses a white background with black text, repeating table headers and `break-inside: avoid` for rows/figures/blocks. Page-break blocks become CSS page breaks when printing.

Limitations: HTML is not a fixed page layout; no absolute pagination/footer; no tab or collapsible section blocks in 1.0.0; no external local resource directory (resources are embedded); the script was not exercised in an automated browser in this machine's validation.
