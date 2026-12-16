# Document conversion

Scribe exposes structural conversion without external engines.

```csharp
var result = await Scribe.ConvertAsync("document.md", "document.pdf", cancellationToken);
if (!result.Success) Console.Error.WriteLine(result.Error);

bool supported = Scribe.CanConvert(ScribeFormat.Xlsx, ScribeFormat.Csv);
foreach (var pair in Scribe.ConversionCapabilities)
    Console.WriteLine($"{pair.Source} -> {pair.Destination} ({pair.Fidelity})");
```

## Conversion matrix

| Source \ Destination | PDF | DOCX | HTML | Markdown | XLSX | CSV | TSV |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Markdown | Yes | Yes | Yes | Yes | No | No | No |
| CSV / TSV | Yes | Yes | Yes | Yes | Yes | Yes | Yes |
| XLSX | Yes | Yes | Yes | Yes | Yes | Yes | Yes |
| DOCX | Yes | Yes | Yes | Yes | No | No | No |
| PDF | No | No | No | No | No | No | No |

`ConversionResult` fields: SourceFormat, DestinationFormat, Success, Warnings, UnsupportedElements, FormattingLosses, RequiredExternalEngine (always null in 1.0.0), Duration, OutputPath, Error.

Fidelity notes:

- Markdown → document formats is structural (headings, paragraphs, runs, lists, quotes, code, tables); export warnings from the target renderer are appended.
- CSV/TSV → XLSX keeps cells as text (no type guessing) in a sheet `Sheet1` with bold header and frozen header; to document formats first row becomes column headers, empty header names become `Column N`.
- XLSX → CSV/TSV uses the first worksheet only and reports a warning for additional sheets; values are formatted with invariant culture; formulas without cached results become empty cells (not zero). XLSX → document formats creates one section per worksheet with heading name and table. XLSX → XLSX copies the workbook model.
- DOCX → other formats imports headings/runs/tables via `WordDocumentReader`: formatting is simplified (some character attributes, no images/headers/footers/SDT controls); warnings identify skipped content. This is **not** a pixel-accurate or fully faithful Word reproduction.
- PDF is an output-only format. PDF → DOCX/XLSX or any reconstruction from PDF is not promised; PDF parsing is not available in 1.0.0.
- Same source/destination full path is rejected with a failed result; source is never overwritten.

Missing files throw or return failure? IO errors while converting are caught and returned as `Success=false` with `Error` message; invalid paths/extensions return a failed result with a warning. `OperationCanceledException` is propagated. Output writes are atomic (temporary file then move) via renderers; failed conversions do not partially replace the target.

External engines (LibreOffice/Chromium adapters) are planned but not part of 1.0.0. `RequiredExternalEngine` is therefore null for every built-in pair.
