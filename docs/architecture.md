# Architecture

## Layers

1. **Core model** (`Sunmeat.Scribe.Core`): immutable records for documents, pages, metadata, themes, blocks, charts, workbook cells and presentations. Builders are mutable composition objects that produce immutable snapshots on `Build()`.
2. **Composition** (Core): fluent document, table, Excel, presentation, report, certificate and invoice builders. Each builder has no mandatory DI, configuration file or attribute requirement.
3. **Validation and diagnostics** (Core): `ScribeDocumentValidator`, `ScribeWarning`, `ScribeRenderResult`, `ScribeUnsupportedBehavior`, `ScribeLimits`, `ScribePackageGuard`, `ScribeImageLoader`.
4. **Renderer contracts and registry** (Core): `IScribeRenderer`, `IWorkbookRenderer`, `IPresentationRenderer`, `ScribeRendererRegistry`, `ScribeFormats` capabilities and extension mapping.
5. **Format engines**: PDF (PDFsharp), DOCX/XLSX/PPTX (Open XML SDK), HTML (own writer + embedded CSS/JS + SVG charts), Markdown (Markdig + writer), CSV/TSV (own streaming writer/parser).
6. **Cross-cutting modules**: Charts (SVG geometry model -> SVG writer / SkiaSharp PNG painter), Barcodes (ZXing.Net BitMatrix -> SVG/PNG), Templates (DOCX editor + safe placeholder engine).
7. **Entry facade**: `Scribe` in the main package, plus `Scribe.Create(options => ...)` for default theme/culture and custom renderer registration.

## Single package distribution

The module projects above remain separate at compile time, but **only `Sunmeat.Scribe` is packable**. `Directory.Build.props` sets `IsPackable=false` by default and the facade project opts in. Its project references compile the module DLLs; a pack target adds those DLLs, their XML documentation and their PDBs to `lib/<tfm>/`. The facade's project references use `PrivateAssets="all"` so internal modules never appear as nuspec dependencies. The public package therefore:

- has exactly one package ID, `Sunmeat.Scribe`, version `1.0.0`;
- contains all 12 module assemblies and 12 XML documentation files under each of `net8.0`, `net9.0`, `net10.0`, `net11.0`;
- declares only external NuGet dependencies (Open XML SDK, Markdig, PDFsharp, SkiaSharp, SkiaSharp Linux native assets, System.Security.Cryptography.Pkcs, ZXing.Net);
- embeds the DejaVu fonts in the PDF module assembly and packs the font license under `licenses/LICENSE_DEJAVU`;
- carries SourceLink data for every module PDB in `Sunmeat.Scribe.1.0.0.snupkg`.

No `Sunmeat.Scribe.*` module is a NuGet dependency or a separately published package. Assembly names are an implementation detail; consumers reference only `Sunmeat.Scribe`.

## Rendering flow

`Builder.Build()` → validated `ScribeDocument` → `ScribeExporter.Save/Export` → registry lookup → renderer returns `ScribeRenderResult` with warnings and page count where known. File output goes to a temporary sibling file and is moved atomically on success.

Renderers never depend on each other's models for their own format semantics; the workbook and presentation models are specialized rather than forced into the document block tree.

## Custom renderers

See [custom-renderers.md](custom-renderers.md). Register a renderer with `ScribeRendererRegistry.Register(...)` or `Scribe.Create(o => o.AddRenderer(...))`.

## Determinism, limits and safety

- Common builds use `Deterministic=true`, `TreatWarningsAsErrors=true`, nullable reference types and XML documentation.
- Document validation runs before export and enforces block, table row/column, image byte and other limits.
- OOXML import first validates ZIP entry names, counts and sizes (`ScribePackageGuard`).
- No macro execution, remote fetch, external processes or telemetry exist in the core.
- Exporter failures do not replace an existing destination file.

## Roadmap

Not implemented in 1.0.0 and planned for later releases:

- OpenDocument (ODT/ODS/ODP), EPUB 3, RTF renderers.
- PDF manipulation (merge/split/extract/reorder/rotate), PDF reading/inspection APIs and preview rendering.
- Optional LibreOffice and Chromium conversion adapters with explicit configuration, isolated temp directories, timeouts and restricted browser networking.
- OCR integration; advanced PDF/UA, PDF/A, encryption and digital signatures.
- Native editable Excel and PowerPoint charts; speaker notes, animations and media in PPTX.
- Complex script shaping (HarfBuzz-class) and bidi layout in PDF.
- Dependency injection package, ASP.NET Core helpers package, CLI tool and extended document inspection/extraction APIs.
- Additional integrations with other Sunmeat libraries; none is required by the core.
- Benchmarks published only after real measurement.

## Repository layout

```text
src/Sunmeat.Scribe.Core
src/Sunmeat.Scribe.Pdf
src/Sunmeat.Scribe.Word
src/Sunmeat.Scribe.Excel
src/Sunmeat.Scribe.PowerPoint
src/Sunmeat.Scribe.Html
src/Sunmeat.Scribe.Markdown
src/Sunmeat.Scribe.Csv
src/Sunmeat.Scribe.Charts
src/Sunmeat.Scribe.Barcodes
src/Sunmeat.Scribe.Templates
src/Sunmeat.Scribe              (main facade package)
tests/Sunmeat.Scribe.Tests
examples/GalleryGenerator
assets/fonts                     (DejaVu font files + license)
docs, docs/uk, docs/screenshots
scripts                          (README and package verification)
.github/workflows                (CI, benchmarks, rendering tests, interoperability, publish)
```
