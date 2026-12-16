# Markdown documents

Markdown support is included in the single `Sunmeat.Scribe` package (internal module assembly `Sunmeat.Scribe.Markdown`). It exports Scribe documents to Markdown and imports Markdown into the Scribe model using Markdig 1.6.0 (BSD-2-Clause).

```csharp
Scribe.Markdown()
    .Title("Project Documentation")
    .Heading("Installation")
    .Code("dotnet add package Example", "shell")
    .Table(data)
    .Save("README.md");
```

## Export

Supported: ATX headings `#`–`######`, paragraphs with bold `**`, italic `*`, strikethrough `~~`, inline code, links `[text](url)`, bullets `-`, ordered lists `1.`, checklists `- [x]`/`- [ ]`, block quotes, fenced code (switches to tildes when the code contains triple backticks), tables with alignment markers, horizontal rules, images as data URI and TOC links.

Not representable (reported as warnings with element type and strategy): text color/font/size, paragraph color/spacing/alignment, alternating row colors and cell styles, code line numbers/dark theme, charts/QR/barcodes by default (Fallback embeds a data-URI image), interactive table behavior, page headers/footers and watermarks, page breaks (Fallback emits `---`).

### NuGet-compatible mode

```csharp
string md = document.ToString(ScribeFormat.Markdown, new ScribeRenderOptions { NuGetCompatibleMarkdown = true });
```

Underline formatting normally uses `<u>…</u>`. In NuGet-compatible mode that tag is omitted with `SCRIBE-MD-UNDERLINE` warning; other escaping is Markdown-only. Raw HTML tags in user text are backslash-escaped as `\<tag\>`, never emitted as HTML; HTML inside fenced code is text content only.

## Import

`ScribeMarkdown.Import(markdown)` returns a `ScribeDocument`; `ImportDetailed` returns `MarkdownImportResult(Document, Warnings)`. It recognizes headings, paragraphs with basic emphasis/code/links, bullet/ordered/task lists and nested lists, fenced and indented code, block quotes, thematic breaks and pipe tables with alignment. Raw HTML blocks and inline tags are skipped with warnings and never passed to output. Link schemes other than `http/https/mailto/tel/#anchor` are downgraded to plain text. Markdown images are not fetched or embedded during import and produce a skipped warning. Unsupported Markdown blocks produce warnings rather than silently disappearing.

Markdown syntax in this subset intentionally avoids raw HTML by default. For example, underline cannot round-trip through Markdown without HTML, so export warns in NuGet-compatible mode.
