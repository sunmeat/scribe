using System.Globalization;
using System.Text;

namespace Sunmeat.Scribe;

/// <summary>Column definition of a format-neutral table.</summary>
public sealed record ScribeTableColumn
{
    public string Header { get; init; } = string.Empty;

    /// <summary>Optional source property or key; used by workbook and template features.</summary>
    public string? Key { get; init; }

    public double WidthWeight { get; init; } = 1;

    public ScribeTextAlignment Alignment { get; init; } = ScribeTextAlignment.Left;

    /// <summary>Optional standard or custom .NET format string for automatic table export.</summary>
    public string? Format { get; init; }
}

/// <summary>Character styles used by table and component builders.</summary>
[Flags]
public enum ScribeStyle
{
    None = 0,
    Bold = 1,
    Italic = 2,
    Underline = 4,
    Strikethrough = 8,
}

/// <summary>A table cell value with optional presentational overrides.</summary>
public sealed record ScribeTableCell
{
    public ScribeTableCell()
    {
    }

    public ScribeTableCell(string? text)
    {
        Text = text ?? string.Empty;
    }

    public string Text { get; init; } = string.Empty;

    public bool? Bold { get; init; }

    public bool? Italic { get; init; }

    public ScribeTextAlignment? Alignment { get; init; }

    public ScribeColor? BackgroundColor { get; init; }

    public ScribeColor? TextColor { get; init; }

    public ScribeImage? Image { get; init; }

    public static implicit operator ScribeTableCell(string? text) => new(text);
}

/// <summary>A table row.</summary>
public sealed record ScribeTableRow
{
    public IReadOnlyList<ScribeTableCell> Cells { get; init; } = [];

    public bool IsTotal { get; init; }
}

/// <summary>A data table with an optional caption, header styling and interactive HTML mode.</summary>
public sealed record ScribeTable : ScribeBlock
{
    public string? Caption { get; init; }

    public IReadOnlyList<ScribeTableColumn> Columns { get; init; } = [];

    public IReadOnlyList<ScribeTableRow> Rows { get; init; } = [];

    public ScribeStyle HeaderStyle { get; init; } = ScribeStyle.Bold;

    public bool AlternatingRows { get; init; }

    public bool ShowBorders { get; init; } = true;

    public bool RepeatHeader { get; init; } = true;

    public string? EmptyText { get; init; }

    /// <summary>When true, the HTML renderer adds local search, sorting and pagination controls.</summary>
    public bool Searchable { get; init; }

    public bool Sortable { get; init; }

    public bool Filterable { get; init; }

    public bool Paginate { get; init; }

    public int PageSize { get; init; } = 10;
}

internal static class ScribeFormatting
{
    internal static string FormatValue(object? value, string? format, CultureInfo culture)
    {
        return value switch
        {
            null => string.Empty,
            string text => text,
            DateTime date => string.IsNullOrEmpty(format) ? date.ToString("yyyy-MM-dd HH:mm", culture) : date.ToString(format, culture),
            DateOnly date => string.IsNullOrEmpty(format) ? date.ToString("yyyy-MM-dd", culture) : date.ToString(format, culture),
            DateTimeOffset date => string.IsNullOrEmpty(format) ? date.ToString("yyyy-MM-dd HH:mm zzz", culture) : date.ToString(format, culture),
            TimeOnly time => string.IsNullOrEmpty(format) ? time.ToString("HH:mm", culture) : time.ToString(format, culture),
            bool boolean => boolean ? "true" : "false",
            Enum valueEnum => valueEnum.ToString(),
            IFormattable formattable => formattable.ToString(string.IsNullOrEmpty(format) ? null : format, culture),
            _ => value.ToString() ?? string.Empty,
        };
    }

    internal static string Truncate(string value, int maxLength)
    {
        if (value.Length <= maxLength)
        {
            return value;
        }

        var builder = new StringBuilder(maxLength);
        var enumerator = StringInfo.GetTextElementEnumerator(value);
        while (enumerator.MoveNext())
        {
            var element = enumerator.GetTextElement();
            if (builder.Length + element.Length > maxLength - 1)
            {
                break;
            }

            builder.Append(element);
        }

        return builder.Append('…').ToString();
    }
}
