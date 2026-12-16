# Getting started

Install the main package (once published on NuGet):

```shell
dotnet add package Sunmeat.Scribe --version 1.0.0
```

Until publication, build the packages locally with `dotnet pack -c Release -o artifacts` and add the resulting `artifacts` folder as a local NuGet source.

## Minimal program

```csharp
using Sunmeat.Scribe;

Scribe.Document().Title("Hello, world!").Paragraph("My first document.").Save("hello.pdf");
Scribe.Word().Title("Welcome").Paragraph("A DOCX file.").Save("welcome.docx");
Scribe.Excel().Sheet("Users").Table(users).AutoFit().Save("users.xlsx");
Scribe.Presentation().Slide(slide => slide.Title("Introduction").Paragraph("Welcome.")).Save("intro.pptx");
```

The main package references every implemented renderer and registers them on first use. If you reference only a format package directly, add `Sunmeat.Scribe.Core` plus the needed renderer package; renderer lookup succeeds when that assembly is present next to the application.

## Optional packages

| Need | Package |
| --- | --- |
| Main facade with all implemented renderers | `Sunmeat.Scribe` |
| PDF only | `Sunmeat.Scribe.Pdf` + `Sunmeat.Scribe.Core` |
| DOCX + templates | `Sunmeat.Scribe.Word` + `Sunmeat.Scribe.Templates` + Core |
| XLSX | `Sunmeat.Scribe.Excel` + Core |
| PPTX | `Sunmeat.Scribe.PowerPoint` + Core |
| CSV/TSV only | `Sunmeat.Scribe.Csv` + Core |
| Charts as PNG/SVG | `Sunmeat.Scribe.Charts` |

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
