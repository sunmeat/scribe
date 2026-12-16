namespace Sunmeat.Scribe;

/// <summary>Write-once, export-many helpers for immutable Scribe documents.</summary>
public static class ScribeDocumentExtensions
{
    /// <summary>Writes the document to a file; the format is inferred from the extension.</summary>
    public static ScribeRenderResult Save(this ScribeDocument document, string path)
        => ScribeExporter.Save(document, path);

    /// <summary>Writes the document asynchronously to a file; the format is inferred from the extension.</summary>
    public static Task<ScribeRenderResult> SaveAsync(this ScribeDocument document, string path, CancellationToken cancellationToken = default)
        => ScribeExporter.SaveAsync(document, path, cancellationToken: cancellationToken);

    /// <summary>Exports the document asynchronously to a stream in the chosen format.</summary>
    public static ValueTask<ScribeRenderResult> ExportAsync(this ScribeDocument document, ScribeFormat format, Stream destination, CancellationToken cancellationToken = default, ScribeRenderOptions? options = null)
        => ScribeExporter.ExportAsync(document, format, destination, options, cancellationToken);

    /// <summary>Exports the document to bytes in the chosen format.</summary>
    public static byte[] ToBytes(this ScribeDocument document, ScribeFormat format, ScribeRenderOptions? options = null)
        => ScribeExporter.ToBytes(document, format, options);

    /// <summary>Exports the document to a UTF-8 text format string (HTML, Markdown, CSV or TSV).</summary>
    public static string ToString(this ScribeDocument document, ScribeFormat format, ScribeRenderOptions? options = null)
        => ScribeExporter.ToString(document, format, options);

    /// <summary>Exports the document to PDF bytes (requires the PDF renderer package).</summary>
    public static byte[] ToPdf(this ScribeDocument document, ScribeRenderOptions? options = null)
        => ScribeExporter.ToBytes(document, ScribeFormat.Pdf, options);

    /// <summary>Exports the document to an HTML string.</summary>
    public static string ToHtml(this ScribeDocument document, ScribeRenderOptions? options = null)
        => ScribeExporter.ToString(document, ScribeFormat.Html, options);

    /// <summary>Exports the document to a Markdown string.</summary>
    public static string ToMarkdown(this ScribeDocument document, ScribeRenderOptions? options = null)
        => ScribeExporter.ToString(document, ScribeFormat.Markdown, options);
}
