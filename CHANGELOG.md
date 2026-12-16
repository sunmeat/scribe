# Changelog

All notable changes to Sunmeat.Scribe are documented here. Versions follow Semantic Versioning. The initial release version is fixed at `1.0.0`.

## [1.0.0] - 2026-12-16

Initial release. Distribution is a single NuGet package, `Sunmeat.Scribe` 1.0.0, with a matching SourceLink symbol package. NuGet publication requires separate explicit approval.

### Added

- Single `Sunmeat.Scribe` NuGet package (plus `Sunmeat.Scribe.1.0.0.snupkg`) containing all 12 module assemblies, their XML documentation and SourceLink PDBs for `net8.0`, `net9.0`, `net10.0` and `net11.0`. Internal module projects are not separately packable; the nuspec lists only external dependencies.
- Release validation on all four target runtimes, cross-platform CI (Linux, Windows, macOS), package content inspection and an isolated consumer test that installs the single package from a local feed and exercises every shipped format.
- Immutable universal document model, workbook model and presentation model with fluent builders.
- Built-in themes: Default, Modern, Minimal, Corporate, Academic, Elegant, Classic, Nord, Dracula, Dark, Monochrome, Pastel, Newspaper, Botanical, Luxury, Technology, Colorful and Custom builder.
- PDF renderer built on MIT-licensed PDFsharp 6.2.4 with embedded DejaVu Sans fonts, searchable text, headings, automatic pagination, repeated table headers, row splitting, images, rasterized charts, QR codes, barcodes, headers, footers, page numbers, bookmarks, internal links, table of contents, metrics, code blocks and explicit text watermarks.
- DOCX renderer using the Open XML SDK: styles, headings, rich runs, hyperlinks, lists, tables, images, charts as images, QR codes, barcodes, headers/footers with fields, TOC field, bookmarks and metadata.
- Safe Word editing: cross-run placeholder replacement, content control population, paragraph/table insertion, metadata editing and passive text extraction.
- XLSX renderer: typed cells, cell styles, number formats, formulas stored for recalculation, merged ranges, column/row sizing, AutoFit estimates, frozen panes, AutoFilter, hyperlinks and metadata.
- XLSX reader and typed import with structured errors, custom converters and worksheet-name/formula guards.
- PPTX renderer with editable text, bullet lists, tables, images, simple shapes, metrics, QR codes, barcodes and speaker-note warnings.
- Self-contained semantic HTML renderer with themes, light/dark toggle, inline SVG charts, embedded images, TOC and interactive searchable/sortable/filterable/paginated tables with CSV export.
- Markdown export and Markdown import into the Scribe model (Markdig), with NuGet-compatible no-raw-HTML output mode.
- Streaming CSV/TSV export and parsing with quoting, multiline fields, culture-aware formatting, optional BOM, optional formula-injection protection, async enumerable input and cancellation.
- SVG and PNG chart rendering: bar/column, horizontal bars, line, area, stacked bars, pie, doughnut and scatter; null values and validation.
- QR codes (Code/QR via ZXing.Net) and linear barcodes Code 128, Code 39, EAN-13, EAN-8, UPC-A with SVG/PNG output; decoded in tests with ZXing.
- DOCX template engine with nested model paths, format strings, defaults, custom formatters, missing-value policies, sentinel-based injection resistance, bounded-concurrency batch generation, progress reporting and filename traversal protection.
- Report, certificate and invoice builders with decimal calculations and explicit rounding; localized English/Ukrainian wording helpers.
- Structural conversion matrix for Markdown, CSV/TSV, XLSX and DOCX sources to the supported render outputs; `ConversionResult` with warnings and formatting losses.
- Format capability registry, custom renderer registration, strict/best-effort/fallback export behavior, atomic file replacement and cancellation support.
- xUnit test suite covering generated structure, Open XML validation, PDF text extraction, CSV/Excel round trips, HTML escaping, chart/barcode verification, templates, invoices and package security.

### Known limitations

- No OpenDocument, EPUB, RTF, OCR, PDF merge/split, document preview rendering, external LibreOffice/Chromium adapters, CLI, DI or dedicated ASP.NET Core integration package are shipped in 1.0.0.
- Native editable spreadsheet/presentation charts, speaker notes, animations, audio/video, PDF encryption, digital signatures, tagged PDF and advanced accessibility conformance are not implemented.
- PDF font embedding uses bundled DejaVu fonts; complex script shaping, bidi layout and CJK glyph coverage are not implemented.
- DOCX→PDF and other conversions from Office formats are structural and report formatting losses; they are not pixel-faithful.
- PDFsharp 6.5.x is not used because it became AGPL-3.0-only; PDFsharp 6.2.4 is MIT.
