# Архітектура

## Шари

1. **Core-модель**: незмінні записи документа, сторінки, метаданих, тем, блоків, діаграм, клітинок робочої книги й презентацій. Будівельники — змінні об’єкти композиції, що створюють незмінний знімок у `Build()`.
2. **Композиція**: fluent-будівельники документа, таблиць, Excel, презентацій, звітів, сертифікатів і рахунків. Без обов’язкових атрибутів, DI чи конфігураційних файлів.
3. **Валідація й діагностика**: `ScribeDocumentValidator`, `ScribeWarning`, `ScribeRenderResult`, `ScribeUnsupportedBehavior`, `ScribeLimits`, `ScribePackageGuard`, `ScribeImageLoader`.
4. **Контракти й реєстр рендерерів**: `IScribeRenderer`, `IWorkbookRenderer`, `IPresentationRenderer`, `ScribeRendererRegistry`, можливості `ScribeFormats`.
5. **Форматні рушії**: PDF (PDFsharp 6.2.4), DOCX/XLSX/PPTX (Open XML SDK), HTML (власний writer + вбудовані CSS/JS + SVG), Markdown (Markdig + writer), CSV/TSV (власні потокові writer/parser).
6. **Модулі**: Charts (геометрія → SVG / SkiaSharp PNG), Barcodes (ZXing.Net BitMatrix → SVG/PNG), Templates (редактор DOCX + безпечний рушій заповнювачів).
7. **Фасад**: `Scribe` та `Scribe.Create(options => ...)` для теми/культури й реєстрації власних рендерерів.

Потік: `Builder.Build()` → валідований `ScribeDocument` → `ScribeExporter.Save/Export` → пошук у реєстрі → рендерер повертає `ScribeRenderResult` із попередженнями й кількістю сторінок (де відомо). Робочі книги й презентації мають спеціалізовані моделі, а не штучно втиснені в дерево блоків документа.

## Рішення безпеки

Детерміновані збірки, `TreatWarningsAsErrors`, nullable, XML-документація. Валідація перед експортом, ліміти блоків/таблиць/зображень. OOXML-імпорт спершу перевіряє ZIP (`ScribePackageGuard`). Ядро не виконує макроси, не звертається до мережі, не запускає процеси й не містить телеметрії. Невдалий експорт не пошкоджує наявний файл.

## Roadmap

Не входить у 1.0.0: OpenDocument (ODT/ODS/ODP), EPUB 3, RTF; PDF merge/split/інспекція/рендеринг; адаптери LibreOffice/Chromium; OCR; PDF/UA, PDF/A, шифрування й цифрові підписи; нативні редаговані діаграми Excel/PowerPoint, нотатки, анімації та медіа PPTX; складна форма скриптів і bidi для PDF; пакети DI, ASP.NET Core, CLI та розширені API інспекції/вилучення; інтеграції з іншими бібліотеками Sunmeat; відкриті бенчмарки.

## Структура

```text
src/Sunmeat.Scribe.Core
src/Sunmeat.Scribe.Pdf
src/Sunmeat.Scribe.Word
src/Sunmeat.Scribe.Excel
src/Sunmeat.Scribe.PowerPoint
src/Sunmeat.Scribe.Html
src/Sunmeat.Scribe.Markdown
src/Sunmeat.Scribe.Csv
src/Sunmeat.Scribe.Charts
src/Sunmeat.Scribe.Barcodes
src/Sunmeat.Scribe.Templates
src/Sunmeat.Scribe              (головний фасад)
tests/Sunmeat.Scribe.Tests
examples/GalleryGenerator
assets/fonts                     (DejaVu + ліцензія)
docs, docs/uk, docs/screenshots
scripts                          (перевірка README й пакетів)
.github/workflows                (CI, benchmarks, rendering-tests, interoperability, publish)
```
