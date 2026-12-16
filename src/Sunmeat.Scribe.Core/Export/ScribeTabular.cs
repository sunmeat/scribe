using System.ComponentModel;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace Sunmeat.Scribe;

/// <summary>Column descriptors and typed getters for streaming tabular exports of a CLR type.</summary>
public sealed class ScribeTabularSchema
{
    internal ScribeTabularSchema(
        IReadOnlyList<ScribeTableColumn> columns,
        IReadOnlyList<Func<object, object?>> getters,
        IReadOnlyList<Type> types)
    {
        Columns = columns;
        Getters = getters;
        Types = types;
    }

    public IReadOnlyList<ScribeTableColumn> Columns { get; }

    public IReadOnlyList<Func<object, object?>> Getters { get; }

    public IReadOnlyList<Type> Types { get; }

    /// <summary>Discovers scalar public properties once and caches nothing globally.</summary>
    public static ScribeTabularSchema For<T>()
    {
        var columns = new List<ScribeTableColumn>();
        var getters = new List<Func<object, object?>>();
        var types = new List<Type>();
        foreach (var property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanRead || property.GetIndexParameters().Length != 0 ||
                property.GetCustomAttributes<ScribeIgnoreAttribute>(true).Any() ||
                property.GetCustomAttributes<System.ComponentModel.DataAnnotations.Schema.NotMappedAttribute>(true).Any())
            {
                continue;
            }

            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            if (!TableBuilder<T>.IsScalar(type))
            {
                continue;
            }

            var header = property.GetCustomAttribute<ScribeColumnAttribute>()?.Header ??
                         property.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName ??
                         TableBuilder<T>.Humanize(property.Name);
            columns.Add(new ScribeTableColumn
            {
                Header = header,
                Key = property.Name,
                Format = null,
                WidthWeight = Math.Max(0.1, header.Length),
            });
            var captured = property;
            getters.Add(item => item is null ? null : captured.GetValue(item));
            types.Add(property.PropertyType);
            if (columns.Count == 64)
            {
                break;
            }
        }

        if (columns.Count == 0)
        {
            throw new ScribeValidationException($"Type {typeof(T).Name} has no public readable scalar properties to export.");
        }

        return new ScribeTabularSchema(columns, getters, types);
    }
}

/// <summary>Typed tabular snapshot used by workbook and delimited-text exporters.</summary>
public sealed record ScribeTabularData(IReadOnlyList<ScribeTableColumn> Columns, IReadOnlyList<object?[]> Rows);

/// <summary>Helpers for converting ordinary objects into tabular data without attributes.</summary>
public static class ScribeTables
{
    /// <summary>Materializes an enumeration into typed rows using the same column discovery as tables.</summary>
    public static ScribeTabularData From<T>(IEnumerable<T> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var builder = new TableBuilder<T>(rows);
        var materialized = builder.ToMaterializedTable(System.Globalization.CultureInfo.InvariantCulture);
        return new ScribeTabularData(materialized.Table.Columns, materialized.RawValues);
    }

    /// <summary>Writes tabular rows as JSON. Nulls and original typed values are preserved.</summary>
    public static string ToJson(ScribeTabularData data, bool indented = true)
    {
        ArgumentNullException.ThrowIfNull(data);
        var objects = new List<Dictionary<string, object?>>(data.Rows.Count);
        foreach (var row in data.Rows)
        {
            var item = new Dictionary<string, object?>(StringComparer.Ordinal);
            for (var i = 0; i < data.Columns.Count; i++)
            {
                item[data.Columns[i].Key ?? data.Columns[i].Header] = i < row.Length ? row[i] : null;
            }

            objects.Add(item);
        }

        return JsonSerializer.Serialize(objects, new JsonSerializerOptions { WriteIndented = indented, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    /// <summary>Writes tabular rows as an HTML table (all values HTML-escaped).</summary>
    public static string ToHtml(ScribeTabularData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var builder = new StringBuilder("<table><thead><tr>");
        foreach (var column in data.Columns)
        {
            builder.Append("<th>").Append(System.Net.WebUtility.HtmlEncode(column.Header)).Append("</th>");
        }

        builder.Append("</tr></thead><tbody>");
        foreach (var row in data.Rows)
        {
            builder.Append("<tr>");
            for (var i = 0; i < data.Columns.Count; i++)
            {
                var value = i < row.Length ? row[i] : null;
                builder.Append("<td>")
                    .Append(System.Net.WebUtility.HtmlEncode(ScribeFormatting.FormatValue(value, data.Columns[i].Format, System.Globalization.CultureInfo.InvariantCulture)))
                    .Append("</td>");
            }

            builder.Append("</tr>");
        }

        return builder.Append("</tbody></table>").ToString();
    }
}
