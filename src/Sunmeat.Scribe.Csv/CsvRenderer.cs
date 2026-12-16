using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Sunmeat.Scribe;

internal static class CsvPackage
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        ScribeRendererRegistry.Register(new CsvRenderer(ScribeFormat.Csv, ','));
        ScribeRendererRegistry.Register(new CsvRenderer(ScribeFormat.Tsv, '\t'));
    }
}

internal sealed class CsvRenderer : IScribeRenderer
{
    private readonly char _delimiter;

    internal CsvRenderer(ScribeFormat format, char delimiter)
    {
        Format = format;
        _delimiter = delimiter;
    }

    public ScribeFormat Format { get; }

    public ScribeFormatCapabilities Capabilities => ScribeFormats.GetCapabilities(Format);

    public async ValueTask<ScribeRenderResult> RenderAsync(ScribeDocument document, Stream destination, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        var warnings = new List<ScribeWarning>();
        var table = document.Blocks.OfType<ScribeTable>().FirstOrDefault();
        if (table is null)
        {
            throw new ScribeRenderException($"{Format} export needs at least one table block in the document.");
        }

        foreach (var block in document.Blocks)
        {
            if (!ReferenceEquals(block, table))
            {
                var warning = new ScribeWarning("SCRIBE-CSV-SKIPPED-BLOCK", $"{Format} export writes only the first table; {block.GetType().Name} was not written.", block.GetType().Name, "skipped");
                if (options.Unsupported == ScribeUnsupportedBehavior.Strict)
                {
                    throw new ScribeUnsupportedException(warning.Message, [warning]);
                }

                warnings.Add(warning);
            }
        }

        await using var writer = new StreamWriter(destination, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 16384, leaveOpen: true);
        new CsvWriter(writer, _delimiter, options.Culture, protectFormulas: false).WriteTable(table, includeHeader: true);
        await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        return new ScribeRenderResult(Format, warnings, null, destination.CanSeek ? destination.Length : null);
    }
}

internal sealed class CsvWriter
{
    private readonly TextWriter _writer;
    private readonly char _delimiter;
    private readonly CultureInfo _culture;
    private readonly bool _protectFormulas;

    internal CsvWriter(TextWriter writer, char delimiter, CultureInfo culture, bool protectFormulas)
    {
        _writer = writer;
        _delimiter = delimiter;
        _culture = culture;
        _protectFormulas = protectFormulas;
    }

    internal void WriteTable(ScribeTable table, bool includeHeader)
    {
        if (includeHeader && table.Columns.Count > 0)
        {
            WriteRow(table.Columns.Select(column => (object?)column.Header));
        }

        foreach (var row in table.Rows)
        {
            WriteRow(row.Cells.Select(cell => (object?)cell.Text));
        }
    }

    internal void WriteRow(IEnumerable<object?> values)
    {
        var first = true;
        foreach (var value in values)
        {
            if (!first)
            {
                _writer.Write(_delimiter);
            }

            first = false;
            WriteField(value);
        }

        _writer.Write("\r\n");
    }

    internal void WriteField(object? value)
    {
        string text;
        if (value is string raw)
        {
            text = _protectFormulas && raw.Length > 0 && "=+-@\t\r".Contains(raw[0], StringComparison.Ordinal)
                ? "'" + raw
                : raw;
        }
        else
        {
            text = ScribeFormatting.FormatValue(value, null, _culture);
        }

        if (text.IndexOfAny([_delimiter, '"', '\r', '\n']) >= 0 || (text.Length > 0 && (char.IsWhiteSpace(text[0]) || char.IsWhiteSpace(text[^1]))))
        {
            _writer.Write('"');
            _writer.Write(text.Replace("\"", "\"\"", StringComparison.Ordinal));
            _writer.Write('"');
        }
        else
        {
            _writer.Write(text);
        }
    }
}

/// <summary>Fluent configurator for CSV and TSV writing and reading.</summary>
public sealed class ScribeCsvBuilder
{
    private char _delimiter = ',';
    private bool _includeHeader = true;
    private Encoding _encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    private bool? _bomOverride;
    private CultureInfo _culture = CultureInfo.InvariantCulture;
    private bool _protectFormulas;

    /// <summary>Sets the field delimiter.</summary>
    public ScribeCsvBuilder Delimiter(char delimiter)
    {
        if (delimiter is '\r' or '\n' or '"')
        {
            throw new ArgumentOutOfRangeException(nameof(delimiter), "The delimiter cannot be a quote or a line break.");
        }

        _delimiter = delimiter;
        return this;
    }

    /// <summary>Enables or disables the header row.</summary>
    public ScribeCsvBuilder IncludeHeader(bool include = true)
    {
        _includeHeader = include;
        return this;
    }

    /// <summary>Sets the output encoding; default is UTF-8 without BOM.</summary>
    public ScribeCsvBuilder Encoding(Encoding encoding)
    {
        _encoding = encoding ?? throw new ArgumentNullException(nameof(encoding));
        _bomOverride = null;
        return this;
    }

    /// <summary>Includes a byte order mark for the selected encoding.</summary>
    public ScribeCsvBuilder EmitBom(bool emit = true)
    {
        _bomOverride = emit;
        return this;
    }

    /// <summary>Uses a specific culture for numbers and dates.</summary>
    public ScribeCsvBuilder Culture(string cultureName)
    {
        _culture = ScribeRenderOptions.ResolveCulture(cultureName);
        return this;
    }

    /// <summary>
    /// Enables spreadsheet formula-injection protection for text fields starting with =, +, -, @, TAB or CR.
    /// Protected text fields are prefixed with an apostrophe; original objects are not modified.
    /// </summary>
    public ScribeCsvBuilder ProtectFormulas(bool enabled = true)
    {
        _protectFormulas = enabled;
        return this;
    }

    /// <summary>Alias of ProtectFormulas for documentation terminology.</summary>
    public ScribeCsvBuilder SafeSpreadsheetMode(bool enabled = true) => ProtectFormulas(enabled);

    private StreamWriter OpenWriter(Stream destination)
    {
        var effective = _encoding is UTF8Encoding
            ? new UTF8Encoding(_bomOverride ?? _encoding.GetPreamble().Length > 0)
            : _encoding;
        return new StreamWriter(destination, effective, 16384, leaveOpen: true);
    }

    private CsvWriter CreateWriter(TextWriter writer) => new(writer, _delimiter, _culture, _protectFormulas);

    /// <summary>Streams a typed sequence to a file. Rows are written one at a time and never buffered as a collection.</summary>
    public ScribeRenderResult Write<T>(IEnumerable<T> items, string path)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var tempPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            var schema = ScribeTabularSchema.For<T>();
            using (var file = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = OpenWriter(file))
            {
                var csv = CreateWriter(writer);
                if (_includeHeader)
                {
                    csv.WriteRow(schema.Columns.Select(column => (object?)column.Header));
                }

                foreach (var item in items)
                {
                    csv.WriteRow(schema.Getters.Select(getter => getter(item!)));
                }
            }

            File.Move(tempPath, fullPath, overwrite: true);
            return new ScribeRenderResult(ScribeFormat.Csv, [], null, new FileInfo(fullPath).Length);
        }
        catch
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (IOException)
            {
            }

            throw;
        }
    }

    /// <summary>Streams a typed sequence to a file asynchronously.</summary>
    public Task<ScribeRenderResult> WriteAsync<T>(IEnumerable<T> items, string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.Run(() => Write(items, path), cancellationToken);
    }

    /// <summary>Streams an asynchronous sequence to a file without materializing it.</summary>
    public async Task<ScribeRenderResult> WriteAsync<T>(IAsyncEnumerable<T> items, string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var tempPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            var schema = ScribeTabularSchema.For<T>();
            await using (var file = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 16384, FileOptions.Asynchronous))
            await using (var writer = OpenWriter(file))
            {
                var csv = CreateWriter(writer);
                if (_includeHeader)
                {
                    await WriteRowAsync(csv, schema.Columns.Select(column => (object?)column.Header).ToArray(), writer, cancellationToken).ConfigureAwait(false);
                }

                await foreach (var item in items.WithCancellation(cancellationToken).ConfigureAwait(false))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await WriteRowAsync(csv, schema.Getters.Select(getter => getter(item!)).ToArray(), writer, cancellationToken).ConfigureAwait(false);
                }
            }

            File.Move(tempPath, fullPath, overwrite: true);
            return new ScribeRenderResult(ScribeFormat.Csv, [], null, new FileInfo(fullPath).Length);
        }
        catch
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (IOException)
            {
            }

            throw;
        }
    }

    private async Task WriteRowAsync(CsvWriter csv, object?[] values, TextWriter writer, CancellationToken cancellationToken)
    {
        var buffer = new StringWriter(CultureInfo.InvariantCulture);
        new CsvWriter(buffer, _delimiter, _culture, _protectFormulas).WriteRow(values);
        cancellationToken.ThrowIfCancellationRequested();
        await writer.WriteAsync(buffer.GetStringBuilder().ToString()).ConfigureAwait(false);
    }

    /// <summary>Writes typed objects to a stream.</summary>
    public ScribeRenderResult Write<T>(IEnumerable<T> items, Stream destination)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(destination);
        var schema = ScribeTabularSchema.For<T>();
        using var writer = OpenWriter(destination);
        var csv = CreateWriter(writer);
        if (_includeHeader)
        {
            csv.WriteRow(schema.Columns.Select(column => (object?)column.Header));
        }

        foreach (var item in items)
        {
            csv.WriteRow(schema.Getters.Select(getter => getter(item!)));
        }

        writer.Flush();
        return new ScribeRenderResult(ScribeFormat.Csv, [], null, destination.CanSeek ? destination.Length : null);
    }

    /// <summary>Serializes typed objects to a CSV string.</summary>
    public string ToCsv<T>(IEnumerable<T> items)
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        var schema = ScribeTabularSchema.For<T>();
        var csv = CreateWriter(writer);
        if (_includeHeader)
        {
            csv.WriteRow(schema.Columns.Select(column => (object?)column.Header));
        }

        foreach (var item in items)
        {
            csv.WriteRow(schema.Getters.Select(getter => getter(item!)));
        }

        return writer.ToString();
    }

    /// <summary>Parses CSV or TSV text into typed records with structured conversion errors.</summary>
    public ImportResult<T> Read<T>(TextReader reader, Action<ExcelImportOptions>? configure = null)
        where T : new()
    {
        ArgumentNullException.ThrowIfNull(reader);
        var rows = CsvReader.ReadRows(reader, _delimiter).ToList();
        return CsvReader.ToImportResult<T>(rows, _culture, configure);
    }

    /// <summary>Reads a CSV or TSV file into typed records.</summary>
    public ImportResult<T> Read<T>(string path, Action<ExcelImportOptions>? configure = null)
        where T : new()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var reader = new StreamReader(path, _encoding, detectEncodingFromByteOrderMarks: true);
        return Read<T>(reader, configure);
    }
}

/// <summary>Streaming RFC 4180 CSV reader.</summary>
public static class CsvReader
{
    /// <summary>Reads records one at a time; fields may contain delimiters, quotes and line breaks inside quotes.</summary>
    public static IEnumerable<IReadOnlyList<string>> ReadRows(TextReader reader, char delimiter = ',')
    {
        ArgumentNullException.ThrowIfNull(reader);
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var fieldStarted = false;
        var recordStarted = false;
        var line = 1;
        var recordLine = 1;
        while (true)
        {
            var read = reader.Read();
            if (read < 0)
            {
                break;
            }

            var ch = (char)read;
            if (inQuotes)
            {
                if (ch == '"')
                {
                    var next = reader.Peek();
                    if (next == '"')
                    {
                        reader.Read();
                        field.Append('"');
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    if (ch == '\n')
                    {
                        line++;
                    }

                    field.Append(ch);
                }

                continue;
            }

            if (ch == '"' && !fieldStarted)
            {
                inQuotes = true;
                fieldStarted = true;
                recordStarted = true;
                continue;
            }

            if (ch == delimiter)
            {
                row.Add(field.ToString());
                field.Clear();
                fieldStarted = false;
                recordStarted = true;
                continue;
            }

            if (ch == '\r' || ch == '\n')
            {
                if (ch == '\r' && reader.Peek() == '\n')
                {
                    reader.Read();
                }

                if (recordStarted || fieldStarted || field.Length > 0 || row.Count > 0)
                {
                    row.Add(field.ToString());
                    yield return row.ToArray();
                    row.Clear();
                    field.Clear();
                }

                fieldStarted = false;
                recordStarted = false;
                line++;
                recordLine = line;
                continue;
            }

            if (field.Length == 0 && ch != delimiter && char.IsWhiteSpace(ch) && !fieldStarted)
            {
                recordStarted = true;
            }

            field.Append(ch);
            fieldStarted = true;
            recordStarted = true;
        }

        if (inQuotes)
        {
            throw new ScribeValidationException($"CSV quoting is not closed in the record starting on line {recordLine}.");
        }

        if (recordStarted || fieldStarted || field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            yield return row.ToArray();
        }
    }

    /// <summary>Reads a local file with streaming line-by-line parsing.</summary>
    public static IEnumerable<IReadOnlyList<string>> ReadRows(string path, Encoding? encoding = null, char delimiter = ',')
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var reader = new StreamReader(path, encoding ?? new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true);
        foreach (var row in ReadRows(reader, delimiter))
        {
            yield return row;
        }
    }

    internal static ImportResult<T> ToImportResult<T>(IReadOnlyList<IReadOnlyList<string>> rows, CultureInfo culture, Action<ExcelImportOptions>? configure)
        where T : new()
    {
        var cells = new Dictionary<ScribeCellAddress, ScribeCell>();
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            for (var column = 0; column < rows[rowIndex].Count; column++)
            {
                cells[new ScribeCellAddress(rowIndex + 1, column + 1)] = new ScribeCell { Value = rows[rowIndex][column] };
            }
        }

        var options = new ExcelImportOptions();
        configure?.Invoke(options);
        return ExcelImport.Import<T>(new ScribeWorksheet { Name = "CSV", Cells = cells }, culture, options);
    }
}
