# Word documents

DOCX support is included in the single `Sunmeat.Scribe` package (internal module assembly `Sunmeat.Scribe.Word`). It creates and edits DOCX using the Open XML SDK (`DocumentFormat.OpenXml` 3.5.1, MIT). Microsoft Word is not required to generate files.

## Generation

```csharp
Scribe.Word()
    .Theme(ScribeTheme.Modern)
    .Title("Employment Agreement")
    .Paragraph(p => p.Bold("Bold ").Italic("italic ").Link("site", "https://example.test/"))
    .Bullets("A", "B")
    .Numbered("One", "Two")
    .Table(rows)
    .Image("logo.png", image => image.Width(120).AltText("Logo"))
    .Footer(f => f.Align(ScribeTextAlignment.Center).PageNumber("Page ").TotalPages(" of "))
    .Metadata(m => m.Title("Agreement").Author("Example Company"))
    .Save("agreement.docx");
```

Generated parts: styles (Normal, Heading 1–6 with outline levels, Code), numbering definitions, document body, section properties, header/footer parts, image parts, relationships and core metadata. Headings get bookmarks used by internal hyperlinks. Table of contents is written as a real Word TOC field (`TOC \o "1-3" \h \z \u`); Word/LibreOffice must update fields to populate it. `PAGE`/`NUMPAGES`/`TITLE`/`DATE` fields are `SimpleField` elements in headers/footers.

Themes map to Word colors/fonts; run-level color/font/size override paragraph styles. Tables have fixed layout, themed header shading, repeated header row, `w:cantSplit` rows and cell margins. Images use DrawingML inline pictures; PNG/JPEG are inserted directly, other raster formats are converted to PNG (GIF first frame).

## Safe template editing

```csharp
using var editor = WordDocumentEditor.Open("template.docx");
editor.Replace("{{Name}}", "Олена");
editor.Replace("{{Total}}", total, "N2");
editor.PopulateContentControl("student", "CT-2026-001");
editor.AppendParagraph("Appendix", 2);
editor.AppendTable(table);
editor.SetMetadata(m => m.Title("Certificate").Author("Example"));
editor.SaveAs("result.docx");
```

- `Replace` builds one logical paragraph text from all `w:t` nodes, replaces occurrences even when a placeholder is split across runs, keeps surrounding formatting and supports repeated placeholders and headers/footers.
- `PopulateContentControl` finds a structured document tag by alias or tag and writes text into it.
- `AppendParagraph`/`AppendTable` insert before the final section properties.
- `SetMetadata` writes valid core properties XML; input/template source file is never modified by `SaveAs`.
- `ToBytes()` clones the edited package after saving the document part.
- Macro-enabled packages (`vbaProject.bin`) are rejected for editing. Unknown parts not touched during editing are preserved by the package.

Batch templates are rendered by the internal `Sunmeat.Scribe.Templates` module assembly included in the same `Sunmeat.Scribe` package: see [templates.md](templates.md).

## Reading and extraction

`WordDocumentReader.Import(path | bytes | stream)` returns `WordImportResult(Document, Warnings)`. It imports headings and runs with basic character properties, external/internal hyperlinks, TOC as a `ScribeTableOfContents` block and simple tables. Embedded images, headers/footers and nested tables are skipped/reported; this is a structural import, not a full fidelity reconstruction. `WordTextExtractor.ExtractText` returns paragraph/table/content-control text from the main document.

## Not in 1.0.0

Footnotes, comments, real Word shape generation, image replacement by name, repeating template sections using control-flow loops, Office font embedding, legacy `.doc` and GUI-verified Office rendering are not implemented. Every generated complex document in tests passes `OpenXmlValidator`; two-way field behaviour in Word itself was not visually tested on this machine.
