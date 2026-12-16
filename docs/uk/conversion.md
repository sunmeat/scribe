# Конвертація документів

```csharp
var result = await Scribe.ConvertAsync("document.md", "document.pdf", cancellationToken);
if (!result.Success) Console.Error.WriteLine(result.Error);

bool supported = Scribe.CanConvert(ScribeFormat.Xlsx, ScribeFormat.Csv);
foreach (var pair in Scribe.ConversionCapabilities)
    Console.WriteLine($"{pair.Source} -> {pair.Destination} ({pair.Fidelity})");
```

| Джерело \\ Призначення | PDF | DOCX | HTML | Markdown | XLSX | CSV | TSV |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Markdown | Так | Так | Так | Так | Ні | Ні | Ні |
| CSV / TSV | Так | Так | Так | Так | Так | Так | Так |
| XLSX | Так | Так | Так | Так | Так | Так | Так |
| DOCX | Так | Так | Так | Так | Ні | Ні | Ні |
| PDF | Ні | Ні | Ні | Ні | Ні | Ні | Ні |

`ConversionResult`: SourceFormat, DestinationFormat, Success, Warnings, UnsupportedElements, FormattingLosses, RequiredExternalEngine (завжди null у 1.0.0), Duration, OutputPath, Error.

- Markdown → документні формати: структурно (заголовки, абзаци, фрагменти, списки, цитати, код, таблиці) + попередження цільового рендерера.
- CSV/TSV → XLSX: текст без вгадування типів, аркуш `Sheet1`, жирний і закріплений заголовок; у документні формати перший рядок стає заголовками стовпців, порожні назви → `Column N`.
- XLSX → CSV/TSV: лише перший аркуш із попередженням про інші; значення форматуються invariant-культурою; формули без кешу стають порожніми (не нулем). XLSX → документні формати: по секції на аркуш (заголовок + таблиця). XLSX → XLSX копіює модель книги.
- DOCX → інші: `WordDocumentReader.Import` бере заголовки/фрагменти/прості таблиці; форматування спрощується (без зображень, колонтитулів, SDT-контролів), попередження вказують пропущений вміст. Це **не** попіксельне чи повноточне відтворення Word.
- PDF — лише вивід. PDF → DOCX/XLSX чи реконструкція з PDF не обіцяється; читання PDF у 1.0.0 відсутнє.
- Однаковий повний шлях джерела й призначення відхиляється; джерело ніколи не перезаписується. Помилки вводу-виводу повертаються як `Success=false` з `Error`; `OperationCanceledException` пробрасується. Запис атомарний; невдала конвертація не замінює частково ціль.

Адаптерів зовнішніх рушіїв (LibreOffice/Chromium) у 1.0.0 немає; `RequiredExternalEngine` — null для всіх вбудованих пар.
