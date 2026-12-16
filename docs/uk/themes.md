# Теми й повторно використовувані стилі

`ScribeTheme` — незмінний запис дизайн-токенів: primary/accent/text/background/surface/muted/border, фон і текст заголовків таблиці, чергування рядків, код, success/warning/danger; сімейства шрифтів заголовків/тіла/mono, базовий розмір, масштаби H1–H4, line-height, відступи абзаців/секцій; палітра діаграм; `IsDark`.

Вбудовані теми (18): `Default`, `Modern`, `Minimal`, `Corporate`, `Academic`, `Elegant`, `Classic`, `Nord`, `Dracula`, `Dark`, `Monochrome`, `Pastel`, `Newspaper`, `Botanical`, `Luxury`, `Technology`, `Colorful`, `Custom`. `ScribeTheme.Get(name)` повертає тему без урахування регістру; `BuiltInNames` — упорядкований список. `ScribeTheme.Create()` — fluent-будівельник.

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

Теми впливають на PDF, DOCX, XLSX, PPTX, HTML і на експорт Markdown (де формат не здатен виразити токен, рендерер повідомляє про втрату). Колір не є єдиним носієм інформації: заголовки, підписи, легенди й семантична розмітка присутні. `ScribeStyle` (Bold/Italic/Underline/Strikethrough) використовується для заголовків таблиць і форматування клітинок/фрагментів. `ParagraphBuilder` керує фрагментами тексту; `Scribe.Component().Heading(...).Paragraph(...).Build()` → `ScribeComponent`, а `document.Add(component)` копіює блоки. Іменовані стилі з успадкуванням/циклодетекцією компонентів у 1.0.0 не реалізовано.

Теми сертифікатів (`CertificateTheme`: Academic, Classic, Modern, Elegant, Minimal, Gold, Botanical, Technology, DarkLuxury) відображаються на документні теми. XLSX застосовує шрифти теми, фон/текст заголовків і чергування; HTML генерує CSS-змінні для світлого й темного режимів; PPTX створює theme part із color scheme, font scheme і format scheme.
