# Unicode, fonts and localization

Scribe stores text in .NET strings and encodes text output as UTF-8 (no BOM unless explicitly requested for CSV).

## Verified scripts

Automated tests exercise Ukrainian (`І і Ї ї Є є Ґ ґ`, `Олена Коваленко`), French diacritics (`Élodie façade`) and HTML/PDF/Office text extraction for these values. Cyrillic and Latin text render correctly in PDF with bundled DejaVu fonts.

## PDF fonts

- Bundled: DejaVu Sans (regular/bold/italic/bold-italic), DejaVu Sans Mono, DejaVu Serif (regular/bold), embedded and subset by PDFsharp.
- Theme family mapping: unknown sans names map to DejaVu Sans; Georgia/Times/Cambria/garamond map to DejaVu Serif; Consolas/Courier/Menlo/Monaco map to DejaVu Sans Mono. Arial, Helvetica, Segoe UI, Calibri, Roboto, Noto Sans, Inter are explicit sans aliases.
- Custom fonts: `ScribePdfFonts.Register("Noto Sans", regularBytes, boldBytes, italicBytes, boldItalicBytes)` with TrueType/OpenType data. Validate license before embedding; Scribe embeds the supplied bytes as subsets.
- Registration applies process-wide for the life of the process.

Complex text shaping is **not** implemented in PDF: no HarfBuzz/Glyph shaping, no Arabic joining, no Indic reordering, no bidi algorithm for mixed RTL/LTR paragraphs. Do not treat glyph presence as correct shaping. CJK glyphs are not bundled; supply a font with coverage via registration for those scripts where the renderer can map code points. Color emoji are not supported in PDF. HTML relies on the browser; Office relies on installed fonts.

## Office/HTML fonts

Word/XLSX/PPTX store font family names (theme fonts). Font embedding and font subsetting for Office formats are not implemented. Headless Linux/Docker generation requires no fonts except PDF's embedded resources. HTML uses CSS stacks and has no external font loading.

## Localization

- Certificate and invoice wording supports `en` and `uk` through `.Language(...)` and `Scribe.Templates.*`.
- Built-in template title helpers: `Scribe.Templates.Invoice/Receipt/Certificate/Diploma/Report(language)`; `Scribe.Templates.Languages` returns `en`, `uk`.
- Dates/numbers use the configured culture (ScribeRenderOptions.Culture, builder.Culture, template.Culture, `[ScribeColumn]` formats).
- The library does not auto-translate user content; Ukrainian/Russian/other text can be authored in any language because text is plain Unicode.
- Tests verify en/uk template wording presence through PDF generation; more locales can use the same mechanism.

Known Unicode considerations: normalization is left to the caller (Scribe does not call `Normalize()` on user text); combining marks are handled as grapheme clusters when breaking over-long words in PDF; CJK line-breaking rules are approximate (whitespace and per-grapheme breaks), not dictionary-based; emoji may be missing in PDF/Office rendering.
