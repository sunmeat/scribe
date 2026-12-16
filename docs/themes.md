# Themes and reusable styles

`ScribeTheme` is an immutable record of design tokens:

- Primary, accent, text, background, surface, muted text, border colors.
- Table header background/text, alternating row, code background/text, success/warning/danger colors.
- Heading/body/monospace font family names, base font size, H1–H4 scales, line height, paragraph/section spacing.
- Chart palette colors and an `IsDark` flag.

Presets (18): `Default`, `Modern`, `Minimal`, `Corporate`, `Academic`, `Elegant`, `Classic`, `Nord`, `Dracula`, `Dark`, `Monochrome`, `Pastel`, `Newspaper`, `Botanical`, `Luxury`, `Technology`, `Colorful` and `Custom` (`ScribeTheme.Custom` or `.Create()`). `ScribeTheme.Get(name)` returns a preset case-insensitively and lists valid names in its exception for unknown values. `ScribeTheme.BuiltInNames` returns the ordered names.

```csharp
var theme = ScribeTheme.Create()
    .Name("Brand")
    .PrimaryColor("#4F46E5")
    .AccentColor("#EC4899")
    .TextColor("#111827")
    .BackgroundColor("#FFFFFF")
    .SurfaceColor("#F8FAFC")
    .HeadingFont("Georgia")
    .BodyFont("Segoe UI")
    .BaseFontSize(11)
    .LineHeight(1.45)
    .ChartPalette("#4F46E5", "#06B6D4", "#F59E0B")
    .Build();
```

Themes influence PDF, DOCX, XLSX, PPTX, HTML and Markdown-capable metadata (where a format cannot express a token, renderers warn for meaningful loss). Color is not the sole carrier of information; headers, labels, legends and semantic markup are present.

`ScribeStyle` flags: `Bold`, `Italic`, `Underline`, `Strikethrough` are used by table header style and cell/run formatting. Rich text is specified with `ParagraphBuilder` (`Text`, `Bold`, `Italic`, `Underline`, `Code`, `Link`, `Align`, `SpaceAfter`, `Color`). Reusable components: `Scribe.Component().Heading(...).Paragraph(...).Build()` returns `ScribeComponent`; `document.Add(component)` copies its blocks. Named style registration/inheritance and component cycle detection are not implemented in 1.0.0.

Named built-in certificate themes (`CertificateTheme`) map to document themes; `ScribeTheme.Create()` is also used for custom certificates. XLSX theme applies default fonts, header fills/text, and alternate-row fills. HTML derives CSS variables for both light/dark modes. PPTX builds a theme part with color scheme, font scheme and format scheme.
