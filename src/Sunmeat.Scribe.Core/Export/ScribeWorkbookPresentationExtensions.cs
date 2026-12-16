namespace Sunmeat.Scribe;

/// <summary>Export helpers for immutable workbook and presentation snapshots.</summary>
public static class ScribeWorkbookPresentationExtensions
{
    /// <summary>Exports a workbook to a stream.</summary>
    public static ScribeRenderResult Export(this ScribeWorkbook workbook, ScribeFormat format, Stream destination, ScribeRenderOptions? options = null)
        => ScribeExporter.ExportWorkbook(workbook, format, destination, options);

    /// <summary>Exports a workbook to XLSX bytes.</summary>
    public static byte[] ToXlsx(this ScribeWorkbook workbook, ScribeRenderOptions? options = null)
        => ScribeExporter.ToWorkbookBytes(workbook, ScribeFormat.Xlsx, options);

    /// <summary>Writes a workbook to an XLSX file.</summary>
    public static ScribeRenderResult Save(this ScribeWorkbook workbook, string path)
        => ScribeExporter.SaveWorkbook(workbook, path);

    /// <summary>Exports a presentation to a stream.</summary>
    public static ScribeRenderResult Export(this ScribePresentation presentation, ScribeFormat format, Stream destination, ScribeRenderOptions? options = null)
        => ScribeExporter.ExportPresentation(presentation, format, destination, options);

    /// <summary>Exports a presentation to PPTX bytes.</summary>
    public static byte[] ToBytes(this ScribePresentation presentation, ScribeFormat format, ScribeRenderOptions? options = null)
        => ScribeExporter.ToPresentationBytes(presentation, format, options);

    /// <summary>Writes a presentation to a PPTX file.</summary>
    public static ScribeRenderResult Save(this ScribePresentation presentation, string path)
        => ScribeExporter.SavePresentation(presentation, path);
}
