# Benchmarks and performance measurements

**Status: no benchmark results have been measured or published for this 1.0.0 snapshot.**

No BenchmarkDotNet run was executed during the release-preparation session. Synthetic performance numbers are deliberately not included. The repository has a placeholder benchmark area only if a benchmark project is added; do not cite any external number as Scribe's.

## How to measure later

A future `benchmarks/Sunmeat.Scribe.Benchmarks` project should use BenchmarkDotNet with:

- realistic datasets: 100, 1,000, 10,000, 100,000 rows; 1,000,000 rows only for true streaming CSV/XLSX;
- 1, 10, 100 and up to 1,000-page PDFs where appropriate;
- 10, 50, 100 slides for PPTX;
- identical operation definitions per comparison; never compare a rich themed document against a minimal text dump;
- report CPU, RAM, OS, runtime, renderer, font configuration, document complexity and benchmark parameters with every result.

Measure construction, PDF/DOCX/XLSX/PPTX/CSV/HTML/Markdown generation, template rendering, tables, charts, image embedding, fonts, certificates, streaming export and allocations.

## Observed engineering facts (not benchmark claims)

- CSV/TSV and `IAsyncEnumerable` export write row-by-row with bounded buffers.
- PDF text layout caches `XFont` objects per render pass; table/image asset memory is per document.
- Charts use a shared geometry model rendered to SVG or SkiaSharp PNG.
- Batch generation clamps concurrency to 1–32 and opens one editor per item.
- DOCX/XLSX/PPTX build complete ZIP packages in memory; PDFsharp builds in-memory pages; those formats are not constant-memory streaming.

See [architecture.md](architecture.md#determinism-limits-and-safety) for architecture notes.
