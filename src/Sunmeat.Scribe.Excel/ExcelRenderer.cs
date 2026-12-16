using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using S = DocumentFormat.OpenXml.Spreadsheet;

namespace Sunmeat.Scribe;

internal static class ExcelPackage
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        ScribeRendererRegistry.Register(new ExcelRenderer());
    }
}

internal sealed class ExcelRenderer : IWorkbookRenderer
{
    public ScribeFormat Format => ScribeFormat.Xlsx;

    public ValueTask<ScribeRenderResult> RenderAsync(ScribeWorkbook workbook, Stream destination, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var bytes = ExcelDocumentWriter.Write(workbook, options, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        destination.Write(bytes, 0, bytes.Length);
        return ValueTask.FromResult(new ScribeRenderResult(Format, [], null, bytes.Length));
    }
}

internal sealed class ExcelDocumentWriter
{
    private readonly ScribeWorkbook _workbook;
    private readonly ScribeRenderOptions _options;
    private readonly CancellationToken _cancellationToken;
    private readonly ScribeStyleRegistry _styles;

    private ExcelDocumentWriter(ScribeWorkbook workbook, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        _workbook = workbook;
        _options = options;
        _cancellationToken = cancellationToken;
        _styles = new ScribeStyleRegistry(workbook.Theme);
    }

    internal static byte[] Write(ScribeWorkbook workbook, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        var writer = new ExcelDocumentWriter(workbook, options, cancellationToken);
        return writer.WriteWorkbook();
    }

    private byte[] WriteWorkbook()
    {
        using var memory = new MemoryStream();
        using (var package = SpreadsheetDocument.Create(memory, SpreadsheetDocumentType.Workbook))
        {
            var workbookPart = package.AddWorkbookPart();
            var sheets = new S.Sheets();
            uint sheetId = 1;
            foreach (var sheet in _workbook.Sheets)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
                worksheetPart.Worksheet = WriteWorksheet(worksheetPart, sheet);
                worksheetPart.Worksheet.Save();
                var relationshipId = workbookPart.GetIdOfPart(worksheetPart);
                sheets.AppendChild(new S.Sheet { Id = relationshipId, SheetId = sheetId++, Name = sheet.Name });
            }

            var stylesPart = workbookPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = _styles.Build();
            stylesPart.Stylesheet.Save();
            workbookPart.Workbook = new S.Workbook(sheets, new S.CalculationProperties { CalculationId = 191029, FullCalculationOnLoad = true });
            workbookPart.Workbook.Save();
            if (_options.IncludeDocumentMetadata)
            {
                ApplyMetadata(package);
            }
        }

        return memory.ToArray();
    }

    private void ApplyMetadata(SpreadsheetDocument package)
    {
        var core = package.PackageProperties;
        var metadata = _workbook.Metadata;
        if (!string.IsNullOrEmpty(metadata.Title)) { core.Title = metadata.Title; }
        if (!string.IsNullOrEmpty(metadata.Author)) { core.Creator = metadata.Author; }
        if (!string.IsNullOrEmpty(metadata.Subject)) { core.Subject = metadata.Subject; }
        if (!string.IsNullOrEmpty(metadata.Description)) { core.Description = metadata.Description; }
        if (metadata.Keywords.Count > 0) { core.Keywords = string.Join("; ", metadata.Keywords); }
        if (!string.IsNullOrEmpty(metadata.Language)) { core.Language = metadata.Language; }
        if (metadata.CreatedAt.HasValue) { core.Created = metadata.CreatedAt.Value.LocalDateTime; }
        if (metadata.ModifiedAt.HasValue) { core.Modified = metadata.ModifiedAt.Value.LocalDateTime; }
    }

    private S.Worksheet WriteWorksheet(WorksheetPart worksheetPart, ScribeWorksheet sheet)
    {
        var worksheet = new S.Worksheet();
        var maxRow = sheet.MaxRow;
        var maxColumn = sheet.MaxColumn;
        if (maxRow > 0 && maxColumn > 0)
        {
            worksheet.AppendChild(new S.SheetDimension { Reference = $"A1:{new ScribeCellAddress(maxRow, maxColumn)}" });
        }

        var sheetView = new S.SheetView { WorkbookViewId = 0U };
        if (sheet.FrozenRows > 0 || sheet.FrozenColumns > 0)
        {
            var topLeft = new ScribeCellAddress(Math.Max(1, sheet.FrozenRows + 1), Math.Max(1, sheet.FrozenColumns + 1));
            var pane = new S.Pane
            {
                HorizontalSplit = sheet.FrozenColumns,
                VerticalSplit = sheet.FrozenRows,
                TopLeftCell = topLeft.ToString(),
                ActivePane = sheet.FrozenRows > 0 && sheet.FrozenColumns > 0 ? S.PaneValues.BottomRight : sheet.FrozenRows > 0 ? S.PaneValues.BottomLeft : S.PaneValues.TopRight,
                State = S.PaneStateValues.Frozen,
            };
            sheetView.AppendChild(pane);
        }

        worksheet.AppendChild(new S.SheetViews(sheetView));
        worksheet.AppendChild(new S.SheetFormatProperties { DefaultRowHeight = 15, DefaultColumnWidth = 10 });
        if (sheet.ColumnWidths.Count > 0)
        {
            var columns = new S.Columns();
            foreach (var pair in sheet.ColumnWidths.OrderBy(pair => pair.Key))
            {
                columns.AppendChild(new S.Column { Min = (uint)pair.Key, Max = (uint)pair.Key, Width = pair.Value, CustomWidth = true });
            }

            worksheet.AppendChild(columns);
        }

        var sheetData = new S.SheetData();
        var hyperlinks = new List<(string Reference, string Url)>();
        var rows = sheet.Cells.GroupBy(pair => pair.Key.Row).OrderBy(group => group.Key);
        foreach (var rowGroup in rows)
        {
            var row = new S.Row { RowIndex = (uint)rowGroup.Key };
            if (sheet.RowHeights.TryGetValue(rowGroup.Key, out var height))
            {
                row.Height = height;
                row.CustomHeight = true;
            }

            foreach (var pair in rowGroup.OrderBy(pair => pair.Key.Column))
            {
                var cell = pair.Value;
                var style = _styles.Resolve(cell.Style, effectiveDate: cell.Value is DateTime or DateOnly or DateTimeOffset);
                var domCell = new S.Cell { CellReference = pair.Key.ToString(), StyleIndex = (uint)style };
                if (cell.Formula is not null)
                {
                    domCell.CellFormula = new S.CellFormula(cell.Formula);
                }
                else if (cell.Value is not null)
                {
                    WriteCellValue(domCell, cell.Value, pair.Key);
                }

                if (!string.IsNullOrEmpty(cell.Hyperlink))
                {
                    hyperlinks.Add((pair.Key.ToString(), cell.Hyperlink!));
                }

                row.AppendChild(domCell);
            }

            sheetData.AppendChild(row);
        }

        worksheet.AppendChild(sheetData);
        if (sheet.AutoFilter is { } autoFilter)
        {
            worksheet.AppendChild(new S.AutoFilter { Reference = autoFilter.ToString() });
        }

        if (sheet.MergedRanges.Count > 0)
        {
            var mergeCells = new S.MergeCells();
            foreach (var reference in sheet.MergedRanges)
            {
                ScribeCellRange.Parse(reference);
                mergeCells.AppendChild(new S.MergeCell { Reference = reference });
            }

            worksheet.AppendChild(mergeCells);
        }

        if (hyperlinks.Count > 0)
        {
            var links = new S.Hyperlinks();
            foreach (var (reference, url) in hyperlinks)
            {
                try
                {
                    ScribeLinkGuard.Validate(url);
                }
                catch (ArgumentException)
                {
                    continue;
                }

                if (url.StartsWith('#'))
                {
                    links.AppendChild(new S.Hyperlink { Reference = reference, Location = url[1..] });
                    continue;
                }

                var relationship = worksheetPart.AddHyperlinkRelationship(new Uri(url, UriKind.Absolute), true);
                links.AppendChild(new S.Hyperlink { Reference = reference, Id = relationship.Id });
            }

            worksheet.AppendChild(links);
        }

        worksheet.AppendChild(new S.PageMargins { Left = 0.7, Right = 0.7, Top = 0.75, Bottom = 0.75, Header = 0.3, Footer = 0.3 });
        worksheet.AppendChild(new S.PageSetup { Orientation = sheet.ColumnWidths.Count > 6 ? S.OrientationValues.Landscape : S.OrientationValues.Portrait, FitToWidth = 1U, FitToHeight = 0U });
        return worksheet;
    }

    private static void WriteCellValue(S.Cell domCell, object value, ScribeCellAddress address)
    {
        switch (value)
        {
            case null:
                return;
            case string text:
                if (text.Length > 32767)
                {
                    throw new ScribeValidationException($"Text in cell {address} exceeds Excel's 32767 character limit.");
                }

                domCell.DataType = S.CellValues.InlineString;
                domCell.InlineString = new S.InlineString(new S.Text(text) { Space = SpaceProcessingModeValues.Preserve });
                return;
            case bool boolean:
                domCell.DataType = S.CellValues.Boolean;
                domCell.CellValue = new S.CellValue(boolean ? "1" : "0");
                return;
            case byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:
                var number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                if (!double.IsFinite(number))
                {
                    throw new ScribeValidationException($"Cell {address} contains a non-finite number which Excel cannot store.");
                }

                domCell.CellValue = new S.CellValue(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
                return;
            case DateTime date:
                domCell.CellValue = new S.CellValue(date.ToOADate().ToString("R", CultureInfo.InvariantCulture));
                return;
            case DateTimeOffset offset:
                domCell.CellValue = new S.CellValue(offset.DateTime.ToOADate().ToString("R", CultureInfo.InvariantCulture));
                return;
            case DateOnly dateOnly:
                domCell.CellValue = new S.CellValue(dateOnly.ToDateTime(TimeOnly.MinValue).ToOADate().ToString("R", CultureInfo.InvariantCulture));
                return;
            case TimeOnly timeOnly:
                domCell.CellValue = new S.CellValue(timeOnly.ToTimeSpan().TotalDays.ToString("R", CultureInfo.InvariantCulture));
                return;
            case char character:
                domCell.DataType = S.CellValues.InlineString;
                domCell.InlineString = new S.InlineString(new S.Text(character.ToString()) { Space = SpaceProcessingModeValues.Preserve });
                return;
            default:
                var textValue = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
                if (textValue.Length > 32767)
                {
                    throw new ScribeValidationException($"Text in cell {address} exceeds Excel's 32767 character limit.");
                }

                domCell.DataType = S.CellValues.InlineString;
                domCell.InlineString = new S.InlineString(new S.Text(textValue) { Space = SpaceProcessingModeValues.Preserve });
                return;
        }
    }
}

internal sealed class ScribeStyleRegistry
{
    private readonly ScribeTheme _theme;
    private readonly Dictionary<string, int> _styleIndices = new(StringComparer.Ordinal);
    private readonly List<S.Font> _fonts = [];
    private readonly Dictionary<string, int> _fontIndices = new(StringComparer.Ordinal);
    private readonly List<S.Fill> _fills = [];
    private readonly Dictionary<string, int> _fillIndices = new(StringComparer.Ordinal);
    private readonly List<S.Border> _borders = [];
    private readonly Dictionary<string, int> _borderIndices = new(StringComparer.Ordinal);
    private readonly List<S.CellFormat> _cellFormats = [];
    private readonly Dictionary<string, int> _cellFormatIndices = new(StringComparer.Ordinal);
    private readonly List<S.NumberingFormat> _customFormats = [];
    private readonly Dictionary<string, int> _customFormatIndices = new(StringComparer.Ordinal);

    internal ScribeStyleRegistry(ScribeTheme theme)
    {
        _theme = theme;
        // Required default fills: none and gray125.
        _fills.Add(new S.Fill(new S.PatternFill { PatternType = S.PatternValues.None }));
        _fills.Add(new S.Fill(new S.PatternFill { PatternType = S.PatternValues.Gray125 }));
        _fillIndices["none"] = 0;
        _fills.Add(new S.Fill(new S.PatternFill { PatternType = S.PatternValues.Solid, ForegroundColor = new S.ForegroundColor { Rgb = "FFFFFFFF" }, BackgroundColor = new S.BackgroundColor { Indexed = 64U } }));
        _borders.Add(new S.Border(new S.LeftBorder(), new S.RightBorder(), new S.TopBorder(), new S.BottomBorder(), new S.DiagonalBorder()));
        _borderIndices["none"] = 0;
        _fonts.Add(new S.Font(new S.FontSize { Val = theme.BaseFontSize }, new S.Color { Rgb = "FF" + theme.TextColor.ToHex().TrimStart('#') }, new S.FontName { Val = theme.BodyFont }, new S.FontFamilyNumbering { Val = 2 }));
        _fontIndices["default"] = 0;
        _cellFormats.Add(new S.CellFormat { NumberFormatId = 0U, FontId = 0U, FillId = 0U, BorderId = 0U, FormatId = 0U });
        _cellFormatIndices["0|0|0|0|0||General|false"] = 0;
    }

    internal int Resolve(ScribeCellStyle style, bool effectiveDate)
    {
        var numberFormat = style.NumberFormat;
        if (effectiveDate && string.IsNullOrEmpty(numberFormat))
        {
            numberFormat = "yyyy-mm-dd";
        }

        return Resolve(style, numberFormat);
    }

    private int Resolve(ScribeCellStyle style, string? numberFormat)
    {
        var fontKey = string.Join('|', style.Bold, style.Italic, style.Underline, style.FontColor?.ToHex(), style.FontSize, style.FontFamily);
        if (!_fontIndices.TryGetValue(fontKey, out var fontId))
        {
            fontId = _fonts.Count;
            var font = new S.Font();
            var family = string.IsNullOrWhiteSpace(style.FontFamily) ? _theme.BodyFont : style.FontFamily!;
            if (style.Bold) { font.AppendChild(new S.Bold()); }
            if (style.Italic) { font.AppendChild(new S.Italic()); }
            if (style.Underline) { font.AppendChild(new S.Underline()); }
            if (style.FontSize.HasValue) { font.AppendChild(new S.FontSize { Val = style.FontSize.Value }); }
            font.AppendChild(new S.Color { Rgb = "FF" + (style.FontColor ?? _theme.TextColor).ToHex().TrimStart('#') });
            font.AppendChild(new S.FontName { Val = family });
            font.AppendChild(new S.FontFamilyNumbering { Val = 2 });
            _fonts.Add(font);
            _fontIndices[fontKey] = fontId;
        }

        var fillKey = style.BackgroundColor?.ToHex() ?? "none";
        if (!_fillIndices.TryGetValue(fillKey, out var fillId))
        {
            fillId = _fills.Count;
            var rgb = "FF" + style.BackgroundColor!.Value.ToHex().TrimStart('#');
            _fills.Add(new S.Fill(new S.PatternFill { PatternType = S.PatternValues.Solid, ForegroundColor = new S.ForegroundColor { Rgb = rgb }, BackgroundColor = new S.BackgroundColor { Indexed = 64U } }));
            _fillIndices[fillKey] = fillId;
        }

        var borderKey = string.Join('|', style.BorderTop, style.BorderBottom, style.BorderLeft, style.BorderRight, style.BorderColor?.ToHex());
        if (!_borderIndices.TryGetValue(borderKey, out var borderId))
        {
            borderId = _borders.Count;
            var color = "FF" + (style.BorderColor ?? _theme.BorderColor).ToHex().TrimStart('#');
            var border = new S.Border(
                style.BorderLeft ? new S.LeftBorder { Style = S.BorderStyleValues.Thin, Color = new S.Color { Rgb = color } } : new S.LeftBorder(),
                style.BorderRight ? new S.RightBorder { Style = S.BorderStyleValues.Thin, Color = new S.Color { Rgb = color } } : new S.RightBorder(),
                style.BorderTop ? new S.TopBorder { Style = S.BorderStyleValues.Thin, Color = new S.Color { Rgb = color } } : new S.TopBorder(),
                style.BorderBottom ? new S.BottomBorder { Style = S.BorderStyleValues.Thin, Color = new S.Color { Rgb = color } } : new S.BottomBorder(),
                new S.DiagonalBorder());
            _borders.Add(border);
            _borderIndices[borderKey] = borderId;
        }

        var formatId = MapNumberFormat(numberFormat);
        var alignmentKey = string.Join('|', style.Alignment, style.WrapText);
        var cellFormatKey = $"{fontId}|{fillId}|{borderId}|{formatId}|{alignmentKey}";
        if (!_cellFormatIndices.TryGetValue(cellFormatKey, out var cellFormatId))
        {
            cellFormatId = _cellFormats.Count;
            var cellFormat = new S.CellFormat { NumberFormatId = (uint)formatId, FontId = (uint)fontId, FillId = (uint)fillId, BorderId = (uint)borderId, ApplyNumberFormat = true, ApplyFont = true, ApplyFill = fillId != 0, ApplyBorder = borderId != 0, ApplyAlignment = style.Alignment != ScribeHorizontalAlignment.General || style.WrapText };
            if (style.Alignment != ScribeHorizontalAlignment.General || style.WrapText)
            {
                cellFormat.AppendChild(new S.Alignment
                {
                    Horizontal = style.Alignment switch
                    {
                        ScribeHorizontalAlignment.Left => S.HorizontalAlignmentValues.Left,
                        ScribeHorizontalAlignment.Center => S.HorizontalAlignmentValues.Center,
                        ScribeHorizontalAlignment.Right => S.HorizontalAlignmentValues.Right,
                        _ => (S.HorizontalAlignmentValues?)null,
                    },
                    WrapText = style.WrapText,
                });
            }

            _cellFormats.Add(cellFormat);
            _cellFormatIndices[cellFormatKey] = cellFormatId;
        }

        return cellFormatId;
    }

    private int MapNumberFormat(string? format)
    {
        if (string.IsNullOrWhiteSpace(format) || format == "General")
        {
            return 0;
        }

        switch (format)
        {
            case "0.00": return 2;
            case "#,##0.00": return 4;
            case "0%": return 9;
            case "0.00%": return 10;
        }

        if (!_customFormatIndices.TryGetValue(format, out var id))
        {
            id = 164 + _customFormats.Count;
            _customFormats.Add(new S.NumberingFormat { NumberFormatId = (uint)id, FormatCode = format });
            _customFormatIndices[format] = id;
        }

        return id;
    }

    internal S.Stylesheet Build()
    {
        var stylesheet = new S.Stylesheet();
        if (_customFormats.Count > 0)
        {
            var numberingFormats = new S.NumberingFormats { Count = (uint)_customFormats.Count };
            foreach (var format in _customFormats) { numberingFormats.AppendChild(format); }
            stylesheet.AppendChild(numberingFormats);
        }

        var fonts = new S.Fonts { Count = (uint)_fonts.Count };
        foreach (var font in _fonts) { fonts.AppendChild(font); }
        stylesheet.AppendChild(fonts);
        var fills = new S.Fills { Count = (uint)_fills.Count };
        foreach (var fill in _fills) { fills.AppendChild(fill); }
        stylesheet.AppendChild(fills);
        var borders = new S.Borders { Count = (uint)_borders.Count };
        foreach (var border in _borders) { borders.AppendChild(border); }
        stylesheet.AppendChild(borders);
        var cellStyleFormats = new S.CellStyleFormats { Count = 1U };
        cellStyleFormats.AppendChild(new S.CellFormat { NumberFormatId = 0U, FontId = 0U, FillId = 0U, BorderId = 0U });
        stylesheet.AppendChild(cellStyleFormats);
        var cellFormats = new S.CellFormats { Count = (uint)_cellFormats.Count };
        foreach (var format in _cellFormats) { cellFormats.AppendChild(format); }
        stylesheet.AppendChild(cellFormats);
        var cellStyles = new S.CellStyles();
        cellStyles.AppendChild(new S.CellStyle { Name = "Normal", FormatId = 0U, BuiltinId = 0U });
        stylesheet.AppendChild(cellStyles);
        stylesheet.AppendChild(new S.DifferentialFormats { Count = 0U });
        stylesheet.AppendChild(new S.TableStyles { Count = 0U, DefaultTableStyle = "TableStyleMedium2", DefaultPivotStyle = "PivotStyleLight16" });
        return stylesheet;
    }
}
