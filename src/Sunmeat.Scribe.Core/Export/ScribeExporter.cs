using System.Data;
using System.Globalization;
using System.Text;

namespace Sunmeat.Scribe;

/// <summary>Format-agnostic export helpers that dispatch to registered renderers.</summary>
public static class ScribeExporter
{
    /// <summary>Resolves a format from a file extension.</summary>
    public static ScribeFormat ResolveFormat(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!ScribeFormats.TryGetFormat(path, out var format))
        {
            throw new ScribeUnsupportedException(
                $"Unsupported output format for '{Path.GetFileName(path)}'. Supported extensions: {string.Join(", ", ScribeFormats.GetAvailableFormats().Select(ScribeFormats.GetExtension))}.");
        }

        return format;
    }

    /// <summary>Renders a document to a stream using the registered renderer for the format.</summary>
    public static async ValueTask<ScribeRenderResult> ExportAsync(
        ScribeDocument document,
        ScribeFormat format,
        Stream destination,
        ScribeRenderOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(destination);
        cancellationToken.ThrowIfCancellationRequested();
        options ??= ScribeRenderOptions.Default;
        ScribeDocumentValidator.Validate(document);
        var renderer = ScribeRendererRegistry.FindDocumentRenderer(format)
            ?? throw new ScribeUnsupportedException(
                $"No renderer is registered for format {format} in this process. Reference the corresponding Sunmeat.Scribe format package.");
        if (!destination.CanWrite)
        {
            throw new ArgumentException("The destination stream is not writable.", nameof(destination));
        }

        try
        {
            var result = await renderer.RenderAsync(document, destination, options, cancellationToken).ConfigureAwait(false);
            await destination.FlushAsync(cancellationToken).ConfigureAwait(false);
            return result;
        }
        catch (ScribeException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ScribeRenderException($"Rendering to {format} failed: {ex.Message}", ex);
        }
    }

    /// <summary>Renders a document synchronously to a stream.</summary>
    public static ScribeRenderResult Export(ScribeDocument document, ScribeFormat format, Stream destination, ScribeRenderOptions? options = null)
        => ExportAsync(document, format, destination, options).AsTask().GetAwaiter().GetResult();

    /// <summary>Writes a document to a file, replacing the destination atomically only after a successful render.</summary>
    public static async Task<ScribeRenderResult> SaveAsync(
        ScribeDocument document,
        string path,
        ScribeFormat? format = null,
        ScribeRenderOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var resolved = format ?? ResolveFormat(path);
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var tempPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            ScribeRenderResult result;
            await using (var file = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous))
            {
                result = await ExportAsync(document, resolved, file, options, cancellationToken).ConfigureAwait(false);
            }

            ScribeDocumentValidator.Validate(document);
            File.Move(tempPath, fullPath, overwrite: true);
            return result with { SizeBytes = new FileInfo(fullPath).Length };
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    /// <summary>Writes a document to a file, replacing the destination only after a successful render.</summary>
    public static ScribeRenderResult Save(ScribeDocument document, string path, ScribeFormat? format = null, ScribeRenderOptions? options = null)
        => SaveAsync(document, path, format, options).GetAwaiter().GetResult();

    /// <summary>Renders a document into a new byte array.</summary>
    public static byte[] ToBytes(ScribeDocument document, ScribeFormat format, ScribeRenderOptions? options = null)
    {
        using var buffer = new MemoryStream();
        Export(document, format, buffer, options);
        return buffer.ToArray();
    }

    /// <summary>Renders a document into a new byte array asynchronously.</summary>
    public static async Task<byte[]> ToBytesAsync(ScribeDocument document, ScribeFormat format, ScribeRenderOptions? options = null, CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        await ExportAsync(document, format, buffer, options, cancellationToken).ConfigureAwait(false);
        return buffer.ToArray();
    }

    /// <summary>Renders a document as UTF-8 text. Only text formats are accepted.</summary>
    public static string ToString(ScribeDocument document, ScribeFormat format, ScribeRenderOptions? options = null)
    {
        if (format is not (ScribeFormat.Html or ScribeFormat.Markdown or ScribeFormat.Csv or ScribeFormat.Tsv))
        {
            throw new ScribeUnsupportedException($"Format {format} is binary and cannot be converted to a string.");
        }

        return Encoding.UTF8.GetString(ToBytes(document, format, options));
    }

    /// <summary>Renders a workbook to a stream using the registered workbook renderer.</summary>
    public static async ValueTask<ScribeRenderResult> ExportWorkbookAsync(
        ScribeWorkbook workbook,
        ScribeFormat format,
        Stream destination,
        ScribeRenderOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workbook);
        ArgumentNullException.ThrowIfNull(destination);
        cancellationToken.ThrowIfCancellationRequested();
        options ??= ScribeRenderOptions.Default;
        if (workbook.Sheets.Count == 0)
        {
            throw new ScribeValidationException("A workbook needs at least one worksheet.");
        }

        var renderer = ScribeRendererRegistry.FindWorkbookRenderer(format)
            ?? throw new ScribeUnsupportedException($"No workbook renderer is registered for format {format} in this process.");
        try
        {
            var result = await renderer.RenderAsync(workbook, destination, options, cancellationToken).ConfigureAwait(false);
            await destination.FlushAsync(cancellationToken).ConfigureAwait(false);
            return result;
        }
        catch (ScribeException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ScribeRenderException($"Rendering workbook to {format} failed: {ex.Message}", ex);
        }
    }

    /// <summary>Renders a workbook synchronously to a stream.</summary>
    public static ScribeRenderResult ExportWorkbook(ScribeWorkbook workbook, ScribeFormat format, Stream destination, ScribeRenderOptions? options = null)
        => ExportWorkbookAsync(workbook, format, destination, options).AsTask().GetAwaiter().GetResult();

    /// <summary>Writes a workbook to a file atomically after a successful render.</summary>
    public static async Task<ScribeRenderResult> SaveWorkbookAsync(
        ScribeWorkbook workbook,
        string path,
        ScribeFormat? format = null,
        ScribeRenderOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workbook);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var resolved = format ?? ResolveFormat(path);
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var tempPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            ScribeRenderResult result;
            await using (var file = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous))
            {
                result = await ExportWorkbookAsync(workbook, resolved, file, options, cancellationToken).ConfigureAwait(false);
            }

            File.Move(tempPath, fullPath, overwrite: true);
            return result with { SizeBytes = new FileInfo(fullPath).Length };
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    /// <summary>Writes a workbook to a file.</summary>
    public static ScribeRenderResult SaveWorkbook(ScribeWorkbook workbook, string path, ScribeFormat? format = null, ScribeRenderOptions? options = null)
        => SaveWorkbookAsync(workbook, path, format, options).GetAwaiter().GetResult();

    /// <summary>Renders a workbook to bytes.</summary>
    public static byte[] ToWorkbookBytes(ScribeWorkbook workbook, ScribeFormat format = ScribeFormat.Xlsx, ScribeRenderOptions? options = null)
    {
        using var buffer = new MemoryStream();
        ExportWorkbook(workbook, format, buffer, options);
        return buffer.ToArray();
    }

    /// <summary>Renders a presentation to a stream using the registered presentation renderer.</summary>
    public static async ValueTask<ScribeRenderResult> ExportPresentationAsync(
        ScribePresentation presentation,
        ScribeFormat format,
        Stream destination,
        ScribeRenderOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        ArgumentNullException.ThrowIfNull(destination);
        cancellationToken.ThrowIfCancellationRequested();
        options ??= ScribeRenderOptions.Default;
        if (presentation.Slides.Count == 0)
        {
            throw new ScribeValidationException("A presentation needs at least one slide.");
        }

        var renderer = ScribeRendererRegistry.FindPresentationRenderer(format)
            ?? throw new ScribeUnsupportedException($"No presentation renderer is registered for format {format} in this process.");
        try
        {
            var result = await renderer.RenderAsync(presentation, destination, options, cancellationToken).ConfigureAwait(false);
            await destination.FlushAsync(cancellationToken).ConfigureAwait(false);
            return result;
        }
        catch (ScribeException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ScribeRenderException($"Rendering presentation to {format} failed: {ex.Message}", ex);
        }
    }

    /// <summary>Renders a presentation synchronously to a stream.</summary>
    public static ScribeRenderResult ExportPresentation(ScribePresentation presentation, ScribeFormat format, Stream destination, ScribeRenderOptions? options = null)
        => ExportPresentationAsync(presentation, format, destination, options).AsTask().GetAwaiter().GetResult();

    /// <summary>Writes a presentation atomically to a file after a successful render.</summary>
    public static async Task<ScribeRenderResult> SavePresentationAsync(
        ScribePresentation presentation,
        string path,
        ScribeFormat? format = null,
        ScribeRenderOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var resolved = format ?? ResolveFormat(path);
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var tempPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            ScribeRenderResult result;
            await using (var file = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous))
            {
                result = await ExportPresentationAsync(presentation, resolved, file, options, cancellationToken).ConfigureAwait(false);
            }

            File.Move(tempPath, fullPath, overwrite: true);
            return result with { SizeBytes = new FileInfo(fullPath).Length };
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    /// <summary>Writes a presentation to a file.</summary>
    public static ScribeRenderResult SavePresentation(ScribePresentation presentation, string path, ScribeFormat? format = null, ScribeRenderOptions? options = null)
        => SavePresentationAsync(presentation, path, format, options).GetAwaiter().GetResult();

    /// <summary>Renders a presentation to bytes.</summary>
    public static byte[] ToPresentationBytes(ScribePresentation presentation, ScribeFormat format = ScribeFormat.Pptx, ScribeRenderOptions? options = null)
    {
        using var buffer = new MemoryStream();
        ExportPresentation(presentation, format, buffer, options);
        return buffer.ToArray();
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Cleanup failure must not hide the original render error.
        }
        catch (UnauthorizedAccessException)
        {
            // Cleanup failure must not hide the original render error.
        }
    }
}

internal static class ScribeTableFrom
{
    internal static ScribeTable DataTable(DataTable table, CultureInfo culture)
    {
        var columns = table.Columns.Cast<DataColumn>().Select(column => new ScribeTableColumn { Header = column.ColumnName, Key = column.ColumnName }).ToArray();
        var rows = new List<ScribeTableRow>(table.Rows.Count);
        foreach (DataRow row in table.Rows)
        {
            rows.Add(new ScribeTableRow
            {
                Cells = columns.Select(column => new ScribeTableCell(ScribeFormatting.FormatValue(row[column.Key!] is DBNull ? null : row[column.Key!], null, culture))).ToArray(),
            });
        }

        return new ScribeTable { Columns = columns, Rows = rows };
    }
}
