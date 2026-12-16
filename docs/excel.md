# Excel spreadsheets

XLSX support is included in the single `Sunmeat.Scribe` package (internal module assembly `Sunmeat.Scribe.Excel`). It generates and reads XLSX using the Open XML SDK. Old binary `.xls` and macros are not supported.

## Building

```csharp
var workbook = Scribe.Excel();
var sheet = workbook.Sheet("Sales").StartAt("A1");
sheet.Table(sales, table => table.Column(x => x.Product).Column(x => x.Price, "Price", "N2"));
sheet.Cell("E1").SetValue("Total").Bold();
sheet.Cell("E2").SetFormula("SUM(D2:D9)");
sheet.AutoFilter();
sheet.FreezeHeader();
sheet.AutoFit();
workbook.Save("sales.xlsx");
```

`SheetBuilder` writes a typed `Table<T>` with a themed bold header row, inline strings, numbers, booleans and dates with automatic number formats. Explicit cells support `.SetValue`, `.SetFormula`, `.Bold`, `.Italic`, `.Underline`, `.Background`, `.TextColor`, `.FontSize`, `.WrapText`, `.Align`, `.NumberFormat`, `.Border`, `.Hyperlink`. Ranges (`sheet.Range("A1:D1")`) apply formatting to every cell, can be merged, iterated, and filled. Column widths are in Excel character units; row heights are in points, validated against Excel limits.

### Formula handling

- `SetFormula("=B2*C2")` or `"B2*C2"` stores the formula expression only; no cached value is written. Workbook calculation properties request full recalculation when opened in Excel.
- Scribe never evaluates formulas. There is no formula engine. A cell with a formula and no cached value imported back yields `Value = null` plus `Formula` text.
- Strings that begin with `=`, `+`, `-` or `@` are stored as `inlineStr`. `SetFormula` is the only way to create a formula.
- `ScribeFormulaGuard` rejects external workbook references `[...]`, DDE, WEBSERVICE, RTD, CALL and EXEC-like expressions.
- Workbook external links and macros are never loaded or executed by the reader.

## Reading and typed import

```csharp
var result = Scribe.Excel().Open("students.xlsx").Sheet("Students").Read<Student>();
foreach (var error in result.Errors)
{
    Console.WriteLine($"{error.Row}:{error.Column}: {error.Message}");
}
```

`ExcelDocumentReader.Read` returns `ScribeWorkbook` with cell values typed as string, decimal/double, bool, DateTime (when style format is a date format) or null, a formula expression, style (font, color, fill, borders, alignment, wrap, number format), column widths/row heights, merged ranges, frozen rows/columns and AutoFilter.

Import maps headers case-insensitively to writable public properties (attributes not required); `[ScribeColumn]`, `[DisplayName]`, `[ScribeIgnore]` and `[NotMapped]` are honored. Supported targets: string, primitives, decimal, bool (true/false/1/0), enums, Guid, DateOnly, DateTime, nullable variants. `ExcelImportOptions.AddConverter<T>(Func<string,T>)` overrides conversion and `IgnoreMissingColumns = true` suppresses missing-header errors. Default behavior reports a schema error (row 1, column 0) when a property has no header and invalid values include row/column/value information. Rows are not guessed for formula cells lacking cached results.

## Security and limits

- Sheet names: non-empty, ≤31 characters, invalid `: \ / ? * [ ]` rejected, apostrophe start/end and line breaks rejected.
- Cells: ≤1,048,576 rows ×16,384 columns; text ≤32,767 characters; NaN/Infinity rejected.
- Import cell cap 1.5 million cells per sheet; ZIP guard runs before parsing.
- Double-quote formula injection is not relevant for XLSX; inline strings prevent implicit formula creation.
- Worksheet protection and encryption are not implemented.
