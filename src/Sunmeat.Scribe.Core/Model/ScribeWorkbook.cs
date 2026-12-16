using System.Globalization;
using System.Text;

namespace Sunmeat.Scribe;

/// <summary>1-based worksheet cell address.</summary>
public readonly record struct ScribeCellAddress(int Row, int Column) : IComparable<ScribeCellAddress>
{
    /// <summary>Parses an A1-style address such as "B12".</summary>
    public static ScribeCellAddress Parse(string address)
    {
        if (!TryParse(address, out var result))
        {
            throw new FormatException($"'{address}' is not a valid A1-style cell address.");
        }

        return result;
    }

    /// <summary>Attempts to parse an A1-style address.</summary>
    public static bool TryParse(string? address, out ScribeCellAddress result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(address))
        {
            return false;
        }

        var text = address.Trim().Replace("$", string.Empty, StringComparison.Ordinal);
        var i = 0;
        while (i < text.Length && char.IsAsciiLetter(text[i]))
        {
            i++;
        }

        if (i == 0 || i == text.Length || i > 3)
        {
            return false;
        }

        var column = 0;
        for (var j = 0; j < i; j++)
        {
            column = (column * 26) + (char.ToUpperInvariant(text[j]) - 'A' + 1);
        }

        if (!int.TryParse(text[i..], NumberStyles.None, CultureInfo.InvariantCulture, out var row) || row < 1)
        {
            return false;
        }

        if (column > 16384 || row > 1_048_576)
        {
            return false;
        }

        result = new ScribeCellAddress(row, column);
        return true;
    }

    /// <summary>Converts a 1-based column index to letters.</summary>
    public static string ColumnName(int column)
    {
        if (column is < 1 or > 16384)
        {
            throw new ArgumentOutOfRangeException(nameof(column), "Excel columns are numbered 1 through 16384 (A through XFD).");
        }

        var builder = new StringBuilder();
        var value = column;
        while (value > 0)
        {
            value--;
            builder.Insert(0, (char)('A' + (value % 26)));
            value /= 26;
        }

        return builder.ToString();
    }

    /// <summary>Returns the A1-style address.</summary>
    public override string ToString() => ColumnName(Column) + Row.ToString(CultureInfo.InvariantCulture);

    public int CompareTo(ScribeCellAddress other)
    {
        var rowComparison = Row.CompareTo(other.Row);
        return rowComparison != 0 ? rowComparison : Column.CompareTo(other.Column);
    }
}

/// <summary>Inclusive rectangular range of worksheet cells.</summary>
public readonly record struct ScribeCellRange(int FromRow, int FromColumn, int ToRow, int ToColumn)
{
    public int RowCount => ToRow - FromRow + 1;

    public int ColumnCount => ToColumn - FromColumn + 1;

    public ScribeCellAddress Start => new(FromRow, FromColumn);

    public ScribeCellAddress End => new(ToRow, ToColumn);

    public static ScribeCellRange Parse(string reference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        var parts = reference.Split(':', StringSplitOptions.TrimEntries);
        if (parts.Length is < 1 or > 2 || !ScribeCellAddress.TryParse(parts[0], out var start))
        {
            throw new FormatException($"'{reference}' is not a valid A1-style cell range.");
        }

        var end = parts.Length == 2 ? ScribeCellAddress.Parse(parts[1]) : start;
        if (end.Row < start.Row || end.Column < start.Column)
        {
            throw new FormatException($"Range '{reference}' must be written from the top-left to the bottom-right cell.");
        }

        return new ScribeCellRange(start.Row, start.Column, end.Row, end.Column);
    }

    public bool Contains(ScribeCellAddress address)
        => address.Row >= FromRow && address.Row <= ToRow && address.Column >= FromColumn && address.Column <= ToColumn;

    public IEnumerable<ScribeCellAddress> Enumerate()
    {
        for (var row = FromRow; row <= ToRow; row++)
        {
            for (var column = FromColumn; column <= ToColumn; column++)
            {
                yield return new ScribeCellAddress(row, column);
            }
        }
    }

    public override string ToString() => FromRow == ToRow && FromColumn == ToColumn
        ? new ScribeCellAddress(FromRow, FromColumn).ToString()
        : $"{new ScribeCellAddress(FromRow, FromColumn)}:{new ScribeCellAddress(ToRow, ToColumn)}";
}

public enum ScribeHorizontalAlignment
{
    General,
    Left,
    Center,
    Right,
}

/// <summary>Formatting applied to a worksheet cell. Null or false members inherit the renderer's defaults.</summary>
public sealed record ScribeCellStyle
{
    public bool Bold { get; init; }

    public bool Italic { get; init; }

    public bool Underline { get; init; }

    public string? FontFamily { get; init; }

    public double? FontSize { get; init; }

    public ScribeColor? FontColor { get; init; }

    public ScribeColor? BackgroundColor { get; init; }

    public ScribeHorizontalAlignment Alignment { get; init; } = ScribeHorizontalAlignment.General;

    public bool WrapText { get; init; }

    public string? NumberFormat { get; init; }

    public bool BorderTop { get; init; }

    public bool BorderBottom { get; init; }

    public bool BorderLeft { get; init; }

    public bool BorderRight { get; init; }

    public ScribeColor? BorderColor { get; init; }
}

/// <summary>A worksheet cell. Value is typed data; Formula is stored separately and never evaluated by Scribe.</summary>
public sealed record ScribeCell
{
    public object? Value { get; init; }

    /// <summary>An Excel formula expression without the leading equals sign.</summary>
    public string? Formula { get; init; }

    public ScribeCellStyle Style { get; init; } = new();

    public string? Hyperlink { get; init; }
}

/// <summary>Immutable worksheet model.</summary>
public sealed record ScribeWorksheet
{
    public string Name { get; init; } = "Sheet1";

    public IReadOnlyDictionary<ScribeCellAddress, ScribeCell> Cells { get; init; } = new Dictionary<ScribeCellAddress, ScribeCell>();

    public IReadOnlyList<string> MergedRanges { get; init; } = [];

    public IReadOnlyDictionary<int, double> ColumnWidths { get; init; } = new Dictionary<int, double>();

    public IReadOnlyDictionary<int, double> RowHeights { get; init; } = new Dictionary<int, double>();

    public int FrozenRows { get; init; }

    public int FrozenColumns { get; init; }

    public ScribeCellRange? AutoFilter { get; init; }

    public bool AutoFit { get; init; }

    /// <summary>Maximum used row index, or zero for an empty sheet.</summary>
    public int MaxRow => Cells.Count == 0 ? 0 : Cells.Keys.Max(address => address.Row);

    /// <summary>Maximum used column index, or zero for an empty sheet.</summary>
    public int MaxColumn => Cells.Count == 0 ? 0 : Cells.Keys.Max(address => address.Column);
}

/// <summary>Immutable workbook model with one or more worksheets.</summary>
public sealed record ScribeWorkbook
{
    public ScribeTheme Theme { get; init; } = ScribeTheme.Default;

    public ScribeMetadata Metadata { get; init; } = ScribeMetadata.Empty;

    public IReadOnlyList<ScribeWorksheet> Sheets { get; init; } = [];

    public CultureInfo Culture { get; init; } = CultureInfo.InvariantCulture;
}

/// <summary>Raw sheet cell data with mutable builder support.</summary>
internal sealed class WorksheetDraft
{
    internal WorksheetDraft(string name)
    {
        Name = name;
    }

    internal string Name { get; set; }

    internal SortedDictionary<ScribeCellAddress, ScribeCell> Cells { get; } = new();

    internal List<string> MergedRanges { get; } = [];

    internal Dictionary<int, double> ColumnWidths { get; } = new();

    internal Dictionary<int, double> RowHeights { get; } = new();

    internal int FrozenRows { get; set; }

    internal int FrozenColumns { get; set; }

    internal ScribeCellRange? AutoFilter { get; set; }

    internal bool AutoFit { get; set; }

    internal ScribeWorksheet ToWorksheet() => new()
    {
        Name = Name,
        Cells = Cells.ToDictionary(pair => pair.Key, pair => pair.Value),
        MergedRanges = MergedRanges.ToArray(),
        ColumnWidths = new Dictionary<int, double>(ColumnWidths),
        RowHeights = new Dictionary<int, double>(RowHeights),
        FrozenRows = FrozenRows,
        FrozenColumns = FrozenColumns,
        AutoFilter = AutoFilter,
        AutoFit = AutoFit,
    };
}
