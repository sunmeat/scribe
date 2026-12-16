using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;

namespace Sunmeat.Scribe;

internal sealed record MaterializedTable(ScribeTable Table, object?[][] RawValues);

/// <summary>Fluent table builder over typed records. Columns are explicit or discovered from scalar public properties.</summary>
public sealed class TableBuilder<T>
{
    private const int AutomaticColumnLimit = 64;

    private sealed record ColumnDefinition(string Header, Func<T, object?> Value, string? Format, double WidthWeight, ScribeTextAlignment Alignment, string? Key);

    private readonly IEnumerable<T> _rows;
    private readonly List<ColumnDefinition> _columns = [];
    private readonly Func<T, IReadOnlyList<ScribeTableCell>>? _customCells;
    private string? _caption;
    private ScribeStyle _headerStyle = ScribeStyle.Bold;
    private bool _alternatingRows;
    private bool _borders = true;
    private bool _repeatHeader = true;
    private bool _searchable;
    private bool _sortable;
    private bool _filterable;
    private bool _paginate;
    private int _pageSize = 10;
    private string? _emptyText;

    internal TableBuilder(IEnumerable<T> rows)
    {
        _rows = rows ?? throw new ArgumentNullException(nameof(rows));
    }

    internal TableBuilder(IEnumerable<T> rows, Func<T, IReadOnlyList<ScribeTableCell>> customCells)
    {
        _rows = rows ?? throw new ArgumentNullException(nameof(rows));
        _customCells = customCells ?? throw new ArgumentNullException(nameof(customCells));
    }

    /// <summary>Adds a column selected by a strongly typed expression.</summary>
    public TableBuilder<T> Column<TValue>(Expression<Func<T, TValue>> selector, string? header = null, string? format = null)
    {
        ArgumentNullException.ThrowIfNull(selector);
        var compiled = selector.Compile();
        _columns.Add(new ColumnDefinition(
            header ?? GetHeader(selector.Body),
            row => row is null ? null : compiled(row),
            format,
            Math.Max(0.1, header?.Length ?? 10),
            ScribeTextAlignment.Left,
            GetMemberPath(selector.Body)));
        return this;
    }

    /// <summary>Adds a column using a value selector instead of an expression tree.</summary>
    public TableBuilder<T> Column(string header, Func<T, object?> selector, string? format = null)
    {
        ArgumentNullException.ThrowIfNull(selector);
        if (string.IsNullOrWhiteSpace(header))
        {
            throw new ArgumentException("A column header cannot be empty.", nameof(header));
        }

        _columns.Add(new ColumnDefinition(header, row => row is null ? null : selector(row), format, 1, ScribeTextAlignment.Left, null));
        return this;
    }

    /// <summary>Sets an explicit relative width weight for the most recently added column.</summary>
    public TableBuilder<T> Width(double weight)
    {
        if (weight <= 0 || !double.IsFinite(weight))
        {
            throw new ArgumentOutOfRangeException(nameof(weight), "Column width weights must be positive.");
        }

        if (_columns.Count == 0)
        {
            throw new InvalidOperationException("Add a column before setting its width.");
        }

        var last = _columns[^1];
        _columns[^1] = last with { WidthWeight = weight };
        return this;
    }

    /// <summary>Sets the alignment of the most recently added column.</summary>
    public TableBuilder<T> ColumnAlignment(ScribeTextAlignment alignment)
    {
        if (_columns.Count == 0)
        {
            throw new InvalidOperationException("Add a column before setting its alignment.");
        }

        var last = _columns[^1];
        _columns[^1] = last with { Alignment = alignment };
        return this;
    }

    public TableBuilder<T> Caption(string caption)
    {
        _caption = caption;
        return this;
    }

    public TableBuilder<T> HeaderStyle(ScribeStyle style)
    {
        _headerStyle = style;
        return this;
    }

    public TableBuilder<T> AlternatingRows(bool enabled = true)
    {
        _alternatingRows = enabled;
        return this;
    }

    public TableBuilder<T> ShowBorders(bool enabled = true)
    {
        _borders = enabled;
        return this;
    }

    public TableBuilder<T> HideBorders() => ShowBorders(false);

    public TableBuilder<T> RepeatHeader(bool enabled = true)
    {
        _repeatHeader = enabled;
        return this;
    }

    public TableBuilder<T> EmptyText(string text)
    {
        _emptyText = text;
        return this;
    }

    /// <summary>Enables local search, sorting, filtering and pagination in generated HTML tables.</summary>
    public TableBuilder<T> Interactive(bool enabled = true)
    {
        _searchable = enabled;
        _sortable = enabled;
        _filterable = enabled;
        _paginate = enabled;
        return this;
    }

    public TableBuilder<T> Searchable(bool enabled = true)
    {
        _searchable = enabled;
        _sortable |= enabled;
        return this;
    }

    public TableBuilder<T> Sortable(bool enabled = true)
    {
        _sortable = enabled;
        return this;
    }

    public TableBuilder<T> Filterable(bool enabled = true)
    {
        _filterable = enabled;
        return this;
    }

    public TableBuilder<T> Paginate(int pageSize = 10, bool enabled = true)
    {
        if (pageSize is < 1 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 1000.");
        }

        _pageSize = pageSize;
        _paginate = enabled;
        return this;
    }

    /// <summary>Materializes the table with the supplied culture.</summary>
    public ScribeTable ToTable(CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        var columns = _columns.Count > 0 ? _columns.ToArray() : DiscoverColumns();
        return ToTableCore(columns, culture);
    }

    internal ScribeTable ToTable(CultureInfo culture, ScribeLimits limits) => ToTableCore(_columns.Count > 0 ? _columns.ToArray() : DiscoverColumns(), culture, limits);

    internal MaterializedTable ToMaterializedTable(CultureInfo culture)
    {
        var columns = _columns.Count > 0 ? _columns.ToArray() : DiscoverColumns();
        return Materialize(columns, culture, ScribeLimits.Default);
    }

    private ScribeTable ToTableCore(ColumnDefinition[] columns, CultureInfo culture, ScribeLimits? limits = null)
        => Materialize(columns, culture, limits ?? ScribeLimits.Default).Table;

    private MaterializedTable Materialize(ColumnDefinition[] columns, CultureInfo culture, ScribeLimits limits)
    {
        if (columns.Length > limits.MaxTableColumns)
        {
            throw new ScribeValidationException($"A table exceeds the limit of {limits.MaxTableColumns} columns.");
        }

        var rows = new List<ScribeTableRow>();
        var rawRows = new List<object?[]>();
        foreach (var item in _rows)
        {
            if (rows.Count >= limits.MaxTableRows)
            {
                throw new ScribeValidationException($"A table exceeds the limit of {limits.MaxTableRows} rows.");
            }

            if (_customCells is not null)
            {
                var custom = _customCells(item);
                rows.Add(new ScribeTableRow { Cells = custom.ToArray() });
                rawRows.Add(custom.Select(cell => (object?)cell.Text).ToArray());
                continue;
            }

            var cells = new ScribeTableCell[columns.Length];
            var rawValues = new object?[columns.Length];
            for (var i = 0; i < columns.Length; i++)
            {
                var column = columns[i];
                var raw = column.Value(item);
                var text = ScribeFormatting.FormatValue(raw, column.Format, culture);
                cells[i] = new ScribeTableCell(text) { Alignment = column.Alignment };
                rawValues[i] = raw;
            }

            rows.Add(new ScribeTableRow { Cells = cells });
            rawRows.Add(rawValues);
        }

        var table = new ScribeTable
        {
            Caption = _caption,
            Columns = columns.Select(column => new ScribeTableColumn
            {
                Header = column.Header,
                Key = column.Key,
                Format = column.Format,
                Alignment = column.Alignment,
                WidthWeight = column.WidthWeight,
            }).ToArray(),
            Rows = rows,
            HeaderStyle = _headerStyle,
            AlternatingRows = _alternatingRows,
            ShowBorders = _borders,
            RepeatHeader = _repeatHeader,
            Searchable = _searchable,
            Sortable = _sortable,
            Filterable = _filterable,
            Paginate = _paginate,
            PageSize = _pageSize,
            EmptyText = _emptyText,
        };
        return new MaterializedTable(table, rawRows.ToArray());
    }

    private ColumnDefinition[] DiscoverColumns()
    {
        var discovered = new List<ColumnDefinition>();
        foreach (var property in GetProperties())
        {
            var root = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            if (!IsScalar(root))
            {
                continue;
            }

            discovered.Add(new ColumnDefinition(
                property.GetCustomAttribute<ScribeColumnAttribute>()?.Header ?? property.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName ?? Humanize(property.Name),
                row => row is null ? null : property.GetValue(row),
                null,
                1,
                ScribeTextAlignment.Left,
                property.Name));
            if (discovered.Count == AutomaticColumnLimit)
            {
                break;
            }
        }

        return discovered.ToArray();
    }

    private static IEnumerable<PropertyInfo> GetProperties()
    {
        if (typeof(T) == typeof(object))
        {
            return Array.Empty<PropertyInfo>();
        }

        return typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanRead && property.GetIndexParameters().Length == 0 &&
                               !property.GetCustomAttributes<ScribeIgnoreAttribute>(true).Any() &&
                               !property.GetCustomAttributes<NotMappedAttribute>(true).Any());
    }

    internal static bool IsScalar(Type type)
    {
        if (type.IsEnum || type == typeof(string) || type == typeof(decimal) || type == typeof(DateTime) ||
            type == typeof(DateTimeOffset) || type == typeof(DateOnly) || type == typeof(TimeOnly) ||
            type == typeof(TimeSpan) || type == typeof(Guid) || type == typeof(bool) || type == typeof(char) ||
            type == typeof(Uri))
        {
            return true;
        }

        return type.IsPrimitive;
    }

    internal static string Humanize(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        var builder = new System.Text.StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]))
            {
                builder.Append(' ');
            }

            builder.Append(i == 0 ? char.ToUpperInvariant(name[i]) : name[i]);
        }

        return builder.ToString();
    }

    private static string GetHeader(Expression body)
    {
        return body switch
        {
            MemberExpression member => Humanize(member.Member.Name),
            UnaryExpression { NodeType: ExpressionType.Convert, Operand: MemberExpression member } => Humanize(member.Member.Name),
            _ => "Value",
        };
    }

    private static string? GetMemberPath(Expression body)
    {
        var parts = new List<string>();
        while (true)
        {
            if (body is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } unary)
            {
                body = unary.Operand;
                continue;
            }

            if (body is MemberExpression member)
            {
                parts.Add(member.Member.Name);
                body = member.Expression!;
                continue;
            }

            break;
        }

        if (parts.Count == 0)
        {
            return null;
        }

        parts.Reverse();
        return string.Join('.', parts);
    }
}
