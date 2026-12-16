using System.Globalization;
using DocumentFormat.OpenXml.Packaging;
using S = DocumentFormat.OpenXml.Spreadsheet;

namespace Sunmeat.Scribe;

/// <summary>Reads XLSX packages into the immutable Scribe workbook model without executing macros or external links.</summary>
public static class ExcelDocumentReader
{
    /// <summary>Reads a local XLSX file.</summary>
    public static ScribeWorkbook Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Read(File.ReadAllBytes(path));
    }

    /// <summary>Reads an XLSX stream with seekable content.</summary>
    public static ScribeWorkbook Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return Read(buffer.ToArray());
    }

    /// <summary>Reads XLSX bytes into a workbook model.</summary>
    public static ScribeWorkbook Read(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        using (var check = new MemoryStream(bytes, writable: false))
        {
            ScribePackageGuard.ValidateZip(check);
        }

        using var memory = new MemoryStream(bytes, writable: false);
        using var document = SpreadsheetDocument.Open(memory, false);
        var workbookPart = document.WorkbookPart ?? throw new ScribeValidationException("The package has no workbook part.");
        var sharedStrings = workbookPart.SharedStringTablePart?.SharedStringTable?.Elements<S.SharedStringItem>().Select(item => item.InnerText).ToArray() ?? [];
        var styles = ReadStyles(workbookPart);
        var sheets = new List<ScribeWorksheet>();
        foreach (var sheet in workbookPart.Workbook?.Sheets?.Elements<S.Sheet>() ?? [])
        {
            if (sheet.Id?.Value is null)
            {
                continue;
            }

            var worksheetPart = (WorksheetPart)workbookPart.GetPartById(sheet.Id.Value);
            sheets.Add(ReadWorksheet(worksheetPart, sheet.Name?.Value ?? "Sheet", sharedStrings, styles));
            if (sheets.Count >= 255)
            {
                break;
            }
        }

        var metadata = new ScribeMetadata
        {
            Title = NullIfEmpty(document.PackageProperties.Title),
            Author = NullIfEmpty(document.PackageProperties.Creator),
            Subject = NullIfEmpty(document.PackageProperties.Subject),
            Description = NullIfEmpty(document.PackageProperties.Description),
            Keywords = string.IsNullOrWhiteSpace(document.PackageProperties.Keywords) ? [] : document.PackageProperties.Keywords!.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries),
            Language = NullIfEmpty(document.PackageProperties.Language),
        };
        return new ScribeWorkbook { Sheets = sheets, Metadata = metadata, Theme = ScribeTheme.Default, Culture = CultureInfo.InvariantCulture };
    }

    private static ScribeWorksheet ReadWorksheet(WorksheetPart part, string name, string[] sharedStrings, List<ScribeCellStyle> styles)
    {
        var worksheet = part.Worksheet ?? throw new ScribeValidationException("A worksheet part has no worksheet content.");
        var cells = new SortedDictionary<ScribeCellAddress, ScribeCell>();
        const int maxCells = 1_500_000;
        foreach (var row in worksheet.Descendants<S.Row>())
        {
            foreach (var cell in row.Elements<S.Cell>())
            {
                if (cells.Count >= maxCells)
                {
                    throw new ScribeValidationException($"Worksheet '{name}' exceeds the import limit of {maxCells} cells.");
                }

                if (string.IsNullOrWhiteSpace(cell.CellReference?.Value) || !ScribeCellAddress.TryParse(cell.CellReference!.Value, out var address))
                {
                    continue;
                }

                var styleIndex = (int)(cell.StyleIndex?.Value ?? 0U);
                var style = styleIndex >= 0 && styleIndex < styles.Count ? styles[styleIndex] : new ScribeCellStyle();
                var formula = cell.CellFormula?.Text;
                object? value = null;
                var type = cell.DataType?.Value;
                if (type == S.CellValues.SharedString)
                {
                    if (int.TryParse(cell.CellValue?.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index) && index >= 0 && index < sharedStrings.Length)
                    {
                        value = sharedStrings[index];
                    }
                }
                else if (type == S.CellValues.InlineString)
                {
                    value = string.Concat(cell.InlineString?.Descendants<S.Text>().Select(text => text.Text ?? string.Empty) ?? []);
                }
                else if (type == S.CellValues.Boolean)
                {
                    value = cell.CellValue?.Text is "1" or "true";
                }
                else if (type == S.CellValues.String || type == S.CellValues.Error)
                {
                    value = cell.CellValue?.Text;
                }
                else if (cell.CellValue?.Text is { Length: > 0 } raw)
                {
                    if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                    {
                        if (IsDateFormat(style.NumberFormat))
                        {
                            try
                            {
                                value = DateTime.FromOADate(number);
                            }
                            catch (ArgumentException)
                            {
                                value = null;
                            }
                        }
                        else
                        {
                            value = decimal.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var dec) ? dec : number;
                        }
                    }
                    else
                    {
                        value = raw;
                    }
                }

                cells[address] = new ScribeCell { Value = value, Formula = formula, Style = style };
            }
        }

        foreach (var hyperlink in (worksheet.Descendants<S.Hyperlinks>().FirstOrDefault()?.Elements<S.Hyperlink>()) ?? [])
        {
            if (string.IsNullOrWhiteSpace(hyperlink.Reference?.Value) || !ScribeCellAddress.TryParse(hyperlink.Reference!.Value.Split(':')[0], out var address) || !cells.TryGetValue(address, out var cell))
            {
                continue;
            }

            string? url = null;
            if (hyperlink.Id?.Value is { } id)
            {
                var relationship = part.HyperlinkRelationships.FirstOrDefault(rel => rel.Id == id);
                url = relationship?.Uri?.ToString();
            }
            else if (hyperlink.Location?.Value is { Length: > 0 } location)
            {
                url = "#" + location;
            }

            if (url is not null && SafeLink(url))
            {
                cells[address] = cell with { Hyperlink = url };
            }
        }

        var widths = new Dictionary<int, double>();
        foreach (var column in (worksheet.Descendants<S.Columns>().FirstOrDefault()?.Elements<S.Column>()) ?? [])
        {
            if (column.Width?.Value is not { } width || column.Width.Value <= 0 || column.Width.Value > 255)
            {
                continue;
            }

            var min = (int)(column.Min?.Value ?? 1U);
            var max = (int)(column.Max?.Value ?? (uint)min);
            if (max - min > 256)
            {
                continue;
            }

            for (var c = min; c <= max; c++)
            {
                widths[c] = width;
            }
        }

        var heights = new Dictionary<int, double>();
        foreach (var row in worksheet.Descendants<S.Row>())
        {
            if (row.CustomHeight?.Value == true && row.Height?.Value is { } height && (int)(row.RowIndex?.Value ?? 0U) is var rowNumber and > 0)
            {
                heights[rowNumber] = height;
            }
        }

        var merged = (worksheet.Descendants<S.MergeCells>().FirstOrDefault()?.Elements<S.MergeCell>() ?? [])
            .Select(cell => cell.Reference?.Value)
            .Where(reference => !string.IsNullOrWhiteSpace(reference))
            .Select(reference => reference!)
            .ToArray();
        var pane = worksheet.SheetViews?.Elements<S.SheetView>().FirstOrDefault()?.Pane;
        var frozenRows = 0;
        var frozenColumns = 0;
        if (pane?.State?.Value == S.PaneStateValues.Frozen)
        {
            frozenRows = (int)(pane.VerticalSplit?.Value ?? 0);
            frozenColumns = (int)(pane.HorizontalSplit?.Value ?? 0);
        }

        ScribeCellRange? autoFilter = null;
        var autoFilterElement = worksheet.Descendants<S.AutoFilter>().FirstOrDefault();
        if (autoFilterElement?.Reference?.Value is { Length: > 0 } filterReference)
        {
            try
            {
                autoFilter = ScribeCellRange.Parse(filterReference);
            }
            catch (FormatException)
            {
                autoFilter = null;
            }
        }

        return new ScribeWorksheet
        {
            Name = name,
            Cells = cells,
            MergedRanges = merged,
            ColumnWidths = widths,
            RowHeights = heights,
            FrozenRows = frozenRows,
            FrozenColumns = frozenColumns,
            AutoFilter = autoFilter,
        };
    }

    private static List<ScribeCellStyle> ReadStyles(WorkbookPart workbookPart)
    {
        var result = new List<ScribeCellStyle>();
        var stylesheet = workbookPart.WorkbookStylesPart?.Stylesheet;
        if (stylesheet is null)
        {
            return result;
        }

        var fonts = stylesheet.Fonts?.Elements<S.Font>().ToArray() ?? [];
        var fills = stylesheet.Fills?.Elements<S.Fill>().ToArray() ?? [];
        var borders = stylesheet.Borders?.Elements<S.Border>().ToArray() ?? [];
        var customFormats = (stylesheet.NumberingFormats?.Elements<S.NumberingFormat>() ?? [])
            .Where(format => format.NumberFormatId?.Value is not null)
            .ToDictionary(format => (int)format.NumberFormatId!.Value, format => format.FormatCode?.Value);
        foreach (var format in stylesheet.CellFormats?.Elements<S.CellFormat>() ?? [])
        {
            var style = new ScribeCellStyle();
            var fontId = (int)(format.FontId?.Value ?? 0U);
            if (fontId >= 0 && fontId < fonts.Length)
            {
                var font = fonts[fontId];
                style = style with
                {
                    Bold = font.Bold is not null,
                    Italic = font.Italic is not null,
                    Underline = font.Underline is not null,
                    FontFamily = font.FontName?.Val?.Value,
                    FontSize = font.FontSize?.Val?.Value,
                    FontColor = ParseColor(font.Color?.Rgb?.Value),
                };
            }

            var fillId = (int)(format.FillId?.Value ?? 0U);
            if (fillId >= 0 && fillId < fills.Length)
            {
                var fill = fills[fillId];
                if (fill.PatternFill?.PatternType?.Value == S.PatternValues.Solid)
                {
                    style = style with { BackgroundColor = ParseColor(fill.PatternFill.ForegroundColor?.Rgb?.Value) };
                }
            }

            var borderId = (int)(format.BorderId?.Value ?? 0U);
            if (borderId >= 0 && borderId < borders.Length)
            {
                var border = borders[borderId];
                style = style with
                {
                    BorderLeft = HasBorder(border.LeftBorder),
                    BorderRight = HasBorder(border.RightBorder),
                    BorderTop = HasBorder(border.TopBorder),
                    BorderBottom = HasBorder(border.BottomBorder),
                    BorderColor = ParseColor(border.LeftBorder?.Color?.Rgb?.Value ?? border.TopBorder?.Color?.Rgb?.Value),
                };
            }

            var numFmtId = (int)(format.NumberFormatId?.Value ?? 0U);
            if (numFmtId != 0)
            {
                style = style with { NumberFormat = customFormats.TryGetValue(numFmtId, out var code) ? code : MacrosNumberFormat(numFmtId) };
            }

            var alignment = format.Alignment;
            if (alignment is not null)
            {
                style = style with
                {
                    WrapText = alignment.WrapText?.Value == true,
                    Alignment = alignment.Horizontal?.Value == S.HorizontalAlignmentValues.Left ? ScribeHorizontalAlignment.Left
                        : alignment.Horizontal?.Value == S.HorizontalAlignmentValues.Center ? ScribeHorizontalAlignment.Center
                        : alignment.Horizontal?.Value == S.HorizontalAlignmentValues.Right ? ScribeHorizontalAlignment.Right
                        : ScribeHorizontalAlignment.General,
                };
            }

            result.Add(style);
        }

        return result;
    }

    private static ScribeColor? ParseColor(string? rgb)
    {
        if (string.IsNullOrWhiteSpace(rgb))
        {
            return null;
        }

        var value = rgb.Trim();
        if (value.Length == 8 && value.StartsWith("FF", StringComparison.OrdinalIgnoreCase))
        {
            value = value[2..];
        }

        if (value.Length == 6 && ScribeColor.TryParse("#" + value, out var color))
        {
            return color;
        }

        return null;
    }

    private static bool HasBorder(S.BorderPropertiesType? border)
        => border?.Style?.Value is { } style && style != S.BorderStyleValues.None;

    private static string? MacrosNumberFormat(int id) => id switch
    {
        0 => "General",
        1 => "0",
        2 => "0.00",
        3 => "#,##0",
        4 => "#,##0.00",
        9 => "0%",
        10 => "0.00%",
        14 => "yyyy-mm-dd",
        15 => "d-mmm-yy",
        16 => "d-mmm",
        17 => "mmm-yy",
        18 => "h:mm AM/PM",
        19 => "h:mm:ss AM/PM",
        20 => "h:mm",
        21 => "h:mm:ss",
        22 => "m/d/yyyy h:mm",
        45 => "mm:ss",
        46 => "[h]:mm:ss",
        47 => "mmss.0",
        _ => null,
    };

    private static bool IsDateFormat(string? format)
    {
        if (string.IsNullOrWhiteSpace(format))
        {
            return false;
        }

        return format.Any(ch => "ymdhs".Contains(char.ToLowerInvariant(ch))) && format != "General";
    }

    private static bool SafeLink(string url)
    {
        try
        {
            ScribeLinkGuard.Validate(url);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;
}

/// <summary>Extension methods that load existing XLSX files into the fluent workbook builder.</summary>
public static class ExcelOpenExtensions
{
    /// <summary>Opens an XLSX file for reading and typed import, returning a workbook builder backed by the loaded sheets.</summary>
    public static ExcelBuilder Open(this ExcelBuilder builder, string path)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return new ExcelBuilder(ExcelDocumentReader.Read(path));
    }

    /// <summary>Opens an XLSX stream for reading and typed import.</summary>
    public static ExcelBuilder Open(this ExcelBuilder builder, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return new ExcelBuilder(ExcelDocumentReader.Read(stream));
    }
}
