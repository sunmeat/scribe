# Getting started

Install the single package (once published on NuGet):

```shell
dotnet add package Sunmeat.Scribe --version 1.0.0
```

Until publication, build the package locally with `dotnet pack src/Sunmeat.Scribe/Sunmeat.Scribe.csproj -c Release --include-symbols -o artifacts` and add the resulting `artifacts` folder as a local NuGet source. It produces only `Sunmeat.Scribe.1.0.0.nupkg` and `Sunmeat.Scribe.1.0.0.snupkg`.

## Minimal program

```csharp
using Sunmeat.Scribe;

Scribe.Document().Title("Hello, world!").Paragraph("My first document.").Save("hello.pdf");
Scribe.Word().Title("Welcome").Paragraph("A DOCX file.").Save("welcome.docx");
Scribe.Excel().Sheet("Users").Table(users).AutoFit().Save("users.xlsx");
Scribe.Presentation().Slide(slide => slide.Title("Introduction").Paragraph("Welcome.")).Save("intro.pptx");
```

The single `Sunmeat.Scribe` package includes every implemented renderer, chart and barcode engine, templates and the core model. Renderers register themselves on first use. You never install module assemblies separately.

## Package contents

There are **no optional Scribe packages**. One reference provides every format and helper:

| Need | Provided by |
| --- | --- |
| PDF, DOCX, XLSX, PPTX | module assemblies inside `Sunmeat.Scribe` |
| HTML, Markdown, CSV/TSV | module assemblies inside `Sunmeat.Scribe` |
| Charts, QR/barcodes, templates, certificates, invoices, reports | module assemblies inside `Sunmeat.Scribe` |

The module projects remain separate in source (`src/Sunmeat.Scribe.Core`, `src/Sunmeat.Scribe.Pdf`, and so on) but are **not** packed or published as NuGet packages. They are build-time project references of the one deliverable package.

## Export policies

```csharp
var strict = new ScribeRenderOptions { Unsupported = ScribeUnsupportedBehavior.Strict };
var document = Scribe.Document().Paragraph("Body").CodeBlock("var x = 1;", "csharp").Build();
// throws ScribeUnsupportedException: syntax highlighting is not applied in PDF
document.ToPdf(strict);
```

Default `BestEffort` keeps content that is representable and returns warnings from the exporter (`ScribeRenderResult.Warnings`). `Fallback` replaces some unsupported constructs (horizontal rule for Markdown page break, PNG image for PPTX chart, data-URI chart in Markdown).

## Data

Table and CSV export discover readable public scalar properties of your classes. No attributes are required. Use `[ScribeIgnore]` to hide a property (for example a password) from automatic output and `[ScribeColumn("Header")]` to change a header. Explicit columns use strongly typed expressions:

```csharp
Scribe.Report().Title("Students").Table(students, table => table
    .Column(x => x.Name, "Name")
    .Column(x => x.Score, "Score", "N2")
    .AlternatingRows()).Save("students.pdf");
```

See also: [Document model](document-model.md) · [Compatibility](compatibility.md) · [Security](security.md)
