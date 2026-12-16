# Security and privacy

This guide describes implemented protections and their boundaries. See [SECURITY.md](https://github.com/sunmeat/scribe/blob/main/SECURITY.md) for private reporting.

## Import hardening

- `ScribePackageGuard.ValidateZip` checks entry count (default 4096), each declared uncompressed size (64 MiB), total declared size (256 MiB), compression ratio for entries over 1 MiB (default 200) and rejects names containing `..`, rooted paths, drive letters or NUL. Run before opening OOXML packages.
- Open XML SDK parses without resolving external entities; DTDs are not processed. Markdig parses Markdown without emitting raw HTML; HTML tags in Markdown are stripped with warnings.
- Word/XLSX/PPTX importers do not execute macros, external links, DDE or embedded objects. Macro-enabled packages are rejected for editing and reported. There is no `.docm`/`.xlsm` generation.
- Package write never extracts files to disk; output is a fresh ZIP produced by the SDK.

## Export hardening

- HTML: every user text, attribute and SVG label is encoded; safe link schemes only. No raw HTML injection API. No CDN, external CSS/JS/fonts, analytics or image URLs.
- CSV: optional `ProtectFormulas()` prefixes risky string fields. Default leaves data untouched, documented. Exporting CSV from untrusted data to spreadsheet software is inherently risky if protection not enabled.
- XLSX: only `SetFormula` creates formulas; strings that look like formulas stay inline strings. `ScribeFormulaGuard` blocks external workbook refs (`[`/`]`/`|`), DDE, WEBSERVICE, RTD, CALL, EXEC (case-insensitive word patterns).
- Templates: only path lookup over public properties and format strings; no code evaluation, reflection invocation (beyond internal property reading of supplied model), shell or math expressions. Values staged behind sentinels prevent re-expansion; keys/values cannot escape to output paths in batch mode.
- Images: local only, max bytes/pixels/dimensions, SVG rejected (no script execution possible). GIF/BMP/WebP decode through SkiaSharp with header sniff first.
- File writes: atomic sibling temp file; failed rendering removes temp and leaves existing destination intact. JSON invoice export and CSV typed streaming do the same.
- Metadata: only configured document metadata is written. PDFsharp automatically writes PDF Producer/Creator strings; no author/username/local path is inserted by Scribe. Custom metadata keys are sanitized for PDF.

## Resource safety

`ScribeLimits` defaults: 200,000 blocks, 200,000 table rows, 256 table columns, 8000 image points dimension, 32 MiB image bytes, 40,000,000 decoded pixels. Excel import: 1.5 M cells per sheet, 255 sheets; sheet names max 31 chars and invalid characters rejected; cell values max 32,767 chars; formula max 8,192 chars. Batch concurrency clamped 1–32. PDF table header taller than page throws. PPTX limits overflow via estimation/autofit warnings. The parser/validator checks sizes before expensive decoding.

## Known non-goals / risks

- Third-party libraries (PDFsharp, Open XML SDK, SkiaSharp, Markdig, ZXing, Markdig) are not audited by the Scribe project. Keep dependencies updated; NuGet audit runs in CI.
- No sandbox for rendering; malicious documents can still consume substantial CPU/memory/time within configured limits. For untrusted multi-tenant workloads use isolation (process/container, quotas, no network, OS user) as defense in depth.
- No PDF encryption/signature validation, no digital signature verification; image signatures are explicitly visual only.
- No OCR/anti-virus scanning.
- The static HTML's inline script was reviewed structurally and covered by unit tests; it was not exercised in an automated real browser in this validation run.
- Not certified for WCAG, PDF/UA or PDF/A. Internal accessibility report helper `ValidateAccessibility()` is not implemented in 1.0.0.

## Privacy

No telemetry, analytics, hidden network connections or ads. Scribe core never downloads fonts/images/documents and never invokes external processes. No Sunmeat watermark or developer metadata is added; financial support is voluntary and never gates functionality.
