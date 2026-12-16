using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Sunmeat.Scribe;

/// <summary>Fluent workbook builder. The renderer for XLSX is supplied by the Sunmeat.Scribe.Excel package.</summary>
public sealed class ExcelBuilder
{
    private readonly List<(WorksheetDraft Draft, SheetBuilder Builder)> _sheets = [];
    private ScribeTheme _theme = ScribeTheme.Default;
    private ScribeMetadata _metadata = ScribeMetadata.Empty;
    private CultureInfo _culture = CultureInfo.InvariantCulture;
    private readonly ScribeWorkbook? _loaded;

    /// <summary>Creates an empty workbook builder.</summary>
    public ExcelBuilder()
    {
    }

    internal ExcelBuilder(ScribeWorkbook loaded)
    {
        _loaded = loaded;
        _theme = loaded.Theme;
        _metadata = loaded.Metadata;
        _culture = loaded.Culture;
        foreach (var sheet in loaded.Sheets)
        {
            AddLoaded(sheet);
        }
    }

    /// <summary>The workbook was created by reading an existing file.</summary>
    public bool IsLoaded => _loaded is not null;

    private SheetBuilder AddLoaded(ScribeWorksheet sheet)
    {
        var draft = new WorksheetDraft(sheet.Name)
        {
            FrozenRows = sheet.FrozenRows,
            FrozenColumns = sheet.FrozenColumns,
            AutoFilter = sheet.AutoFilter,
            AutoFit = sheet.AutoFit,
        };
        foreach (var pair in sheet.Cells)
        {
            draft.Cells[pair.Key] = pair.Value;
        }

        foreach (var merged in sheet.MergedRanges)
        {
            draft.MergedRanges.Add(merged);
        }

        foreach (var pair in sheet.ColumnWidths)
        {
            draft.ColumnWidths[pair.Key] = pair.Value;
        }

        foreach (var pair in sheet.RowHeights)
        {
            draft.RowHeights[pair.Key] = pair.Value;
        }

        var builder = new SheetBuilder(this, draft, isLoadedSheet: true);
        _sheets.Add((draft, builder));
        return builder;
    }

    /// <summary>Gets or creates a worksheet by name.</summary>
    public SheetBuilder Sheet(string name)
    {
        SheetNameValidator.Validate(name);
        foreach (var (draft, builder) in _sheets)
        {
            if (string.Equals(draft.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return builder;
            }
        }

        if (_loaded is not null)
        {
            throw new ScribeValidationException($"Worksheet '{name}' does not exist in the opened workbook. Available sheets: {string.Join(", ", _sheets.Select(item => item.Draft.Name))}.");
        }

        var created = new WorksheetDraft(name);
        var sheetBuilder = new SheetBuilder(this, created, isLoadedSheet: false);
        _sheets.Add((created, sheetBuilder));
        return sheetBuilder;
    }

    /// <summary>Returns worksheet names currently in the builder.</summary>
    public IReadOnlyList<string> SheetNames => _sheets.Select(item => item.Draft.Name).ToArray();

    /// <summary>Applies a theme to the workbook.</summary>
    public ExcelBuilder ApplyTheme(ScribeTheme theme)
    {
        _theme = theme ?? throw new ArgumentNullException(nameof(theme));
        return this;
    }

    internal ScribeTheme Theme => _theme;

    internal CultureInfo CurrentCulture => _culture;

    /// <summary>Sets the culture used for value formatting and autofit estimates.</summary>
    public ExcelBuilder Culture(string cultureName)
    {
        _culture = ScribeRenderOptions.ResolveCulture(cultureName);
        return this;
    }

    /// <summary>Configures workbook metadata.</summary>
    public ExcelBuilder Metadata(Action<MetadataBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new MetadataBuilder(_metadata);
        configure(builder);
        _metadata = builder.Build();
        return this;
    }

    /// <summary>Materializes an immutable workbook snapshot.</summary>
    public ScribeWorkbook Build()
    {
        if (_sheets.Count == 0)
        {
            throw new ScribeValidationException("A workbook needs at least one worksheet.");
        }

        if (_sheets.Count > 255)
        {
            throw new ScribeValidationException("A workbook cannot contain more than 255 worksheets in this release.");
        }

        var sheets = _sheets.Select(item => item.Builder.BuildWorksheet()).ToArray();
        return new ScribeWorkbook { Theme = _theme, Metadata = _metadata, Sheets = sheets, Culture = _culture };
    }

    /// <summary>Saves the workbook to an XLSX file.</summary>
    public ScribeRenderResult Save(string path) => ScribeExporter.SaveWorkbook(Build(), path);

    /// <summary>Saves the workbook asynchronously to an XLSX file.</summary>
    public Task<ScribeRenderResult> SaveAsync(string path, CancellationToken cancellationToken = default)
        => ScribeExporter.SaveWorkbookAsync(Build(), path, cancellationToken: cancellationToken);

    /// <summary>Exports the workbook to a stream.</summary>
    public ScribeRenderResult Export(Stream destination, ScribeRenderOptions? options = null) => ScribeExporter.ExportWorkbook(Build(), ScribeFormat.Xlsx, destination, options);

    /// <summary>Exports the workbook to bytes.</summary>
    public byte[] ToBytes(ScribeRenderOptions? options = null) => ScribeExporter.ToWorkbookBytes(Build(), ScribeFormat.Xlsx, options);

    internal IReadOnlyList<(WorksheetDraft Draft, SheetBuilder Builder)> SheetsInternal => _sheets;
}

/// <summary>Validation of Excel worksheet names and limits.</summary>
public static class SheetNameValidator
{
    /// <summary>Validates a worksheet name against Excel XLSX naming rules.</summary>
    public static void Validate(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            throw new ScribeValidationException("A worksheet name cannot be empty.");
        }

        if (name.Length > 31)
        {
            throw new ScribeValidationException($"Worksheet name '{name}' is longer than the 31-character Excel limit.");
        }

        if (name.IndexOfAny([':', '\\', '/', '?', '*', '[', ']']) >= 0)
        {
            throw new ScribeValidationException($"Worksheet name '{name}' contains a character that Excel does not allow: : \\ / ? * [ ]");
        }

        if (name.StartsWith('\'') || name.EndsWith('\''))
        {
            throw new ScribeValidationException("A worksheet name cannot start or end with an apostrophe.");
        }

        if (name.Contains('\r') || name.Contains('\n'))
        {
            throw new ScribeValidationException("A worksheet name cannot contain line breaks.");
        }
    }
}

/// <summary>Fluent worksheet builder with cell, range, table and import operations.</summary>
public sealed class SheetBuilder
{
    private readonly ExcelBuilder _owner;
    private readonly WorksheetDraft _draft;
    private readonly List<(int Row, ScribeCellRange Range)> _headerBands = [];
    private int? _headerRow;
    private ScribeCellRange? _firstTableRange;
    private int? _lastTouchedRow;
    private int? _lastTouchedColumn;

    internal SheetBuilder(ExcelBuilder owner, WorksheetDraft draft, bool isLoadedSheet)
    {
        _owner = owner;
        _draft = draft;
        IsLoadedSheet = isLoadedSheet;
        if (isLoadedSheet)
        {
            _lastTouchedRow = draft.Cells.Count == 0 ? null : draft.Cells.Keys.Max(address => address.Row);
            _lastTouchedColumn = draft.Cells.Count == 0 ? null : draft.Cells.Keys.Max(address => address.Column);
        }
    }

    internal bool IsLoadedSheet { get; }

    /// <summary>Worksheet name.</summary>
    public string Name => _draft.Name;

    /// <summary>Returns a builder for one cell. Missing cells are created with default style.</summary>
    public CellBuilder Cell(string address) => Cell(ScribeCellAddress.Parse(address));

    /// <summary>Returns a builder for one cell by 1-based row and column.</summary>
    public CellBuilder Cell(int row, int column) => Cell(new ScribeCellAddress(row, column));

    /// <summary>Returns a builder for one cell by address.</summary>
    public CellBuilder Cell(ScribeCellAddress address)
    {
        if (address.Row is < 1 or > 1_048_576 || address.Column is < 1 or > 16384)
        {
            throw new ScribeValidationException($"Cell address {address} is outside Excel limits (1,048,576 rows × 16,384 columns).");
        }

        return new CellBuilder(this, _draft, address);
    }

    /// <summary>Returns a builder for a cell range such as A1:D1.</summary>
    public RangeBuilder Range(string reference) => new(this, _draft, ScribeCellRange.Parse(reference));

    /// <summary>Sets the cell where the next table starts. Defaults to the first free row.</summary>
    public SheetBuilder StartAt(string address)
    {
        var parsed = ScribeCellAddress.Parse(address);
        _lastTouchedRow = parsed.Row - 2;
        _lastTouchedColumn = parsed.Column - 2;
        return this;
    }

    /// <summary>Writes a typed collection as a table with a bold themed header row and preserved data types.</summary>
    public SheetBuilder Table<T>(IEnumerable<T> rows, Action<TableBuilder<T>>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var builder = new TableBuilder<T>(rows);
        configure?.Invoke(builder);
        var materialized = builder.ToMaterializedTable(_owner.CurrentCulture);
        WriteTable(materialized);
        return this;
    }

    /// <summary>Writes a DataTable as a worksheet table.</summary>
    public SheetBuilder Table(System.Data.DataTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        var startRow = _lastTouchedRow is null ? 1 : _lastTouchedRow.Value + 2;
        var startColumn = 1;
        var headerRange = new ScribeCellRange(startRow, startColumn, startRow, startColumn + table.Columns.Count - 1);
        for (var column = 0; column < table.Columns.Count; column++)
        {
            SetCellValue(new ScribeCellAddress(startRow, startColumn + column), table.Columns[column].ColumnName, null);
        }

        _headerRow ??= startRow;
        _headerBands.Add((startRow, headerRange));
        var rowIndex = startRow + 1;
        foreach (System.Data.DataRow row in table.Rows)
        {
            EnsureRowLimit(rowIndex);
            for (var column = 0; column < table.Columns.Count; column++)
            {
                var value = row[column] is DBNull ? null : row[column];
                SetCellValue(new ScribeCellAddress(rowIndex, startColumn + column), value, null);
            }

            rowIndex++;
        }

        var finalRow = Math.Max(startRow, rowIndex - 1);
        var range = new ScribeCellRange(startRow, startColumn, finalRow, startColumn + table.Columns.Count - 1);
        _firstTableRange ??= range;
        _lastTouchedRow = finalRow;
        _lastTouchedColumn = startColumn + table.Columns.Count - 1;
        return this;
    }

    private void WriteTable(MaterializedTable materialized)
    {
        var table = materialized.Table;
        if (table.Columns.Count == 0)
        {
            return;
        }

        var startRow = _lastTouchedRow is null ? 1 : _lastTouchedRow.Value + 2;
        var startColumn = 1;
        EnsureRowLimit(startRow + Math.Max(0, table.Rows.Count));
        var headerRange = new ScribeCellRange(startRow, startColumn, startRow, startColumn + table.Columns.Count - 1);
        for (var column = 0; column < table.Columns.Count; column++)
        {
            SetCellValue(new ScribeCellAddress(startRow, startColumn + column), table.Columns[column].Header, ExcelNumberFormat.Map(table.Columns[column].Format));
        }

        _headerRow ??= startRow;
        _headerBands.Add((startRow, headerRange));
        var rowIndex = startRow + 1;
        for (var rowIndexOffset = 0; rowIndexOffset < materialized.RawValues.Length; rowIndexOffset++)
        {
            var raw = materialized.RawValues[rowIndexOffset];
            for (var column = 0; column < table.Columns.Count; column++)
            {
                var value = column < raw.Length ? raw[column] : null;
                var numberFormat = ExcelNumberFormat.Map(table.Columns[column].Format);
                SetCellValue(new ScribeCellAddress(rowIndex, startColumn + column), value, numberFormat);
            }

            rowIndex++;
        }

        var finalRow = Math.Max(startRow, rowIndex - 1);
        var range = new ScribeCellRange(startRow, startColumn, finalRow, startColumn + table.Columns.Count - 1);
        _firstTableRange ??= range;
        _lastTouchedRow = finalRow;
        _lastTouchedColumn = startColumn + table.Columns.Count - 1;
    }

    internal void SetCellValue(ScribeCellAddress address, object? value, string? numberFormat)
    {
        _draft.Cells.TryGetValue(address, out var existing);
        var style = existing?.Style ?? new ScribeCellStyle();
        if (numberFormat is not null)
        {
            style = style with { NumberFormat = numberFormat };
        }

        _draft.Cells[address] = (existing ?? new ScribeCell()) with { Value = value, Formula = null, Style = style, Hyperlink = null };
    }

    private void EnsureRowLimit(int row)
    {
        if (row > 1_048_576)
        {
            throw new ScribeValidationException("Worksheet data exceeds Excel's limit of 1,048,576 rows.");
        }
    }

    /// <summary>Freezes the header row of the first written table.</summary>
    public SheetBuilder FreezeHeader()
    {
        _draft.FrozenRows = _headerRow ?? 1;
        return this;
    }

    /// <summary>Freezes a specific number of leading rows and columns.</summary>
    public SheetBuilder Freeze(int rows = 0, int columns = 0)
    {
        if (rows is < 0 or > 1_048_576 || columns is < 0 or > 16384)
        {
            throw new ScribeValidationException("Freeze counts must be within worksheet limits.");
        }

        _draft.FrozenRows = rows;
        _draft.FrozenColumns = columns;
        return this;
    }

    /// <summary>Adds an AutoFilter across the first data table.</summary>
    public SheetBuilder AutoFilter()
    {
        _draft.AutoFilter = _firstTableRange ?? throw new InvalidOperationException("Write a table or set an explicit range before enabling AutoFilter.");
        return this;
    }

    /// <summary>Sets an explicit AutoFilter range.</summary>
    public SheetBuilder AutoFilter(string reference)
    {
        _draft.AutoFilter = ScribeCellRange.Parse(reference);
        return this;
    }

    /// <summary>Computes deterministic, bounded column widths from cell text and row heights for wrapped text.</summary>
    public SheetBuilder AutoFit()
    {
        _draft.AutoFit = true;
        var widths = new Dictionary<int, double>();
        foreach (var pair in _draft.Cells)
        {
            var text = ScribeCellText(pair.Value);
            if (text.Length == 0)
            {
                continue;
            }

            var longest = text.Split('\n').Max(line => line.Length);
            widths[pair.Key.Column] = Math.Min(60, Math.Max(widths.GetValueOrDefault(pair.Key.Column), longest + 2));
        }

        foreach (var pair in widths)
        {
            _draft.ColumnWidths[pair.Key] = Math.Max(8, pair.Value);
        }

        foreach (var pair in _draft.Cells)
        {
            if (!pair.Value.Style.WrapText || _draft.ColumnWidths.Count == 0)
            {
                continue;
            }

            var width = _draft.ColumnWidths.GetValueOrDefault(pair.Key.Column, 10);
            var text = ScribeCellText(pair.Value);
            var lines = text.Split('\n').Sum(line => Math.Max(1, (int)Math.Ceiling(line.Length / Math.Max(1, width - 1))));
            _draft.RowHeights[pair.Key.Row] = Math.Min(409, Math.Max(15, lines * 15.0));
        }

        return this;
    }

    /// <summary>Sets a specific column width in Excel character units.</summary>
    public SheetBuilder ColumnWidth(int column, double width)
    {
        if (column is < 1 or > 16384)
        {
            throw new ScribeValidationException("Column index is outside Excel limits.");
        }

        if (!double.IsFinite(width) || width <= 0 || width > 255)
        {
            throw new ScribeValidationException("Column width must be between 0 and 255 character units.");
        }

        _draft.ColumnWidths[column] = width;
        return this;
    }

    /// <summary>Sets a specific row height in points.</summary>
    public SheetBuilder RowHeight(int row, double height)
    {
        if (row is < 1 or > 1_048_576)
        {
            throw new ScribeValidationException("Row index is outside Excel limits.");
        }

        if (!double.IsFinite(height) || height <= 0 || height > 409)
        {
            throw new ScribeValidationException("Row height must be between 0 and 409 points.");
        }

        _draft.RowHeights[row] = height;
        return this;
    }

    /// <summary>Merges a range of cells.</summary>
    public SheetBuilder Merge(string reference)
    {
        var range = ScribeCellRange.Parse(reference);
        var text = range.ToString();
        if (!_draft.MergedRanges.Contains(text, StringComparer.OrdinalIgnoreCase))
        {
            _draft.MergedRanges.Add(text);
        }

        return this;
    }

    /// <summary>Applies a theme to the whole workbook, including table header bands.</summary>
    public SheetBuilder ApplyTheme(ScribeTheme theme)
    {
        _owner.ApplyTheme(theme);
        return this;
    }

    /// <summary>Returns the cell text at an A1 address, or null when the cell or value is missing.</summary>
    public string? GetText(string address)
    {
        var parsed = ScribeCellAddress.Parse(address);
        if (!_draft.Cells.TryGetValue(parsed, out var cell) || cell.Value is null)
        {
            return null;
        }

        return ScribeFormatting.FormatValue(cell.Value, null, _owner.CurrentCulture);
    }

    /// <summary>Returns a typed value at an A1 address, or null.</summary>
    public object? GetValue(string address) => _draft.Cells.TryGetValue(ScribeCellAddress.Parse(address), out var cell) ? cell.Value : null;

    /// <summary>Returns the formula at an A1 address without the equals sign, or null.</summary>
    public string? GetFormula(string address) => _draft.Cells.TryGetValue(ScribeCellAddress.Parse(address), out var cell) ? cell.Formula : null;

    /// <summary>Materializes the current worksheet snapshot.</summary>
    public ScribeWorksheet Build() => BuildWorksheet();

    internal ScribeWorksheet BuildWorksheet()
    {
        var theme = _owner.Theme;
        foreach (var (row, range) in _headerBands)
        {
            for (var column = range.FromColumn; column <= range.ToColumn; column++)
            {
                var address = new ScribeCellAddress(row, column);
                var existing = _draft.Cells.GetValueOrDefault(address) ?? new ScribeCell();
                _draft.Cells[address] = existing with
                {
                    Style = existing.Style with
                    {
                        Bold = true,
                        BackgroundColor = theme.TableHeaderBackground,
                        FontColor = theme.TableHeaderText,
                        Alignment = ScribeHorizontalAlignment.Left,
                    },
                };
            }
        }

        return _draft.ToWorksheet();
    }

    /// <summary>Imports rows from this worksheet into typed records. Requires an opened workbook.</summary>
    public ImportResult<T> Import<T>(Action<ExcelImportOptions>? configure = null)
        where T : new()
    {
        if (!IsLoadedSheet)
        {
            throw new InvalidOperationException("Import requires a workbook loaded with Excel.Open(path).");
        }

        var options = new ExcelImportOptions();
        configure?.Invoke(options);
        return ExcelImport.Import<T>(BuildWorksheet(), _owner.CurrentCulture, options);
    }

    /// <summary>Reads typed rows from this worksheet. Alias of Import.</summary>
    public ImportResult<T> Read<T>(Action<ExcelImportOptions>? configure = null)
        where T : new()
        => Import<T>(configure);

    /// <summary>Returns the text content of an entire range as a rectangular list of rows.</summary>
    public IReadOnlyList<IReadOnlyList<string?>> ReadRange(string reference)
    {
        var range = ScribeCellRange.Parse(reference);
        var result = new List<IReadOnlyList<string?>>(range.RowCount);
        for (var row = range.FromRow; row <= range.ToRow; row++)
        {
            var values = new string?[range.ColumnCount];
            for (var column = range.FromColumn; column <= range.ToColumn; column++)
            {
                values[column - range.FromColumn] = _draft.Cells.TryGetValue(new ScribeCellAddress(row, column), out var cell) && cell.Value is not null
                    ? ScribeFormatting.FormatValue(cell.Value, null, _owner.CurrentCulture)
                    : null;
            }

            result.Add(values);
        }

        return result;
    }

    /// <summary>Saves the workbook to an XLSX file.</summary>
    public ScribeRenderResult Save(string path) => _owner.Save(path);

    /// <summary>Saves the workbook asynchronously.</summary>
    public Task<ScribeRenderResult> SaveAsync(string path, CancellationToken cancellationToken = default) => _owner.SaveAsync(path, cancellationToken);

    /// <summary>Exports the workbook to a stream.</summary>
    public ScribeRenderResult Export(Stream destination, ScribeRenderOptions? options = null) => _owner.Export(destination, options);

    /// <summary>Exports the workbook to bytes.</summary>
    public byte[] ToBytes(ScribeRenderOptions? options = null) => _owner.ToBytes(options);

    private static string ScribeCellText(ScribeCell cell)
    {
        if (cell.Formula is not null)
        {
            return "=" + cell.Formula;
        }

        return cell.Value is null ? string.Empty : ScribeFormatting.FormatValue(cell.Value, null, CultureInfo.InvariantCulture);
    }
}

/// <summary>Fluent single-cell builder.</summary>
public sealed class CellBuilder
{
    private readonly SheetBuilder _sheet;
    private readonly WorksheetDraft _draft;
    private readonly ScribeCellAddress _address;

    internal CellBuilder(SheetBuilder sheet, WorksheetDraft draft, ScribeCellAddress address)
    {
        _sheet = sheet;
        _draft = draft;
        _address = address;
    }

    public ScribeCellAddress Address => _address;

    private ScribeCell Current => _draft.Cells.TryGetValue(_address, out var cell) ? cell : new ScribeCell();

    private void Store(ScribeCell cell) => _draft.Cells[_address] = cell;

    /// <summary>Assigns a typed value. Strings starting with =, +, - or @ remain text, not formulas.</summary>
    public CellBuilder SetValue(object? value)
    {
        if (value is double number && !double.IsFinite(number) || value is float single && !float.IsFinite(single))
        {
            throw new ScribeValidationException("Excel numeric cells cannot contain NaN or Infinity.");
        }

        if (value is string text && text.Length > 32767)
        {
            throw new ScribeValidationException("Cell text exceeds Excel's 32767 character limit.");
        }

        Store(Current with { Value = value, Formula = null });
        return this;
    }

    /// <summary>Stores a formula explicitly. The leading equals sign is optional and no calculation is performed.</summary>
    public CellBuilder SetFormula(string formula)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(formula);
        var expression = formula.TrimStart('=').Trim();
        ScribeFormulaGuard.Validate(expression);
        Store(Current with { Value = null, Formula = expression });
        return this;
    }

    public CellBuilder Clear()
    {
        _draft.Cells.Remove(_address);
        return this;
    }

    public CellBuilder Bold(bool bold = true) => SetStyle(style => style with { Bold = bold });

    public CellBuilder Italic(bool italic = true) => SetStyle(style => style with { Italic = italic });

    public CellBuilder Underline(bool underline = true) => SetStyle(style => style with { Underline = underline });

    public CellBuilder Background(string color) => SetStyle(style => style with { BackgroundColor = ScribeColor.Parse(color) });

    public CellBuilder TextColor(string color) => SetStyle(style => style with { FontColor = ScribeColor.Parse(color) });

    public CellBuilder FontSize(double points) => SetStyle(style => style with { FontSize = points is >= 6 and <= 96 ? points : throw new ScribeValidationException("Excel font size must be between 6 and 96 points.") });

    public CellBuilder WrapText(bool wrap = true) => SetStyle(style => style with { WrapText = wrap });

    public CellBuilder Align(ScribeHorizontalAlignment alignment) => SetStyle(style => style with { Alignment = alignment });

    public CellBuilder NumberFormat(string format) => SetStyle(style => style with { NumberFormat = format });

    public CellBuilder Border() => SetStyle(style => style with { BorderTop = true, BorderBottom = true, BorderLeft = true, BorderRight = true });

    public CellBuilder Hyperlink(string url)
    {
        ScribeLinkGuard.Validate(url);
        Store(Current with { Hyperlink = url });
        return this;
    }

    private CellBuilder SetStyle(Func<ScribeCellStyle, ScribeCellStyle> change)
    {
        var cell = Current;
        Store(cell with { Style = change(cell.Style) });
        return this;
    }

    public object? GetValue() => Current.Value;

    public string? GetFormula() => Current.Formula;

    public string? GetText() => Current.Value is null ? null : ScribeFormatting.FormatValue(Current.Value, null, CultureInfo.InvariantCulture);

    public ScribeCellStyle GetStyle() => Current.Style;
}

/// <summary>Fluent range builder applying operations to every cell in an inclusive rectangular range.</summary>
public sealed class RangeBuilder
{
    private readonly SheetBuilder _sheet;
    private readonly WorksheetDraft _draft;
    private readonly ScribeCellRange _range;

    internal RangeBuilder(SheetBuilder sheet, WorksheetDraft draft, ScribeCellRange range)
    {
        _sheet = sheet;
        _draft = draft;
        _range = range;
        if (range.RowCount * range.ColumnCount > 1_000_000)
        {
            throw new ScribeValidationException("Range operations are limited to 1,000,000 cells per call.");
        }
    }

    public ScribeCellRange Range => _range;

    /// <summary>Iterates over cell builders of this range in row-major order.</summary>
    public IEnumerable<CellBuilder> Cells
    {
        get
        {
            foreach (var address in _range.Enumerate())
            {
                yield return new CellBuilder(_sheet, _draft, address);
            }
        }
    }

    public RangeBuilder Bold(bool enabled = true) => ForEachCell(cell => cell.Bold(enabled));

    public RangeBuilder Italic(bool enabled = true) => ForEachCell(cell => cell.Italic(enabled));

    public RangeBuilder Background(string color) => ForEachCell(cell => cell.Background(color));

    public RangeBuilder TextColor(string color) => ForEachCell(cell => cell.TextColor(color));

    public RangeBuilder Align(ScribeHorizontalAlignment alignment) => ForEachCell(cell => cell.Align(alignment));

    public RangeBuilder WrapText(bool enabled = true) => ForEachCell(cell => cell.WrapText(enabled));

    public RangeBuilder NumberFormat(string format) => ForEachCell(cell => cell.NumberFormat(format));

    public RangeBuilder Border() => ForEachCell(cell => cell.Border());

    public RangeBuilder Value(object? value) => ForEachCell(cell => cell.SetValue(value));

    public RangeBuilder ForEachCell(Action<CellBuilder> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        foreach (var address in _range.Enumerate())
        {
            action(new CellBuilder(_sheet, _draft, address));
        }

        return this;
    }

    /// <summary>Merges the range into one cell.</summary>
    public RangeBuilder Merge()
    {
        _draft.MergedRanges.Add(_range.ToString());
        return this;
    }
}

/// <summary>Guards stored formulas against external workbook references and DDE-style constructs.</summary>
public static class ScribeFormulaGuard
{
    private static readonly Regex Danger = new(@"(\[|\]|\||\bDDE\b|\bWEBSERVICE\b|\bRTD\b|\bCALL\b|\bEXEC\b)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Rejects formulas that reference external workbooks or invoke external data services.</summary>
    public static void Validate(string expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            throw new ScribeValidationException("A formula cannot be empty.");
        }

        if (expression.Length > 8192)
        {
            throw new ScribeValidationException("A formula cannot exceed 8192 characters.");
        }

        if (Danger.IsMatch(expression))
        {
            throw new ScribeValidationException("External workbook references, DDE and RTD/WEBSERVICE formula constructs are not accepted.");
        }
    }
}

internal static class ExcelNumberFormat
{
    internal static string? Map(string? netFormat)
    {
        if (string.IsNullOrWhiteSpace(netFormat))
        {
            return null;
        }

        var f = netFormat.Trim();
        var match = Regex.Match(f, @"^([NnFfCcPp])(\d*)$");
        if (match.Success)
        {
            var digits = match.Groups[2].Value;
            return match.Groups[1].Value.ToUpperInvariant() switch
            {
                "N" => digits.Length == 0 ? "#,##0.00" : "#,##0." + new string('0', int.Parse(digits, CultureInfo.InvariantCulture)),
                "F" => digits.Length == 0 ? "0.00" : "0." + new string('0', int.Parse(digits, CultureInfo.InvariantCulture)),
                "C" => "#,##0.00",
                "P" => digits.Length == 0 ? "0%" : "0." + new string('0', int.Parse(digits, CultureInfo.InvariantCulture)) + "%",
                _ => f,
            };
        }

        return f.Replace("MM", "mm", StringComparison.Ordinal)
            .Replace("dd", "dd", StringComparison.Ordinal)
            .Replace("yyyy", "yyyy", StringComparison.Ordinal)
            .Replace("HH", "hh", StringComparison.Ordinal);
    }
}

/// <summary>Structured import error with 1-based row and column coordinates. Column 0 denotes a schema-level error.</summary>
public sealed record ImportError(int Row, int Column, string Message, string? Value = null);

/// <summary>Typed import outcome.</summary>
public sealed record ImportResult<T>
{
    public IReadOnlyList<T> Rows { get; init; } = [];

    public IReadOnlyList<ImportError> Errors { get; init; } = [];

    public bool Success => Errors.Count == 0;
}

/// <summary>Options for typed worksheet import.</summary>
public sealed class ExcelImportOptions
{
    internal Dictionary<Type, Func<string, object?>> Converters { get; } = new();

    /// <summary>Registers a custom converter for a property type.</summary>
    public ExcelImportOptions AddConverter<TValue>(Func<string, TValue> converter)
    {
        ArgumentNullException.ThrowIfNull(converter);
        Converters[typeof(TValue)] = value => converter(value);
        return this;
    }

    /// <summary>When true, properties that have no matching header are ignored instead of reported.</summary>
    public bool IgnoreMissingColumns { get; set; }
}

internal static class ExcelImport
{
    internal static ImportResult<T> Import<T>(ScribeWorksheet sheet, CultureInfo culture, ExcelImportOptions options)
        where T : new()
    {
        var errors = new List<ImportError>();
        var rows = new List<T>();
        if (sheet.Cells.Count == 0)
        {
            return new ImportResult<T>();
        }

        var maxRow = sheet.MaxRow;
        var maxColumn = sheet.MaxColumn;
        var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var column = 1; column <= maxColumn; column++)
        {
            var header = sheet.Cells.TryGetValue(new ScribeCellAddress(1, column), out var cell) && cell.Value is not null
                ? Convert.ToString(cell.Value, CultureInfo.InvariantCulture)?.Trim()
                : null;
            if (!string.IsNullOrEmpty(header) && !headers.ContainsKey(header))
            {
                headers[header] = column;
            }
        }

        var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanWrite && property.GetIndexParameters().Length == 0 &&
                               !property.GetCustomAttributes<ScribeIgnoreAttribute>(true).Any() &&
                               !property.GetCustomAttributes<System.ComponentModel.DataAnnotations.Schema.NotMappedAttribute>(true).Any())
            .ToArray();
        var mapping = new List<(PropertyInfo Property, int Column)>();
        foreach (var property in properties)
        {
            var headerName = property.GetCustomAttribute<ScribeColumnAttribute>()?.Header ??
                             property.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName ??
                             property.Name;
            if (headers.TryGetValue(headerName, out var column))
            {
                mapping.Add((property, column));
            }
            else if (!options.IgnoreMissingColumns)
            {
                errors.Add(new ImportError(1, 0, $"No worksheet header matches property '{property.Name}' (expected header '{headerName}')."));
            }
        }

        for (var rowIndex = 2; rowIndex <= maxRow; rowIndex++)
        {
            var any = false;
            var item = new T();
            foreach (var (property, column) in mapping)
            {
                sheet.Cells.TryGetValue(new ScribeCellAddress(rowIndex, column), out var cell);
                if (cell is null)
                {
                    continue;
                }

                any = true;
                if (cell.Formula is not null && cell.Value is null)
                {
                    errors.Add(new ImportError(rowIndex, column, $"Cell {new ScribeCellAddress(rowIndex, column)} contains formula ={cell.Formula} without a cached value; no value was guessed."));
                    continue;
                }

                if (cell.Value is null)
                {
                    continue;
                }

                try
                {
                    property.SetValue(item, ConvertValue(cell.Value, property.PropertyType, culture, options));
                }
                catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or ArgumentException)
                {
                    errors.Add(new ImportError(rowIndex, column, $"Value '{ScribeFormatting.FormatValue(cell.Value, null, culture)}' could not be converted to {property.PropertyType.Name}: {ex.Message}", Convert.ToString(cell.Value, culture)));
                }
            }

            if (any)
            {
                rows.Add(item);
            }
        }

        return new ImportResult<T> { Rows = rows, Errors = errors };
    }

    private static object? ConvertValue(object value, Type targetType, CultureInfo culture, ExcelImportOptions options)
    {
        var underlying = Nullable.GetUnderlyingType(targetType);
        var effective = underlying ?? targetType;
        if (options.Converters.TryGetValue(targetType, out var targetConverter))
        {
            return targetConverter(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
        }

        if (options.Converters.TryGetValue(effective, out var converter))
        {
            return converter(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
        }

        if (effective == typeof(string))
        {
            return value is IFormattable formattable ? formattable.ToString(null, culture) : value.ToString();
        }

        if (effective.IsInstanceOfType(value))
        {
            return value;
        }

        if (effective == typeof(bool))
        {
            var text = Convert.ToString(value, CultureInfo.InvariantCulture)?.Trim();
            if (bool.TryParse(text, out var boolean))
            {
                return boolean;
            }

            if (text is "1" or "0")
            {
                return text == "1";
            }

            throw new FormatException("Expected true/false or 1/0.");
        }

        if (effective.IsEnum)
        {
            var text = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (Enum.TryParse(effective, text, ignoreCase: true, out var enumValue))
            {
                return enumValue;
            }

            throw new FormatException($"'{text}' is not a member of {effective.Name}.");
        }

        if (effective == typeof(Guid))
        {
            return Guid.Parse(Convert.ToString(value, CultureInfo.InvariantCulture)!);
        }

        if (effective == typeof(DateOnly))
        {
            if (value is DateTime dateTimeValue)
            {
                return DateOnly.FromDateTime(dateTimeValue);
            }

            if (value is double serial)
            {
                return DateOnly.FromDateTime(DateTime.FromOADate(serial));
            }

            return DateOnly.Parse(Convert.ToString(value, culture)!, culture);
        }

        if (effective == typeof(DateTime) && value is string dateText)
        {
            if (DateTime.TryParse(dateText, culture, DateTimeStyles.RoundtripKind, out var parsed))
            {
                return parsed;
            }

            if (DateTime.TryParse(dateText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var invariant))
            {
                return invariant;
            }

            throw new FormatException($"'{dateText}' is not a valid date.");
        }

        return Convert.ChangeType(value, effective, culture);
    }
}
