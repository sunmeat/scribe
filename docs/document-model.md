# Universal document model

`ScribeDocument` is an immutable record composed of:

- `Metadata` (`ScribeMetadata`): title, author, subject, description, keywords, language, created/modified timestamps and custom string properties.
- `Theme` (`ScribeTheme`): colors, fonts, spacing, table/code colors and chart palette.
- `Page` (`ScribePageSettings`): size in points, orientation, margins, background color.
- `Sections`: each holds blocks and optional header/footer overrides; the fluent builder emits one section.
- `Header`, `Footer`: `ScribeHeaderFooter` with blocks and first-page/odd/even flags.
- `Watermark`: explicit optional `ScribeWatermark`.

## Blocks

`ScribeHeading` (level 1–6), `ScribeParagraph` (list of `ScribeTextRun`), `ScribeList` (bullets/ordered/checklist, levels, checked state), `ScribeBlockQuote`, `ScribeCodeBlock` (language, line numbers, dark display), `ScribeImage` (bytes, media type, display options, alt text, caption), `ScribeTable` (columns, rows, header style, alternating rows, borders, caption, interactive flags), `ScribeChartBlock`, `ScribeMetricCards`, `ScribeQrCode`, `ScribeBarcode`, `ScribeTableOfContents`, `ScribePageBreak`, `ScribeHorizontalRule`, `ScribeCustomBlock`.

Text runs support Bold, Italic, Underline, Strikethrough, inline code, font family/size/color, link targets (`http`, `https`, `mailto`, `tel`, or `#anchor`) and dynamic fields (page number, total pages, document title, current date).

## Validation

`ScribeDocumentValidator.Validate(document)` throws `ScribeValidationException` for out-of-range heading levels, malformed tables, empty image data, image byte limit violations, invalid chart series (empty, mismatched lengths, non-finite values), empty QR/barcode data, bad dimensions, unknown custom block names and excessive block/table limits. It returns warnings for an empty document. Renderers additionally validate format-specific limitations.

## Builder example

```csharp
var doc = Scribe.Document()
    .Theme(ScribeTheme.Modern)
    .PageSize(PageSize.A4)
    .Margins(48)
    .Add(Scribe.Component().Heading("Reusable header").Paragraph("Component body").Build())
    .Build();
```

`Scribe.ComponentBuilder` collects blocks into a `ScribeComponent`; blocks are copied into the document when added, so later changes to a builder do not mutate already-built documents.

## Tables over objects

`TableBuilder<T>` supports automatic scalar-property discovery, explicit expressions via `.Column(x => x.Name, "Header")`, custom headers/formats/alignment/width weights, alternating rows, borders, captions, empty text and interactive flags for HTML. Sensitive fields should be explicitly excluded through `[ScribeIgnore]` on the model or by using explicit columns.

## Workbook and presentation models

`ScribeWorkbook` contains `ScribeWorksheet` instances with sparse `ScribeCellAddress`-keyed cells, style, optional formula/hyperlink, merged ranges, column/row metrics, frozen panes and AutoFilter. `ScribePresentation` contains `ScribeSlide`s with layout kind, title, subtitle, main/left/center/right blocks, speaker notes flag and a slide size. Both are built by their dedicated fluent builders (`ExcelBuilder`, `PresentationBuilder`).
