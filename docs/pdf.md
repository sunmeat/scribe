# PDF generation

PDF export is included in the single `Sunmeat.Scribe` package (internal module assembly `Sunmeat.Scribe.Pdf`, using PDFsharp 6.2.4, MIT). It works on the neutral `ScribeDocument` and has no Office, browser or native PDF library requirement beyond the embedded fonts.

```csharp
Scribe.Pdf()
    .PageSize(PageSize.A4)
    .Margins(24)
    .Theme(ScribeTheme.Modern)
    .Title("Annual Report")
    .Heading("Overview")
    .Paragraph("The reporting period has ended.")
    .PageNumbers()
    .Save("report.pdf");
```

## Features

- Page sizes: A4, A3, A5, Letter, Legal, custom points; portrait/landscape; background color; equal or individual margins.
- Text: headings level 1–6, paragraphs with styled runs, bold/italic/underline/strikethrough, inline code, links (external URI annotations and internal heading anchors), bullet/ordered/checklist lists, quotes, code blocks with optional line numbers, table of contents.
- Layout: automatic page breaks, keep-with-next behaviour for headings, table header repetition, row slicing across pages for long cells, wrapping of long words by grapheme, metric cards, horizontal rules, page breaks.
- Tables: themed header/alternating rows, per-cell background/text color/bold/italic/alignment, proportional column widths, inline cell images replaced by caption/alt text with a warning.
- Visual blocks: PNG/JPEG images (GIF, BMP, WebP converted via SkiaSharp first frame), charts rasterized from the chart engine, QR and 1D barcodes, text watermarks at explicit opacity/angle.
- Headers/footers: paragraph text, logo images, `PAGE` and `NUMPAGES` computed text, alignment, first-page flag. Page numbers render inside the reserved top/bottom band.
- Bookmarks/outline: every heading becomes a nested PDF bookmark with an outline page mode hint.
- Fonts: `ScribePdfFonts.Register(family, regular, bold?, italic?, boldItalic?)` adds custom TrueType/OpenType fonts; unknown families fall back to DejaVu Sans/Serif/Mono based on name hints.

## Diagnostics and strict mode

The renderer reports warnings such as `SCRIBE-PDF-CODE-HIGHLIGHT` (code rendered plain), `SCRIBE-PDF-IMAGE-SCALED` (image reduced to fit), `SCRIBE-PDF-TABLE-WIDE`, `SCRIBE-PDF-CUSTOM-BLOCK`, `SCRIBE-PDF-IMAGE-WATERMARK` and PDF metadata fallbacks. With `Unsupported = Strict`, any warning causes `ScribeUnsupportedException` before bytes are written.

## Not supported / limits

- No PDF reading, merging, splitting, rendering to image, encryption, or digital signature APIs in 1.0.0.
- No tagged PDF, PDF/UA or PDF/A conformance claim; internal PDF language/title metadata is not an accessibility certification.
- Bidi reordering, Arabic/Indic shaping and CJK glyph coverage are not implemented; DejaVu provides broad Latin/Greek/Cyrillic coverage.
- Charts are raster images inside PDF, not vector drawings.
- PDFsharp writes tool metadata Producer/Creator; Scribe only writes document metadata you explicitly configure.

See [compatibility.md](compatibility.md) and [the API tests](../tests/Sunmeat.Scribe.Tests/RenderingTests.cs).
