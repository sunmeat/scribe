![Sunmeat.Scribe logo](https://raw.githubusercontent.com/sunmeat/scribe/main/docs/scribe.png)

# Sunmeat.Scribe

**Your data. Beautiful documents.**

Scribe is a modern, intuitive, and extensible
document generation and processing library for .NET.

Create beautiful PDF documents, Word files,
Excel spreadsheets, PowerPoint presentations,
HTML reports, certificates, invoices, and other
supported documents through a convenient API.

Write once. Publish anywhere.

No required attributes. No unnecessary complexity.
No mandatory Microsoft Office installation.

[![NuGet](https://img.shields.io/nuget/v/Sunmeat.Scribe?label=NuGet)](https://www.nuget.org/packages/Sunmeat.Scribe)
[![CI](https://github.com/sunmeat/scribe/actions/workflows/ci.yml/badge.svg)](https://github.com/sunmeat/scribe/actions/workflows/ci.yml)
[![MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/sunmeat/scribe/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010%20%7C%2011-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Support development](https://img.shields.io/badge/Support_development-EA4AAA?logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)

[Українська](https://github.com/sunmeat/scribe/blob/main/README.uk.md)

> Release status: **1.0.0 is prepared in source and as local NuGet artifacts**. No package has been published to NuGet yet. The badges above become meaningful after publication. The project uses MIT licensing and has no paid feature gates.

## Install

Current release: **1.0.0**, prepared for release.

Install Sunmeat.Scribe from NuGet after publication:

```shell
dotnet add package Sunmeat.Scribe --version 1.0.0
```

Or install the latest available version:

```shell
dotnet add package Sunmeat.Scribe
```

Scribe targets .NET **8, 9, 10, and 11**.

There is exactly one package to install, **Sunmeat.Scribe 1.0.0**. It includes PDF, Word, Excel, PowerPoint, HTML, Markdown, CSV/TSV, charts, barcodes, templates, certificates, invoices and reports. No optional add-on packages or extra references are required.

[Compatibility](https://github.com/sunmeat/scribe/blob/main/docs/compatibility.md) · [Getting started](https://github.com/sunmeat/scribe/blob/main/docs/getting-started.md) · [Building, installing and publishing](https://github.com/sunmeat/scribe/blob/main/docs/publishing.md) · [Release readiness](https://github.com/sunmeat/scribe/blob/main/RELEASE_READINESS.md)

## Quick start

```csharp
using Sunmeat.Scribe;

Scribe.Document()
    .Title("Hello, world!")
    .Paragraph("My first document.")
    .Save("hello.pdf");
```

## Export objects

```csharp
Scribe.Export(students, "students.xlsx");
Scribe.Export(students, "students.csv");
Scribe.Export(students, "students.html");
```

`Scribe.Export` also supports `.tsv`, `.md`, `.json`, `.pdf` and `.docx` for flat collections. Columns are discovered from readable scalar public properties; `[ScribeIgnore]` excludes a property and no attributes are required.

## Create beautiful reports

```csharp
Scribe.Report()
    .Title("Monthly Report")
    .Table(statistics)
    .Save("report.pdf");
```

## Generate a presentation

```csharp
Scribe.Presentation()
    .Slide(slide => slide
        .Title("Introduction")
        .Paragraph("Welcome to the presentation."))
    .Save("presentation.pptx");
```

## Supported formats

Only capabilities that are implemented and exercised by tests in this repository are listed as available.

| Format | Generate | Read | Edit | Status and notes |
| --- | --- | --- | --- | --- |
| PDF | Yes | No in 1.0.0 | No | Native PDFsharp engine, embedded DejaVu fonts, searchable text, pagination, tables, charts, QR/barcodes, bookmarks, links, headers/footers, explicit watermarks. No tagged PDF/UA or PDF/A claim. |
| DOCX | Yes | Yes, structural | Yes | Styles, runs, tables, images, headers/footers, TOC field, bookmarks. TOC requires updating fields. |
| XLSX | Yes | Yes | Yes, through model | Typed cells, styles, formulas, merged cells, freeze panes, AutoFilter, AutoFit estimates, typed import. No XLS or native charts. |
| PPTX | Yes | No | No | Editable titles, text, bullets, tables, images, shapes, QR/barcodes and metrics. No animations, transitions, audio/video, speaker notes or native charts. |
| HTML | Yes | No | Through model | Semantic, responsive, self-contained CSS/JS and SVG charts; interactive tables; dark/light theme switch. |
| Markdown | Yes | Yes | Through model | CommonMark/GFM export and Markdig import. Raw HTML is not passed through on import. |
| CSV / TSV | Yes | Yes | Through model | Streaming export/parser, RFC 4180 quoting, culture formatting, optional formula-injection protection. |
| JSON | Yes, flat collections and invoice data | No | No | `Scribe.Export(objects, path)` writes flat tabular collections as JSON; `InvoiceBuilder.ToJson()` writes invoice data. A general `ScribeDocument` JSON renderer is not registered (`document.ToString(ScribeFormat.Json)` throws `ScribeUnsupportedException`). |

OpenDocument (ODT/ODS/ODP), EPUB, RTF, OCR, PDF merge/split, preview rendering and external LibreOffice/Chromium engines are **not implemented in 1.0.0** and are not available as packages. See [the roadmap](https://github.com/sunmeat/scribe/blob/main/docs/architecture.md#roadmap).

## Document generation

Scribe composes an immutable, format-neutral `ScribeDocument` from sections and typed blocks: headings, paragraphs with styled runs, lists, checklists, quotes, code blocks, tables, images, charts, QR codes, barcodes, metrics, TOC and page breaks.

```csharp
var document = Scribe.Document()
    .Theme(ScribeTheme.Academic)
    .Title("Monthly Report")
    .Heading("November")
    .Paragraph("Summary")
    .Table(statistics)
    .Build();

document.Save("report.pdf");
document.Save("report.docx");
document.Save("report.html");
document.Save("report.md");

byte[] pdf = document.ToPdf();
string html = document.ToHtml();
string markdown = document.ToMarkdown();
```

```csharp
await using var stream = File.Create("report.pdf");
var result = await document.ExportAsync(ScribeFormat.Pdf, stream, cancellationToken);
foreach (var warning in result.Warnings)
{
    Console.WriteLine($"{warning.Code}: {warning.Message}");
}
```

Every export returns or exposes structured `ScribeWarning` diagnostics. `ScribeRenderOptions.Unsupported` selects `Strict` (fail on unsupported content), `BestEffort` (default, keep what is representable and warn), or `Fallback` (use a documented substitute such as a horizontal rule or raster chart). PDF, Word and Markdown report unsupported constructs; HTML reports skipped page headers/footers and custom blocks. File writers use a temporary sibling file and replace the destination only after success.

[Document model and builders](https://github.com/sunmeat/scribe/blob/main/docs/document-model.md) · [Custom renderers](https://github.com/sunmeat/scribe/blob/main/docs/custom-renderers.md)

## PDF

```csharp
Scribe.Pdf()
    .PageSize(PageSize.A4)
    .Margins(24)
    .Title("Annual Report")
    .Heading("Overview")
    .Paragraph("The reporting period has ended.")
    .PageNumbers()
    .Save("report.pdf");
```

PDF support includes A4, A3, A5, Letter, Legal and custom page sizes, portrait/landscape, headers, footers, page numbers, TOC with links, nested bookmarks, hyperlinks, images, proportional tables with repeated headers and row splitting across pages, code blocks, charts, QR codes, barcodes, metric cards and explicitly requested text watermarks. Text is real text and can be extracted; tests read generated PDFs with PdfPig.

The PDF renderer embeds the bundled DejaVu Sans/Serif/Mono fonts and falls back to them for unknown theme families. It does not perform complex-script shaping or bidi reordering and does not ship CJK glyphs, encryption, digital signatures or tagged PDF/PDF/UA. Syntax highlighting is visual in HTML only; PDF code is syntax-neutral monospace. Charts in PDF are rasterized at high resolution, not converted to text.

[PDF guide](https://github.com/sunmeat/scribe/blob/main/docs/pdf.md)

## Word

```csharp
Scribe.Word()
    .Title("Employment Agreement")
    .Heading("General Information")
    .Paragraph("Agreement content.")
    .Heading("Responsibilities")
    .Bullets("Responsibility A", "Responsibility B")
    .Save("agreement.docx");
```

DOCX generation uses the Open XML SDK and requires no Office installation. It produces real paragraphs, styles, numbered/bullet lists, hyperlinks, tables with repeating header rows, images, charts as images, QR/barcode images, headers and footers with `PAGE`/`NUMPAGES` fields, bookmarks, a Word TOC field and core metadata. Table of contents fields and computed fields are updated by Word or LibreOffice; Scribe writes the TOC instruction and a placeholder text.

```csharp
using var document = Scribe.Word().Open("template.docx");

document.Replace("{{Name}}", studentName);
document.Replace("{{Course}}", courseName);
document.PopulateContentControl("student", "CT-2026-001");
document.SaveAs("certificate.docx");
```

`WordDocumentEditor` replaces placeholders split across arbitrary XML runs while keeping surrounding run formatting, edits headers/footers/body, populates content controls, appends paragraphs and tables, edits core metadata and writes atomically. Macro-enabled packages are rejected for editing. `WordDocumentReader.Import` and `WordTextExtractor.ExtractText` provide passive structural reading and text extraction. Unsupported content such as embedded images during import is reported as warnings.

[Word guide](https://github.com/sunmeat/scribe/blob/main/docs/word.md)

## Excel

```csharp
Scribe.Excel()
    .Sheet("Students")
    .Table(students)
    .FreezeHeader()
    .AutoFit()
    .ApplyTheme(ScribeTheme.Modern)
    .Save("students.xlsx");
```

```csharp
var workbook = Scribe.Excel();
var sheet = workbook.Sheet("Sales");

sheet.Cell("A1").SetValue("Product");
sheet.Cell("B1").SetValue("Price");
sheet.Cell("C1").SetValue("Quantity");
sheet.Cell("D2").SetFormula("B2*C2");

sheet.Range("A1:D1")
    .Bold()
    .Background("#4338CA")
    .TextColor("#FFFFFF");

sheet.FreezeHeader().AutoFit();
workbook.Save("sales.xlsx");
```

The XLSX renderer and reader cover multiple sheets, typed values, range formatting, number/currency/date formats, borders, fills, merged cells, widths/heights, estimated AutoFit, frozen panes, AutoFilter, hyperlinks and metadata. Sheet names and cell limits are validated. Strings starting with `=`, `+`, `-` or `@` stay inline strings; only `SetFormula` stores a formula. Formulas are stored for Excel/LibreOffice recalculation; Scribe does not implement an Excel formula engine and deliberately writes no cached result. Formula guard rejects external workbook references, WEBSERVICE, RTD and DDE-like constructs.

```csharp
var students = Scribe.Excel()
    .Open("students.xlsx")
    .Sheet("Students")
    .Read<Student>();

foreach (var error in students.Errors)
{
    Console.WriteLine($"{error.Row}:{error.Column} {error.Message}");
}
```

Typed import matches headers to property names (or `[ScribeColumn]`), supports nullable values, enums, dates and custom converters, and reports missing columns, invalid values and formula cells without cached values as structured `ImportError` records instead of zero values. Missing columns can be ignored explicitly with `ExcelImportOptions.IgnoreMissingColumns`.

[Excel guide](https://github.com/sunmeat/scribe/blob/main/docs/excel.md)

## PowerPoint

```csharp
Scribe.Presentation()
    .Theme(ScribeTheme.Modern)
    .Slide(slide => slide
        .Title("AI & Digital Skills")
        .Subtitle("Introduction"))
    .Slide(slide => slide
        .Title("What is Artificial Intelligence?")
        .Bullets(
            "Machine learning",
            "Natural language processing",
            "Computer vision"))
    .Save("lesson.pptx");
```

Slides contain editable PowerPoint shapes, text boxes and native tables, not full-slide images. Built-in layout kinds include title, title and content, two columns, three columns, image with text, full-screen image, section divider, quote, timeline, comparison, statistics, chart, table, code example and conclusion; the implemented canvas gives dedicated positioning for columns and full-screen images, while other kinds flow their content with overflow warnings. Title/colored accent bars, slide numbers, tables, pictures, QR codes, metrics, code blocks and explicit watermarks-free content are supported. Speaker notes, native charts, animations, transitions and audio/video are not implemented and produce warnings (charts can be embedded as raster PNG in Fallback mode).

[PowerPoint guide](https://github.com/sunmeat/scribe/blob/main/docs/powerpoint.md)

## HTML

```csharp
Scribe.Html()
    .Title("Application Report")
    .Heading("Statistics")
    .Table(data)
    .Chart(chartData)
    .Save("report.html");
```

The HTML renderer emits semantic markup, responsive CSS, embedded base64 images, inline SVG charts, code blocks with a local tokenizer, TOC navigation, print styles and a theme-aware color scheme. No CDN, analytics or network request is emitted. All user text and attributes are HTML-encoded; raw HTML is never accepted from untrusted content.

```csharp
Scribe.Report()
    .Title("Application Statistics")
    .SummaryCards(metrics)
    .Chart(chartData)
    .SearchableTable(records)
    .Theme(ScribeTheme.Modern)
    .Save("report.html");
```

Interactive report tables provide local search, column sorting, value filters (for columns with up to 40 distinct values), pagination, a row counter, accessible sort states and CSV export of the currently filtered rows. Theme switching is local to the browser; the page works from a local file without a server. Page headers and footers are page-layout features that HTML reflows and therefore reports as warnings (or renders once at the top/bottom in Fallback mode).

[HTML guide](https://github.com/sunmeat/scribe/blob/main/docs/html.md)

## Markdown

```csharp
Scribe.Markdown()
    .Title("Project Documentation")
    .Heading("Installation")
    .Code("dotnet add package Example", "shell")
    .Table(data)
    .Save("README.md");
```

Markdown export supports headings, paragraphs, bold, italic, strikethrough, links, bullets, numbered lists, checklists, block quotes, fenced code blocks with language info, tables, horizontal rules, images (data URI) and TOC links. `new ScribeRenderOptions { NuGetCompatibleMarkdown = true }` avoids raw `<u>` HTML by dropping underline with a warning. Markdown import uses Markdig (CommonMark + pipe tables + task lists + emphasis extras), strips raw HTML with warnings, rejects unsafe link schemes and converts the result to a `ScribeDocument` for any renderer.

[Markdown guide](https://github.com/sunmeat/scribe/blob/main/docs/markdown.md)

## CSV and TSV

```csharp
Scribe.Export(users, "users.csv");
Scribe.Export(users, "users.tsv");

Scribe.Csv()
    .Delimiter(';')
    .IncludeHeader()
    .Encoding(Encoding.UTF8)
    .Write(users, "users.csv");
```

Typed CSV/TSV export streams rows one at a time, including from `IAsyncEnumerable<T>`, and uses RFC 4180 quoting for delimiters, quotes, leading/trailing whitespace and multiline fields. Configure delimiter, header, encoding/BOM, culture, header names via `[ScribeColumn]` and ignored properties via `[ScribeIgnore]`. `ProtectFormulas()` / `SafeSpreadsheetMode()` prefixes risky text fields (`=`, `+`, `-`, `@`, tab, CR) with an apostrophe; original objects are unchanged and this text mutation is opt-in and documented. `CsvReader.ReadRows` is a streaming parser; typed `Read<T>` reports structured import errors.

[CSV guide](https://github.com/sunmeat/scribe/blob/main/docs/csv.md)

## Templates

```csharp
Scribe.Template("invoice.docx")
    .Set("CustomerName", customer.Name)
    .Set("InvoiceNumber", invoice.Number)
    .Set("Total", invoice.Total, "N2")
    .Save("invoice-generated.docx");

Scribe.Template("invoice.docx")
    .WithModel(invoice)
    .Save("invoice-generated.docx");
```

Placeholder syntax: `{{Path}}`, `{{Path:format}}` (.NET format string), `{{Path ?? default text}}`, nested paths such as `{{Customer.Name}}`, case-insensitive keys. Only property paths are resolved; no C#, JavaScript, reflection invocation or shell command is evaluated. Values are staged behind unique sentinels, so user data containing `{{Other}}` is never re-expanded. Missing values default to a clear `ScribeTemplateException`; configure `OnMissingValue(MissingValueBehavior.Empty | KeepPlaceholder)`. `Format(key, formatter)` adds a custom formatter. Templates are DOCX files; output extension `.docx`, `.pdf`, `.html` or `.md` selects direct saving or structural conversion through `WordDocumentReader`.

```csharp
await Scribe.Template("certificate.docx")
    .GenerateManyAsync(students, outputDirectory: "./certificates");

await Scribe.Template("certificate.docx")
    .GenerateManyAsync(students, options =>
    {
        options.OutputDirectory = "./certificates";
        options.FileName = student => $"certificate-{student.Id}.pdf";
        options.MaxConcurrency = 4;
    });
```

Batch generation isolates each document in a fresh editor, bounds concurrency (1–32), supports progress and cancellation, collects partial results/failures per item and rejects file names containing directories, `..`, drive or invalid separators. Path traversal via recipient names is not possible; the default file name is `document-0001.docx`.

[Template guide](https://github.com/sunmeat/scribe/blob/main/docs/templates.md)

## Certificates

```csharp
Scribe.Certificate()
    .Recipient("Олена Коваленко")
    .Title("Certificate of Completion")
    .Course("AI & Digital Skills")
    .Issuer("Example Academy")
    .Instructor("Oleksandr Zahoruiko")
    .IssuedOn(DateTime.Today)
    .CertificateId(certificateId)
    .QrCode(verificationUrl)
    .Logo("logo.png")
    .Theme(CertificateTheme.Elegant)
    .Save("certificate.pdf");
```

Themes: `Academic`, `Classic`, `Modern`, `Elegant`, `Minimal`, `Gold`, `Botanical`, `Technology`, `DarkLuxury`. Portrait/landscape layouts, recipient/title/course/issuer/instructor/date/id, optional description, logo, user-supplied signature image (a visual signature, **not** a cryptographic digital signature) and QR code are supported. The QR code embeds exactly the URL or identifier you supply; Scribe does not host a verification service and makes no authenticity claim. Built-in wording is English or Ukrainian via `.Language("en" | "uk")` or `Scribe.Templates.Certificate(language)`.

[Certificate and invoice guide](https://github.com/sunmeat/scribe/blob/main/docs/invoices-certificates.md)

## Invoices

```csharp
Scribe.Invoice()
    .Number("INV-2026-001")
    .Seller(seller)
    .Customer(customer)
    .Currency("EUR")
    .Items(items)
    .DueDate(dueDate)
    .Save("invoice.pdf");
```

Items are `ScribeInvoiceItem` records (description, quantity, unit price, explicit discount percent, explicit tax percent). All monetary arithmetic uses `decimal`; `Calculate()` returns line net, discount, taxable amount, tax, line total, subtotal, tax total and grand total. Rounding mode defaults to `MidpointRounding.AwayFromZero` and is configurable through `.Rounding(...)` and `.DecimalPlaces(0..4)`. Scribe never invents tax rates or company details. `Save("invoice.xlsx" | "invoice.csv" | "invoice.json" | ...)` exports a formatted invoice workbook, flat line CSV, structured JSON or any document renderer format. Seller/Customer accept `ScribeParty` with address/email/phone/tax ID or a plain string name.

[Certificate and invoice guide](https://github.com/sunmeat/scribe/blob/main/docs/invoices-certificates.md)

## Reports

```csharp
Scribe.Report()
    .Title("Sales Overview")
    .Subtitle("November 2026")
    .Metric("Revenue", revenue)
    .Metric("Orders", orderCount)
    .Metric("Customers", customerCount)
    .Chart(chart)
    .Table(orders)
    .Summary(summary)
    .Save("sales-report.pdf");
```

`ReportBuilder` wraps the universal document model: grouped KPI metrics, charts, typed tables, searchable HTML tables, paragraphs, bullets, images, themes, watermarks and page numbers. The same report can be exported to PDF, DOCX, HTML or Markdown. Tables can carry per-column formats and alignments, alternating rows, borders, captions and empty text. The renderer reports unsupported interactive-only features when exporting to static formats.

[Reports guide](https://github.com/sunmeat/scribe/blob/main/docs/reports.md) · [Themes](https://github.com/sunmeat/scribe/blob/main/docs/themes.md)

## Charts

```csharp
var chart = Scribe.Chart()
    .Title("Monthly Revenue")
    .Bar(months, revenue)
    .ShowLegend()
    .ShowValues()
    .Theme(ChartTheme.Modern);

document.Chart(chart);
presentation.Chart(chart);
```

Chart kinds implemented: vertical bars/columns, horizontal bars, grouped and stacked bars, line, area (stacked areas are drawn as segments), pie, doughnut and scatter. SVG is vector; PNG is rasterized with SkiaSharp at selectable scale. Missing values (`null`) create gaps and are never invented; NaN/Infinity are rejected; pie/doughnut reject negative values. HTML embeds the SVG directly with `<title>` tooltips. PDF/Word/PPTX use raster PNG snapshots in this release; native editable Excel/PowerPoint charts and native Excel/PowerPoint chart XML are **not implemented** (PPTX reports a warning or uses PNG in Fallback mode; XLSX reports chart blocks as unsupported). PDF chart rendering is also raster. Charts do not claim vector PDF output.

[Charts, barcodes and images guide](https://github.com/sunmeat/scribe/blob/main/docs/charts.md)

## Themes

Built-in themes: `Default`, `Modern`, `Minimal`, `Corporate`, `Academic`, `Elegant`, `Classic`, `Nord`, `Dracula`, `Dark`, `Monochrome`, `Pastel`, `Newspaper`, `Botanical`, `Luxury`, `Technology`, `Colorful` and `Custom`. You can also use `ScribeFormats` capability records to choose formats.

```csharp
var theme = ScribeTheme.Create()
    .PrimaryColor("#6366F1")
    .AccentColor("#EC4899")
    .TextColor("#1F2937")
    .BackgroundColor("#FFFFFF")
    .HeadingFont("Noto Sans")
    .BodyFont("Noto Sans")
    .Build();

Scribe.Document()
    .Theme(theme)
    .Title("Research Report")
    .Save("research.pdf");
```

Themes define colors, heading/body font families, base font size, line height, paragraph/section spacing, table header/alternating colors, code surface colors and chart palettes. Colors are never the sole carrier of meaning: tables have headers, charts have labels/legend and warnings carry codes. Theme objects are immutable records expanded with `with` expressions; theme presets are available as static properties.

[Themes and styles](https://github.com/sunmeat/scribe/blob/main/docs/themes.md)

## Unicode and fonts

The model stores all text as UTF-16 .NET strings and export uses UTF-8 for HTML, Markdown, CSV and JSON. Tests verify Ukrainian `І і Ї ї Є є Ґ ґ`, French `Élodie façade`, `Олена`, other Cyrillic text and HTML escaping.

- **PDF:** bundled DejaVu Sans family is embedded and subset by PDFsharp; Latin, Greek, Cyrillic, Hebrew and Arabic glyph coverage is font-dependent. No complex-script shaping or bidi. Fonts can be registered with `ScribePdfFonts.Register(family, regular, bold, italic, boldItalic)`. Missing glyphs for scripts outside the bundled fonts (for example most CJK) must be expected unless you supply a custom TTF.
- **DOCX/XLSX/PPTX:** specify font family names; the viewer supplies fonts. Custom embedded fonts in Office output are not implemented. Headless Linux and Docker do not need Office for generation.
- **HTML:** uses CSS font stacks; self-contained text rendering is viewer-dependent.
- **Images:** PNG and JPEG embed directly for Office; PNG additionally for PDF; other raster formats are converted to PNG through SkiaSharp. GIF uses the first frame. SVG images are rejected as unsafe for embedded image blocks; no remote image fetching exists.
- PDF font license notice is bundled; DejaVu is permissive (Bitstream Vera + Arev).

[Unicode and fonts guide](https://github.com/sunmeat/scribe/blob/main/docs/unicode.md)

## Document conversion

```csharp
var result = await Scribe.ConvertAsync("document.md", "document.pdf");
if (!result.Success)
{
    Console.WriteLine(result.Error);
}
Console.WriteLine($"{result.SourceFormat} -> {result.DestinationFormat}: {result.Duration}");
bool supported = Scribe.CanConvert(ScribeFormat.Docx, ScribeFormat.Pdf);
```

Implemented structural conversion pairs:

- Markdown → PDF, DOCX, HTML, Markdown.
- CSV/TSV → XLSX, PDF, DOCX, HTML, Markdown, CSV, TSV.
- XLSX → CSV, TSV, HTML, Markdown, PDF, DOCX, XLSX (multi-sheet exports become headings + tables; CSV uses first sheet with a warning for others).
- DOCX → PDF, HTML, Markdown, DOCX (text/heading/table structure only; images and advanced constructs are skipped with warnings).

There is no PDF→DOCX/XLSX, DOCX→XLSX, image-only conversion, OCR or external conversion engine in 1.0.0. ConversionResult reports source/destination format, success, warnings, unsupported elements, formatting losses, external engine (null), duration, output path and error. Conversion never overwrites the source file when source and destination paths are equal.

[Conversion guide](https://github.com/sunmeat/scribe/blob/main/docs/conversion.md)

## Document processing

Implemented reading/processing: Excel XLSX → `ScribeWorkbook` and typed rows; Word DOCX → rich text/table document model and passive text extraction; Markdown → Scribe document; CSV/TSV streaming parser and typed import; flat tabular collections and invoice data exported as JSON, XLSX or CSV; ZIP package pre-validation and macro detection. Not implemented: general document inspection API, PDF text extraction API (PdfPig is currently a test dependency; PDF extraction is not exposed as a Scribe API), image extraction, PDF manipulation, document preview rendering = `Scribe.RenderAsync` is not in 1.0.0.

[Architecture and roadmap](https://github.com/sunmeat/scribe/blob/main/docs/architecture.md)

## Available packages

**One package contains all 1.0.0 functionality:** `Sunmeat.Scribe.1.0.0.nupkg` (plus `Sunmeat.Scribe.1.0.0.snupkg` for SourceLink symbols). No other Scribe package exists or is required.

The modular source projects remain separate for maintainability, but their assemblies ship inside that one package under `lib/net8.0`, `lib/net9.0`, `lib/net10.0` and `lib/net11.0`. Each TFM folder contains the module assemblies, their XML documentation, and the main `Sunmeat.Scribe.dll`; the package also contains README files, LICENSE, THIRD-PARTY-NOTICES, the logo and the DejaVu license notice. Internal module assemblies are **not** separate NuGet packages and do not appear as package dependencies.

| Module assembly (inside the single package) | Purpose |
| --- | --- |
| `Sunmeat.Scribe` | Fluent facade, `Scribe.*` entry points, conversion helpers. |
| `Sunmeat.Scribe.Core` | Models, builders, themes, diagnostics, exporter registry and guards. |
| `Sunmeat.Scribe.Pdf` | PDF renderer with embedded DejaVu fonts. |
| `Sunmeat.Scribe.Word` | DOCX renderer, editor, reader and text extractor. |
| `Sunmeat.Scribe.Excel` | XLSX renderer and reader/importer. |
| `Sunmeat.Scribe.PowerPoint` | PPTX renderer. |
| `Sunmeat.Scribe.Html` | Self-contained HTML reports. |
| `Sunmeat.Scribe.Markdown` | Markdown export and import. |
| `Sunmeat.Scribe.Csv` | CSV/TSV export, import and streaming. |
| `Sunmeat.Scribe.Charts` | SVG/PNG chart engine. |
| `Sunmeat.Scribe.Barcodes` | QR and linear barcodes. |
| `Sunmeat.Scribe.Templates` | Safe DOCX templates and batch generation. |

No other Scribe NuGet packages (format add-ons, an "All" metapackage, CLI, DI or ASP.NET Core helpers, OCR, or external-engine adapters) are part of 1.0.0.

## ASP.NET Core integration

No dedicated ASP.NET Core adapter package is shipped; use the single `Sunmeat.Scribe` package and return a generated document from an endpoint using the standard `Results.File`:

```csharp
app.MapGet("/reports/students", (IStudentReportService reports) =>
{
    byte[] pdf = reports.CreatePdf();
    return Results.File(pdf, "application/pdf", "students.pdf");
})
.RequireAuthorization();
```

For large files, write to a temporary stream or `FileStreamResult` after authenticating the user; never pass arbitrary request paths into template or document APIs. Scribe builders are lightweight and not registered in DI by default; no DI container is required. A custom `IScribeRenderer` can be registered process-wide via `Scribe.Create(options => options.AddRenderer(new MyRenderer()))`.

## Security

- XML external entities/entity expansion: Open XML SDK and Markdig parse without DTD execution; Markdown raw HTML is removed.
- ZIP packages: `ScribePackageGuard` checks entry count, per-entry and total declared uncompressed sizes, compression ratio and traversal paths before parsing.
- No macros, OLE objects, embedded executable content, Javascript or shell commands are executed. Macro-enabled Word packages are rejected for editing; macros are reported in inspection/import warnings.
- CSV formula protection is opt-in (`ProtectFormulas()`), documented as a text change. XLSX strings that start with formula characters remain inline strings; `SetFormula` is required to store a formula and its guard rejects external workbook links, DDE-like calls and WEBSERVICE/RTD constructs.
- HTML escaping and attribute escaping are applied to all user text; links with schemes other than http/https/mailto/tel/#anchor are rendered as plain text; raw HTML is not accepted from untrusted data.
- Path traversal in batch filenames is rejected; image loading is local-only with byte/dimension/pixel limits; SVG is rejected; no network fetch, analytics, telemetry or hidden metadata is added. Document metadata is written only from values you set (PDFsharp writes its own Producer/Creator strings as PDF tool metadata; no author name or local path is added by Scribe).
- Template expressions are limited to property paths, format strings and defaults; recursion/injection through data is prevented by staged sentinels.
- Atomic writes mean a failed render does not damage an existing target file.

This is not a guarantee against every malicious document. See [SECURITY.md](https://github.com/sunmeat/scribe/blob/main/SECURITY.md) and [the security guide](https://github.com/sunmeat/scribe/blob/main/docs/security.md).

## Licensing

Sunmeat.Scribe is MIT-licensed. Dependencies were selected for permissive, commercially usable terms: PDFsharp **6.2.4** (MIT; 6.5.x uses AGPL-3.0-only and is deliberately avoided), Open XML SDK (MIT), Markdig (BSD-2-Clause), SkiaSharp (MIT), ZXing.Net (Apache-2.0), DejaVu fonts (Bitstream Vera/Arev permissive). Test-only packages are PdfPig (Apache-2.0), xUnit (Apache-2.0), Microsoft.NET.Test.Sdk/coverlet (MIT). No QuestPDF, iText, ClosedXML, EPPlus, NPOI, Syncfusion or Aspose dependency is used. See [THIRD-PARTY-NOTICES.md](https://github.com/sunmeat/scribe/blob/main/THIRD-PARTY-NOTICES.md) and [docs/licensing.md](https://github.com/sunmeat/scribe/blob/main/docs/licensing.md).

## Performance and limitations

Scribe is designed for deterministic builds, cached rendering objects within a render pass, streaming CSV/TSV, bounded batch concurrency and low-overhead text layout. PDF/Word/PowerPoint documents are fully composed or rasterized for charts; only CSV/TSV and `IAsyncEnumerable` CSV export are truly streaming to bounded memory. Benchmarks require a separate `Sunmeat.Scribe.Benchmarks` project and are not reported unless actually executed; see [docs/benchmarks.md](https://github.com/sunmeat/scribe/blob/main/docs/benchmarks.md). No performance comparisons are invented in this README.

Other limitations: no PDF encryption/signatures; no native Office chart XML; no advanced bidi/shaping; DOCX TOC needs field update; Office screenshots not verified in Microsoft Office; fonts may need registration in PDF; maximum limits are documented in the source (`ScribeLimits`, ZIP limits, Excel limits). Microsoft Office and LibreOffice compatibility was not assumed: only results recorded in [docs/compatibility.md](https://github.com/sunmeat/scribe/blob/main/docs/compatibility.md) are verified.

## Document gallery

The gallery generator uses Scribe itself on synthetic data. It writes real PDF, DOCX, XLSX, PPTX, HTML and Markdown outputs.

```shell
dotnet run --project examples/GalleryGenerator -c Release -- ./examples/gallery/out
```

See [the gallery](https://github.com/sunmeat/scribe/blob/main/docs/gallery.md) and [screenshots](https://github.com/sunmeat/scribe/blob/main/docs/screenshots/) for actual generated examples.

## Architecture and contributions

The solution separates an immutable format-neutral model, fluent composition, renderer contracts/capabilities, format-specific engines and processing modules. See [docs/architecture.md](https://github.com/sunmeat/scribe/blob/main/docs/architecture.md), [CONTRIBUTING.md](https://github.com/sunmeat/scribe/blob/main/CONTRIBUTING.md) and [docs/custom-renderers.md](https://github.com/sunmeat/scribe/blob/main/docs/custom-renderers.md). Runnable end-to-end examples live in `examples/GalleryGenerator` and are built by the solution; concise README snippets use illustrative variables such as `students`, `statistics`, `data` and `chartData` that represent your own data. Please keep README and code in sync.

## Sunmeat ecosystem

Scribe is part of the Sunmeat open-source .NET ecosystem.

| Library | Purpose | NuGet / Status |
| --- | --- | --- |
| [Sunmeat.Prism](https://github.com/sunmeat/prism) | Serialization and format conversion | [NuGet](https://www.nuget.org/packages/Sunmeat.Prism) |
| [Sunmeat.Pulse](https://github.com/sunmeat/pulse) | Structured logging | [NuGet](https://www.nuget.org/packages/Sunmeat.Pulse) |
| [Sunmeat.Nexus](https://github.com/sunmeat/nexus) | HTTP requests and API communication | [NuGet](https://www.nuget.org/packages/Sunmeat.Nexus) |
| [Sunmeat.Lens](https://github.com/sunmeat/lens) | Code analysis and architecture visualization | [NuGet](https://www.nuget.org/packages/Sunmeat.Lens) · [Roslyn](https://www.nuget.org/packages/Sunmeat.Lens.Roslyn) · [Raster](https://www.nuget.org/packages/Sunmeat.Lens.Raster) |
| [Sunmeat.Guard](https://github.com/sunmeat/guard) | Validation and argument checks | [NuGet](https://www.nuget.org/packages/Sunmeat.Guard) |
| [Sunmeat.Diff](https://github.com/sunmeat/diff) | Data comparison and patches | [NuGet](https://www.nuget.org/packages/Sunmeat.Diff) |
| [Sunmeat.Morph](https://github.com/sunmeat/morph) | Object mapping and transformation | [NuGet](https://www.nuget.org/packages/Sunmeat.Morph) |
| [Sunmeat.Forge](https://github.com/sunmeat/forge) | Synthetic data and test fixtures | [NuGet](https://www.nuget.org/packages/Sunmeat.Forge) |
| [Sunmeat.Signal](https://github.com/sunmeat/signal) | Multichannel notifications | [NuGet](https://www.nuget.org/packages/Sunmeat.Signal) · [Extensions.DependencyInjection](https://www.nuget.org/packages/Sunmeat.Signal.Extensions.DependencyInjection) |
| [Sunmeat.Vault](https://github.com/sunmeat/vault) | Cryptography and secret storage | [NuGet](https://www.nuget.org/packages/Sunmeat.Vault) |
| [Sunmeat.Portal](https://github.com/sunmeat/portal) | File systems, storage and backups | [NuGet](https://www.nuget.org/packages/Sunmeat.Portal/) |
| [Sunmeat.Scribe](https://github.com/sunmeat/scribe) **(this project)** | Document generation and processing | 1.0.0 source and local packages prepared; NuGet publication pending |
| [Sunmeat.Flux](https://github.com/sunmeat/flux) | In-process Mediator, CQRS and Event Bus | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Flux/) |
| [Sunmeat.Synapse](https://github.com/sunmeat/synapse) | Unified API for cloud and local AI models, routing and cost control | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Synapse/) |

[All published packages](https://www.nuget.org/profiles/sunmeat) · [Ecosystem website](https://sunmeat.dev/dotnet)

Scribe 1.0.0 has no mandatory dependency on any other Sunmeat product; integration adapters (Prism/Pulse/Guard/Diff/Morph/Forge/Lens/Signal/Vault/Nexus/Portal/Flux/Synapse) are not shipped in 1.0.0. Published status belongs to each separate Sunmeat project and is shown in the NuGet column.

[Support the ecosystem](https://sunmeat.dev/support)

---

## ❤️ Support the project

Sunmeat.Scribe is free, open-source software created
and maintained by an independent developer.

If Scribe saves you time, simplifies document
generation, or helps you turn your ideas and data
into beautiful documents, consider supporting
its continued development.

Creating and maintaining free developer tools takes
time, effort, curiosity, and resources.

Your support helps fund:

- New document formats and rendering engines.
- Better PDF, Word, Excel, and PowerPoint support.
- Beautiful document templates and themes.
- Typography and international language support.
- Performance improvements and optimizations.
- Security improvements and automated tests.
- Documentation, examples, and educational materials.
- Long-term maintenance and platform compatibility.
- Development infrastructure and testing resources.
- Development tools and AI-assisted development
  subscriptions, including ChatGPT.
- New open-source .NET libraries for the community.

Every contribution, regardless of its size,
makes a difference.

Even a small donation can help turn the next idea
into another free tool for developers.

If this library saved you an hour, consider helping
the developer create the next one.

[![Support development](https://img.shields.io/badge/Support_development-EA4AAA?style=for-the-badge&logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)

[![Patreon](https://img.shields.io/badge/Patreon-000000?style=for-the-badge&logo=patreon&logoColor=white)](https://www.patreon.com/sunmeat)
[![Monobank](https://img.shields.io/badge/Monobank-181717?style=for-the-badge&logoColor=white)](https://send.monobank.ua/2YRyvEGWAn)

Financial support is entirely optional.

Sunmeat.Scribe remains free and open source.
No paid feature unlocks. No mandatory subscriptions.
No advertisements in your generated documents.

You can also support the project by starring the
repository, reporting issues, contributing code,
or sharing Scribe with other developers.

[![Star on GitHub](https://img.shields.io/badge/Star_on_GitHub-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/sunmeat/scribe)
[![Developer website](https://img.shields.io/badge/sunmeat.dev-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://sunmeat.dev/)

---

**Built with curiosity. Shared with the community.**

Copyright © 2026 Oleksandr Zahoruiko · [sunmeat.dev](https://sunmeat.dev/)
