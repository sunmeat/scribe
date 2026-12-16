# Excel

Підтримку XLSX включено до єдиного пакета `Sunmeat.Scribe` (внутрішня збірка модуля `Sunmeat.Scribe.Excel`). Вона генерує й читає XLSX через Open XML SDK. Старий `.xls` і макроси не підтримуються.

```csharp
var workbook = Scribe.Excel();
var sheet = workbook.Sheet("Sales");
sheet.Cell("A1").SetValue("Product");
sheet.Cell("B1").SetValue("Price");
sheet.Cell("C1").SetValue("Quantity");
sheet.Cell("D2").SetFormula("B2*C2");
sheet.Range("A1:D1").Bold().Background("#4338CA").TextColor("#FFFFFF");
sheet.AutoFilter("A1:D2");
sheet.FreezeHeader();
sheet.AutoFit();
workbook.Save("sales.xlsx");
```

`SheetBuilder` пише типізовану `Table<T>` із тематичним жирним заголовком, inline-рядками, числами, bool і датами з автоматичним числовим форматом. Клітинки: `SetValue`, `SetFormula`, `Bold`, `Italic`, `Underline`, `Background`, `TextColor`, `FontSize`, `WrapText`, `Align`, `NumberFormat`, `Border`, `Hyperlink`. Діапазони: форматування всіх клітинок, `Merge`, ітерація, заповнення. Ширини стовпців — у символах Excel, висоти рядків — у пунктах.

## Формули

`SetFormula("=B2*C2")` зберігає лише вираз; кешованого значення не записує й запитує повний перерахунок під час відкриття. Scribe не обчислює формули й не має formula engine. Формула без кешованого результату під час імпорту дає `Value = null` + `Formula`. Рядки, що починаються з `=`, `+`, `-`, `@`, зберігаються як `inlineStr`; формулу створює лише `SetFormula`. `ScribeFormulaGuard` відхиляє зовнішні посилання `[...]`, DDE, WEBSERVICE, RTD, CALL/EXEC. Зовнішні зв’язки й макроси читач не виконує.

## Читання та імпорт

```csharp
var result = Scribe.Excel().Open("students.xlsx").Sheet("Students").Read<Student>();
foreach (var error in result.Errors)
    Console.WriteLine($"{error.Row}:{error.Column}: {error.Message}");
```

`ExcelDocumentReader.Read` повертає клітинки з типами string/decimal/double/bool/DateTime (за датовим форматом) та null, формулу, стиль (шрифт, колір, заливка, межі, вирівнювання, перенос, числовий формат), ширини/висоти, об’єднання, закріплення й AutoFilter. Імпорт зіставляє заголовки без урахування регістру з властивостями; `[ScribeColumn]`, `[DisplayName]`, `[ScribeIgnore]`, `[NotMapped]` враховуються. Підтримка: string, примітиви, decimal, bool (`true/false/1/0`), enum, Guid, DateOnly, DateTime і nullable. `AddConverter<T>(Func<string,T>)` і `IgnoreMissingColumns` налаштовуються через `ExcelImportOptions`. Відсутній стовпець → schema-помилка (рядок 1, стовпець 0); недійсне значення → `ImportError` із рядком/стовпцем. Формули без кешу не вважаються нулем.

Обмеження: назва аркуша ≤31 символ, заборонені `: \\ / ? * [ ]`, апостроф на краях, переноси рядків; ≤1 048 576 рядків × 16 384 стовпці; текст ≤32 767; NaN/Infinity заборонені; імпорт до 1.5 млн клітинок на аркуш. Захист аркуша й шифрування не реалізовано.
