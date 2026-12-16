using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Sunmeat.Scribe;

/// <summary>Structural conversion between formats supported by Scribe readers and renderers. No external engine is used.</summary>
internal static class ScribeConvert
{
    private static readonly Dictionary<ScribeFormat, ScribeFormat[]> Matrix = new()
    {
        [ScribeFormat.Markdown] = [ScribeFormat.Pdf, ScribeFormat.Docx, ScribeFormat.Html, ScribeFormat.Markdown],
        [ScribeFormat.Csv] = [ScribeFormat.Xlsx, ScribeFormat.Pdf, ScribeFormat.Docx, ScribeFormat.Html, ScribeFormat.Markdown, ScribeFormat.Csv, ScribeFormat.Tsv],
        [ScribeFormat.Tsv] = [ScribeFormat.Xlsx, ScribeFormat.Pdf, ScribeFormat.Docx, ScribeFormat.Html, ScribeFormat.Markdown, ScribeFormat.Csv, ScribeFormat.Tsv],
        [ScribeFormat.Xlsx] = [ScribeFormat.Csv, ScribeFormat.Tsv, ScribeFormat.Html, ScribeFormat.Markdown, ScribeFormat.Pdf, ScribeFormat.Docx, ScribeFormat.Xlsx],
        [ScribeFormat.Docx] = [ScribeFormat.Pdf, ScribeFormat.Html, ScribeFormat.Markdown, ScribeFormat.Docx],
    };

    internal static IReadOnlyList<ScribeConversionCapability> Capabilities { get; } = Matrix
        .SelectMany(pair => pair.Value.Select(destination => new ScribeConversionCapability
        {
            Source = pair.Key,
            Destination = destination,
            Fidelity = pair.Key is ScribeFormat.Markdown or ScribeFormat.Csv or ScribeFormat.Tsv ? "structural" : "best-effort",
        }))
        .ToArray();

    internal static bool CanConvert(ScribeFormat source, ScribeFormat destination)
        => Matrix.TryGetValue(source, out var destinations) && destinations.Contains(destination);

    internal static ScribeRenderResult WriteJsonAtomic(string json, string path)
    {
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var temp = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            File.Move(temp, fullPath, true);
            return new ScribeRenderResult(ScribeFormat.Json, [], null, new FileInfo(fullPath).Length);
        }
        catch
        {
            if (File.Exists(temp)) { File.Delete(temp); }
            throw;
        }
    }

    internal static async Task<ConversionResult> ConvertAsync(string sourcePath, string destinationPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        var stopwatch = Stopwatch.StartNew();
        var source = default(ScribeFormat);
        var destination = default(ScribeFormat);
        if (!ScribeFormats.TryGetFormat(sourcePath, out source) || !ScribeFormats.TryGetFormat(destinationPath, out destination))
        {
            return Failure(source, destination, stopwatch, "Source or destination extension is not recognized.");
        }

        if (!CanConvert(source, destination))
        {
            return Failure(source, destination, stopwatch, $"Conversion from {source} to {destination} is not implemented. Supported destinations for {source}: {(Matrix.TryGetValue(source, out var destinations) ? string.Join(", ", destinations) : "none")}.");
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!File.Exists(sourcePath))
            {
                throw new FileNotFoundException($"Source document was not found: {sourcePath}", sourcePath);
            }

            var outputFull = Path.GetFullPath(destinationPath);
            if (string.Equals(Path.GetFullPath(sourcePath), outputFull, StringComparison.OrdinalIgnoreCase))
            {
                throw new ScribeValidationException("Source and destination are the same file. Conversion will not overwrite the source document; choose a different destination path.");
            }

            var warnings = new List<ScribeWarning>();
            cancellationToken.ThrowIfCancellationRequested();
            switch (source)
            {
                case ScribeFormat.Markdown:
                    {
                        var text = await File.ReadAllTextAsync(sourcePath, cancellationToken).ConfigureAwait(false);
                        var imported = ScribeMarkdown.ImportDetailed(text);
                        warnings.AddRange(imported.Warnings);
                        var result = await SaveDocumentAtomicallyAsync(imported.Document, destinationPath, cancellationToken).ConfigureAwait(false);
    
                    warnings.AddRange(result.Warnings);
                        break;
                    }
                case ScribeFormat.Csv:
                case ScribeFormat.Tsv:
                    {
                        var delimiter = source == ScribeFormat.Tsv ? '\t' : ',';
                        var rows = CsvReader.ReadRows(sourcePath, delimiter: delimiter).Select(row => row.ToArray()).ToList();
                        if (rows.Count == 0)
                        {
    
                        throw new ScribeValidationException("The source delimited file contains no rows.");
                        }

                        var table = BuildTable(rows.Select(row => row.Select(cell => (object?)cell).ToArray()).ToList());
                        if (destination == ScribeFormat.Xlsx)
                        {
                            warnings.AddRange(await SaveDelimitedAsWorkbookAsync(table, destinationPath).ConfigureAwait(false));
                        }
                        else
                        {
                            var document = new ScribeDocumentBuilder().Table(table).Build();
                            var result = await SaveDocumentAtomicallyAsync(document, destinationPath, cancellationToken).ConfigureAwait(false);
                            warnings.AddRange(result.Warnings);
                        }

                        break;
                    }
                case ScribeFormat.Xlsx:
                    {
                        var workbook = ExcelDocumentReader.Read(sourcePath);
                        cancellationToken.ThrowIfCancellationRequested();
                        if (destination == ScribeFormat.Xlsx)
                        {
                            var builder = new ExcelBuilder(workbook);
    
                        await builder.SaveAsync(destinationPath, cancellationToken).ConfigureAwait(false);
                        }
                        else if (destination is ScribeFormat.Csv or ScribeFormat.Tsv)
                        {
                            if (workbook.Sheets.Count > 1)
                            {
                                warnings.Add(new ScribeWarning("SCRIBE-CONVERT-FIRST-SHEET", $"Only the first worksheet '{workbook.Sheets[0].Name}' was converted to {destination}; other sheets were skipped.", "Worksheet", "skipped"));
                            }

                            var table = WorksheetToTable(workbook.Sheets[0]);
                            var document = new ScribeDocumentBuilder().Table(table).Build();
                            var result = await SaveDocumentAtomicallyAsync(document, destinationPath, cancellationToken).ConfigureAwait(false);
                            warnings.AddRange(result.Warnings);
                        }
                        else
                        {
                            var builder = new ScribeDocumentBuilder();
                            if (!string.IsNullOrEmpty(workbook.Metadata.Title)) { builder.Title(workbook.Metadata.Title!); }
                            builder.Metadata(m => m.Author(workbook.Metadata.Author).Language(workbook.Metadata.Language));
                            foreach (var sheet in workbook.Sheets)
                            {
                                builder.Heading(sheet.Name, 1);
                                builder.Table(WorksheetToTable(sheet));
                            }

                            var result = await SaveDocumentAtomicallyAsync(builder.Build(), destinationPath, cancellationToken).ConfigureAwait(false);
                            warnings.AddRange(result.Warnings);
                        }

                        break;
                    }
                case ScribeFormat.Docx:
                    {
                        var imported = WordDocumentReader.Import(sourcePath);
                        warnings.AddRange(imported.Warnings);
                        var result = await SaveDocumentAtomicallyAsync(imported.Document, destinationPath, cancellationToken).ConfigureAwait(false);
    
                    warnings.AddRange(result.Warnings);
                        break;
                    }
                default:
                    return Failure(source, destination, stopwatch, $"No reader is available for {source}.");
            }

            stopwatch.Stop();
            return new ConversionResult
            {
                SourceFormat = source,
                DestinationFormat = destination,
                Success = true,
                Warnings = warnings,
                UnsupportedElements = warnings.Where(warning => warning.Strategy is "skipped" or "omitted").Select(warning => warning.ElementType ?? warning.Code).Distinct().ToArray(),
                FormattingLosses = warnings.Where(warning => warning.Strategy is not ("skipped" or "omitted")).Select(warning => warning.Message).ToArray(),
                Duration = stopwatch.Elapsed,
                OutputPath = Path.GetFullPath(destinationPath),
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is ScribeException or IOException or UnauthorizedAccessException or FormatException)
        {
            stopwatch.Stop();
            return Failure(source, destination, stopwatch, ex.Message);
        }
    }

    private static ConversionResult Failure(ScribeFormat source, ScribeFormat destination, Stopwatch stopwatch, string error)
    {
        stopwatch.Stop();
        return new ConversionResult
        {
            SourceFormat = source,
            DestinationFormat = destination,
            Success = false,
            Error = error,
            Duration = stopwatch.Elapsed,
            Warnings = [new ScribeWarning("SCRIBE-CONVERT-FAILED", error, "Conversion", "failed")],
        };
    }

    private static async Task<ScribeRenderResult> SaveDocumentAtomicallyAsync(ScribeDocument document, string destinationPath, CancellationToken cancellationToken)
        => await ScribeExporter.SaveAsync(document, destinationPath, cancellationToken: cancellationToken).ConfigureAwait(false);

    private static async Task<IReadOnlyList<ScribeWarning>> SaveDelimitedAsWorkbookAsync(ScribeTable table, string destinationPath)
    {
        var workbook = new ExcelBuilder();
        var sheet = workbook.Sheet("Sheet1");
        var headerRow = 1;
        for (var c = 0; c < table.Columns.Count; c++)
        {
            sheet.Cell(headerRow, c + 1).SetValue(table.Columns[c].Header).Bold();
        }

        var rowIndex = 2;
        foreach (var row in table.Rows)
        {
            for (var c = 0; c < table.Columns.Count; c++)
            {
                sheet.Cell(rowIndex, c + 1).SetValue(c < row.Cells.Count ? row.Cells[c].Text : string.Empty);
            }

            rowIndex++;
        }

        sheet.FreezeHeader().AutoFit();
        await workbook.SaveAsync(destinationPath).ConfigureAwait(false);
        return [];
    }

    private static ScribeTable BuildTable(IReadOnlyList<object?[]> rows)
    {
        var columnCount = rows.Max(row => row.Length);
        var columns = new List<ScribeTableColumn>();
        for (var c = 0; c < columnCount; c++)
        {
            var header = c < rows[0].Length ? ScribeFormatting.FormatValue(rows[0][c], null, CultureInfo.InvariantCulture) : string.Empty;
            columns.Add(new ScribeTableColumn { Header = string.IsNullOrWhiteSpace(header) ? $"Column {c + 1}" : header, Key = string.IsNullOrWhiteSpace(header) ? $"Column{c + 1}" : header });
        }

        var tableRows = rows.Skip(1).Select(row =>
        {
            var cells = new List<ScribeTableCell>();
            for (var c = 0; c < columnCount; c++)
            {
                cells.Add(new ScribeTableCell(c < row.Length ? ScribeFormatting.FormatValue(row[c], null, CultureInfo.InvariantCulture) : string.Empty));
            }

            return new ScribeTableRow { Cells = cells };
        }).ToArray();
        return new ScribeTable { Columns = columns, Rows = tableRows, ShowBorders = true };
    }

    private static ScribeTable WorksheetToTable(ScribeWorksheet sheet)
    {
        if (sheet.Cells.Count == 0)
        {
            return new ScribeTable { Columns = [new ScribeTableColumn { Header = "A" }] };
        }

        var minRow = sheet.Cells.Keys.Min(address => address.Row);
        var maxRow = sheet.MaxRow;
        var maxColumn = sheet.MaxColumn;
        var rows = new List<object?[]>();
        for (var r = minRow; r <= maxRow; r++)
        {
            var row = new object?[maxColumn];
            for (var c = 1; c <= maxColumn; c++)
            {
                if (sheet.Cells.TryGetValue(new ScribeCellAddress(r, c), out var cell))
                {
                    row[c - 1] = cell.Value;
                }
            }

            rows.Add(row);
        }

        return BuildTable(rows);
    }
}
