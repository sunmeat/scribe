# PDF

PDF включено до єдиного пакета `Sunmeat.Scribe` (внутрішня збірка модуля `Sunmeat.Scribe.Pdf`); він використовує PDFsharp 6.2.4 (MIT) і працює з `ScribeDocument`.

```csharp
Scribe.Pdf()
    .PageSize(PageSize.A4)
    .Margins(24)
    .Title("Annual Report")
    .Heading("Overview")
    .Paragraph("The reporting period has ended.")
    .PageNumbers()
    .Save("report.pdf");
```

Можливості: A4/A3/A5/Letter/Legal/власні розміри, портрет/ландшафт, фон; заголовки 1–6, абзаци зі стилями, bold/italic/underline/strike, inline-код, посилання (зовнішні анотації та внутрішні anchor), списки/чеклісти, цитати, блоки коду з номерами рядків, TOC; автоматичні розриви сторінок, keep-with-next для заголовків, повторення заголовка таблиці та розбиття довгих рядків; таблиці з кольорами/вирівнюванням/чергуванням/пропорційними стовпцями; PNG/JPEG/GIF/BMP/WebP (у SkiaSharp); діаграми як растрові PNG (2.25×), QR/штрихкоди, текстові водяні знаки з явною прозорістю; колонтитули з текстом, логотипом, `PAGE`/`NUMPAGES`; вкладені PDF-закладки для заголовків; метадані й мова.

Шрифти: упаковані DejaVu Sans/Serif/Mono вбудовуються й підмножуються. `ScribePdfFonts.Register(family, regular, bold?, italic?, boldItalic?)` додає власний TrueType/OpenType. Невідомі сімейства відображаються на DejaVu Sans; serif-назви — на DejaVu Serif; mono-назви — на DejaVu Sans Mono.

Діагностика: `SCRIBE-PDF-CODE-HIGHLIGHT` (код без підсвічування), `SCRIBE-PDF-IMAGE-SCALED`, `SCRIBE-PDF-TABLE-WIDE`, `SCRIBE-PDF-CUSTOM-BLOCK`, `SCRIBE-PDF-IMAGE-WATERMARK`; у `Strict` будь-яке попередження спричиняє виняток до запису байтів.

Не реалізовано: читання/об’єднання/розбиття PDF, рендеринг сторінок у зображення, шифрування, цифрові підписи, tagged PDF/PDF/UA/PDF/A. Немає bidi, арабської/індійської форми скриптів, CJK-глифів. Діаграми в PDF растрові. PDFsharp пише власні рядки Producer/Creator; Scribe додає лише задані вами метадані.
