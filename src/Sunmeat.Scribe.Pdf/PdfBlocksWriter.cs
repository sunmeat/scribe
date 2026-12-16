using System.Globalization;
using System.Text;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using SkiaSharp;

namespace Sunmeat.Scribe;

internal sealed partial class PdfDocumentWriter
{
    private readonly List<Stream> _imageStreams = [];

    private XImage LoadXImage(ScribeImage image)
    {
        byte[] bytes;
        if (image.MediaType is "image/png" or "image/jpeg")
        {
            bytes = image.Data;
        }
        else
        {
            try
            {
                using var bitmap = SKBitmap.Decode(image.Data);
                if (bitmap is null)
                {
                    throw new ScribeRenderException($"The {image.MediaType} image could not be decoded for PDF embedding.");
                }

                using var skImage = SKImage.FromBitmap(bitmap);
                using var encoded = skImage.Encode(SKEncodedImageFormat.Png, 100);
                bytes = encoded.ToArray();
            }
            catch (Exception ex) when (ex is not ScribeRenderException)
            {
                throw new ScribeRenderException($"The {image.MediaType} image could not be decoded for PDF embedding: {ex.Message}", ex);
            }
        }

        var stream = new MemoryStream(bytes, writable: false);
        _imageStreams.Add(stream);
        return XImage.FromStream(stream);
    }

    private void RenderImage(ScribeImage image)
    {
        cancellationTokenCheck();
        using var ximage = LoadXImage(image);
        var pixelWidth = Math.Max(1, ximage.PixelWidth);
        var pixelHeight = Math.Max(1, ximage.PixelHeight);
        double width;
        double height;
        if (image.Width.HasValue && image.Height.HasValue)
        {
            width = image.Width.Value;
            height = image.Height.Value;
        }
        else if (image.Width.HasValue)
        {
            width = image.Width.Value;
            height = width * pixelHeight / pixelWidth;
        }
        else if (image.Height.HasValue)
        {
            height = image.Height.Value;
            width = height * pixelWidth / pixelHeight;
        }
        else
        {
            width = pixelWidth * 72.0 / 96.0;
            height = pixelHeight * 72.0 / 96.0;
        }

        if (!image.AllowUpscale && !image.Width.HasValue && !image.Height.HasValue)
        {
            var naturalWidth = pixelWidth * 72.0 / 96.0;
            if (width > naturalWidth)
            {
                width = naturalWidth;
                height = pixelHeight * 72.0 / 96.0;
            }
        }

        var maxWidth = ContentWidth;
        var maxHeight = Math.Max(40, ContentHeight - 34);
        var scaled = false;
        if (width > maxWidth)
        {
            height *= maxWidth / width;
            width = maxWidth;
            scaled = true;
        }

        if (height > maxHeight)
        {
            width *= maxHeight / height;
            height = maxHeight;
            scaled = true;
        }

        if (scaled)
        {
            AddWarning("SCRIBE-PDF-IMAGE-SCALED", "An image exceeded the usable PDF page area and was scaled down to fit.", nameof(ScribeImage), "scaled-to-fit");
        }

        EnsureSpace(height + 12);
        var x = image.Alignment switch
        {
            ScribeTextAlignment.Left => _contentLeft,
            ScribeTextAlignment.Right => _contentRight - width,
            _ => _contentLeft + Math.Max(0, (ContentWidth - width) / 2),
        };
        _gfx.DrawImage(ximage, x, _y, width, height);
        _y += height + 4;
        _pageHasContent = true;
        if (!string.IsNullOrWhiteSpace(image.Caption))
        {
            var captionFont = BodyFont(Math.Max(8, _theme.BaseFontSize * 0.85), italic: true);
            var captionLines = WrapPlain(image.Caption!, captionFont, ContentWidth);
            var captionHeight = _theme.BaseFontSize * 0.85 * _theme.LineHeight;
            foreach (var line in captionLines)
            {
                EnsureSpace(captionHeight);
                _gfx.DrawString(line, captionFont, BrushFor(_theme.MutedTextColor), new XRect(_contentLeft, _y, ContentWidth, captionHeight + 2), XStringFormats.TopCenter);
                _y += captionHeight;
            }
        }

        _y += 8;
    }

    private void cancellationTokenCheck() => _cancellationToken.ThrowIfCancellationRequested();

    private void RenderQr(ScribeQrCode qr)
    {
        var image = ScribeBarcodes.CreateQrImage(qr) with
        {
            Width = Math.Min(qr.Size, ContentWidth),
            Height = Math.Min(qr.Size, ContentWidth),
            Alignment = ScribeTextAlignment.Center,
        };
        RenderImage(image);
    }

    private void RenderBarcode(ScribeBarcode barcode)
    {
        var generated = ScribeBarcodes.GenerateBarcode(barcode);
        var pixelsPerModule = 3;
        var png = generated.ToPng(pixelsPerModule);
        var width = Math.Min(barcode.Width, ContentWidth);
        var image = new ScribeImage(png, "image/png")
        {
            Width = width,
            AltText = "Barcode " + barcode.Data,
            Caption = barcode.ShowText ? barcode.Data : null,
            Alignment = ScribeTextAlignment.Center,
            AllowUpscale = false,
        };
        RenderImage(image);
    }

    private void RenderChart(ScribeChartDefinition chart)
    {
        var png = ScribeCharts.RenderPng(chart, 2.25);
        var image = new ScribeImage(png, "image/png")
        {
            Width = Math.Min(chart.Width, ContentWidth),
            AltText = string.IsNullOrEmpty(chart.Title) ? "Chart" : chart.Title,
            Alignment = ScribeTextAlignment.Center,
        };
        RenderImage(image);
    }

    private void RenderMetrics(ScribeMetricCards cards)
    {
        if (cards.Metrics.Count == 0)
        {
            return;
        }

        var gap = 8.0;
        var minWidth = 118.0;
        var columns = Math.Min(cards.Metrics.Count, Math.Max(1, (int)((ContentWidth + gap) / (minWidth + gap))));
        var cardWidth = (ContentWidth - (gap * (columns - 1))) / columns;
        var cardHeight = 57.0;
        var labelFont = BodyFont(Math.Max(7.2, _theme.BaseFontSize * 0.7), bold: true);
        var valueFontBase = Math.Max(12, _theme.BaseFontSize * 1.5);
        var hintFont = BodyFont(Math.Max(7, _theme.BaseFontSize * 0.68));
        var index = 0;
        while (index < cards.Metrics.Count)
        {
            EnsureSpace(cardHeight + 8);
            for (var c = 0; c < columns && index < cards.Metrics.Count; c++, index++)
            {
                var metric = cards.Metrics[index];
                var x = _contentLeft + c * (cardWidth + gap);
                _gfx.DrawRectangle(new XSolidBrush(ToXColor(_theme.SurfaceColor)), x, _y, cardWidth, cardHeight);
                _gfx.DrawRectangle(new XPen(ToXColor(_theme.BorderColor), 0.6), x, _y, cardWidth, cardHeight);
                _gfx.DrawRectangle(new XSolidBrush(ToXColor(_theme.AccentColor)), x, _y, 2.5, cardHeight);
                var inner = cardWidth - 18;
                _gfx.DrawString(Ellipsize(metric.Label.ToUpperInvariant(), labelFont, inner), labelFont, BrushFor(_theme.MutedTextColor), new XRect(x + 10, _y + 5, inner, 12), XStringFormats.TopLeft);
                var valueSize = valueFontBase;
                XFont valueFont;
                while (true)
                {
                    valueFont = GetFont(_theme.BodyFont, valueSize, true);
                    if (valueSize <= 9 || _gfx.MeasureString(metric.Value, valueFont).Width <= inner)
                    {
                        break;
                    }

                    valueSize -= 0.75;
                }

                _gfx.DrawString(Ellipsize(metric.Value, valueFont, inner), valueFont, BrushFor(_theme.PrimaryColor), new XRect(x + 10, _y + 18, inner, valueSize * 1.35), XStringFormats.TopLeft);
                if (!string.IsNullOrWhiteSpace(metric.Hint))
                {
                    _gfx.DrawString(Ellipsize(metric.Hint!, hintFont, inner), hintFont, BrushFor(_theme.MutedTextColor), new XRect(x + 10, _y + 38, inner, 12), XStringFormats.TopLeft);
                }
            }

            _y += cardHeight;
            if (index < cards.Metrics.Count)
            {
                _y += gap;
            }
        }

        _y += 10;
        _pageHasContent = true;
    }

    private void RenderCodeBlock(ScribeCodeBlock code)
    {
        if (!string.IsNullOrWhiteSpace(code.Language))
        {
            AddWarning("SCRIBE-PDF-CODE-HIGHLIGHT", "Syntax highlighting is not applied in PDF output; code is rendered as syntax-neutral monospace text.", nameof(ScribeCodeBlock), "plain-text");
        }

        var fontSize = Math.Max(7.5, _theme.BaseFontSize * 0.84);
        var font = GetFont(_theme.MonospaceFont, fontSize);
        var lineHeight = fontSize * 1.4;
        var padding = 8.0;
        var background = code.DarkTheme ? ScribeColor.Parse("#1E1F29") : _theme.CodeBackground;
        var foreground = code.DarkTheme ? ScribeColor.Parse("#F1F5F9") : _theme.CodeTextColor;
        var lines = new List<(string Number, string Text)>();
        var rawLines = code.Code.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Replace("\t", "    ", StringComparison.Ordinal).Split('\n');
        var numberWidth = code.ShowLineNumbers ? _gfx.MeasureString(rawLines.Length.ToString(CultureInfo.InvariantCulture), font).Width + 8 : 0;
        var availableTextWidth = Math.Max(40, ContentWidth - (2 * padding) - numberWidth);
        for (var lineIndex = 0; lineIndex < rawLines.Length; lineIndex++)
        {
            var line = rawLines[lineIndex];
            var number = code.ShowLineNumbers ? (lineIndex + 1).ToString(CultureInfo.InvariantCulture) : string.Empty;
            if (line.Length == 0)
            {
                lines.Add((number, string.Empty));
                continue;
            }

            var chunk = new StringBuilder();
            var first = true;
            var enumerator = StringInfo.GetTextElementEnumerator(line);
            while (enumerator.MoveNext())
            {
                var part = enumerator.GetTextElement();
                if (chunk.Length > 0 && _gfx.MeasureString(chunk.ToString() + part, font).Width > availableTextWidth)
                {
                    lines.Add((first ? number : string.Empty, chunk.ToString()));
                    first = false;
                    chunk.Clear();
                }

                chunk.Append(part);
            }

            if (chunk.Length > 0 || first)
            {
                lines.Add((first ? number : string.Empty, chunk.ToString()));
            }
        }

        var index = 0;
        while (index < lines.Count)
        {
            cancellationTokenCheck();
            var availableHeight = _contentBottom - _y;
            var linesThatFit = (int)Math.Floor((availableHeight - (2 * padding) + 0.01) / lineHeight);
            if (linesThatFit < 1)
            {
                if (_pageHasContent)
                {
                    NewPage();
                    continue;
                }

                linesThatFit = 1;
            }

            var take = Math.Min(linesThatFit, lines.Count - index);
            var blockHeight = (take * lineHeight) + (2 * padding);
            _gfx.DrawRectangle(new XSolidBrush(ToXColor(background)), _contentLeft, _y, ContentWidth, blockHeight);
            _gfx.DrawRectangle(new XPen(ToXColor(_theme.BorderColor), 0.45), _contentLeft, _y, ContentWidth, blockHeight);
            for (var i = 0; i < take; i++)
            {
                var lineY = _y + padding + (i * lineHeight);
                var (number, text) = lines[index + i];
                if (number.Length > 0)
                {
                    var numberBrush = new XSolidBrush(ToXColor(ScribeColor.Parse("#94A3B8")));
                    _gfx.DrawString(number, font, numberBrush, new XRect(_contentLeft + padding, lineY, numberWidth, lineHeight + 2), XStringFormats.TopRight);
                }

                if (text.Length > 0)
                {
                    _gfx.DrawString(text, font, new XSolidBrush(ToXColor(foreground)), new XRect(_contentLeft + padding + numberWidth, lineY, availableTextWidth + 2, lineHeight + 2), XStringFormats.TopLeft);
                }
            }

            _y += blockHeight;
            _pageHasContent = true;
            index += take;
            if (index < lines.Count)
            {
                NewPage();
            }
        }

        _y += 8;
    }

    private void RenderTable(ScribeTable table)
    {
        var columns = table.Columns;
        if (columns.Count == 0)
        {
            return;
        }

        var padX = 4.0;
        var padY = 3.5;
        var bodySize = Math.Max(7.4, _theme.BaseFontSize * 0.91);
        var headerFont = BodyFont(bodySize, bold: true);
        var regularFont = BodyFont(bodySize);
        var boldFont = BodyFont(bodySize, bold: true);
        var italicFont = BodyFont(bodySize, italic: true);
        var boldItalicFont = BodyFont(bodySize, bold: true, italic: true);
        var lineHeight = bodySize * 1.32;
        var widths = ComputeColumnWidths(table, bodySize);
        if (columns.Count > 10 || widths.Any(width => width < 26))
        {
            AddWarning("SCRIBE-PDF-TABLE-WIDE", "A table has many or narrow columns; text will wrap tightly inside cells.", nameof(ScribeTable), "wrapped");
        }

        if (table.Rows.Any(row => row.Cells.Any(cell => cell.Image is not null)))
        {
            AddWarning("SCRIBE-PDF-TABLE-IMAGE", "Images inside PDF table cells are not supported; the image was replaced by its caption or alt text.", nameof(ScribeTable), "alt-text");
        }

        var headerLines = new List<string>[columns.Count];
        for (var c = 0; c < columns.Count; c++)
        {
            headerLines[c] = WrapPlain(columns[c].Header, headerFont, Math.Max(8, widths[c] - (2 * padX)));
        }

        var headerHeight = headerLines.Max(lines => lines.Count) * lineHeight + (2 * padY);
        if (headerHeight > ContentHeight - 8)
        {
            throw new ScribeRenderException("A PDF table header is taller than the usable page area.");
        }

        EnsureSpace(headerHeight + Math.Min(90, ContentHeight / 4));
        DrawTableHeader(table, widths, headerLines, headerFont, headerHeight, lineHeight, padX, padY, bodySize);
        _y += headerHeight;
        _pageHasContent = true;

        for (var rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
        {
            cancellationTokenCheck();
            var row = table.Rows[rowIndex];
            var cellLines = new List<string>[columns.Count];
            var maxLines = 1;
            for (var c = 0; c < columns.Count; c++)
            {
                var cell = c < row.Cells.Count ? row.Cells[c] : new ScribeTableCell();
                var text = cell.Image is not null ? cell.Image.Caption ?? cell.Image.AltText ?? string.Empty : cell.Text;
                var cellBold = cell.Bold == true || row.IsTotal;
                var font = cellBold ? (cell.Italic == true ? boldItalicFont : boldFont) : (cell.Italic == true ? italicFont : regularFont);
                cellLines[c] = WrapPlain(text.Length == 0 ? " " : text, font, Math.Max(8, widths[c] - (2 * padX)));
                maxLines = Math.Max(maxLines, cellLines[c].Count);
            }

            var consumed = 0;
            while (consumed < maxLines)
            {
                var available = _contentBottom - _y - (2 * padY);
                var canFit = (int)Math.Floor((available + 0.01) / lineHeight);
                if (canFit <= 0)
                {
                    if (_pageHasContent)
                    {
                        NewPage();
                        if (table.RepeatHeader)
                        {
                            DrawTableHeader(table, widths, headerLines, headerFont, headerHeight, lineHeight, padX, padY, bodySize);
                            _y += headerHeight;
                            _pageHasContent = true;
                        }

                        continue;
                    }

                    canFit = 1;
                }

                var take = Math.Min(canFit, maxLines - consumed);
                var starts = new int[columns.Count];
                var ends = new int[columns.Count];
                for (var c = 0; c < columns.Count; c++)
                {
                    starts[c] = Math.Min(consumed, cellLines[c].Count);
                    ends[c] = Math.Min(consumed + take, cellLines[c].Count);
                    if (ends[c] < starts[c])
                    {
                        ends[c] = starts[c];
                    }
                }

                var sliceLines = ends.Zip(starts).Max(pair => pair.First - pair.Second);
                if (sliceLines <= 0)
                {
                    sliceLines = 1;
                }

                var height = (sliceLines * lineHeight) + (2 * padY);
                var alternate = table.AlternatingRows && rowIndex % 2 == 1;
                DrawTableBodySlice(table, row, widths, cellLines, starts, ends, regularFont, boldFont, italicFont, boldItalicFont, lineHeight, padX, padY, bodySize, height, alternate, sliceLines);
                _y += height;
                _pageHasContent = true;
                consumed += take;
                if (consumed < maxLines)
                {
                    NewPage();
                    if (table.RepeatHeader)
                    {
                        DrawTableHeader(table, widths, headerLines, headerFont, headerHeight, lineHeight, padX, padY, bodySize);
                        _y += headerHeight;
                        _pageHasContent = true;
                    }
                }
            }
        }

        if (table.Rows.Count == 0 && !string.IsNullOrWhiteSpace(table.EmptyText))
        {
            var font = BodyFont(bodySize, italic: true);
            EnsureSpace(lineHeight + 8);
            _gfx.DrawString(table.EmptyText!, font, BrushFor(_theme.MutedTextColor), new XRect(_contentLeft, _y + 4, ContentWidth, lineHeight + 2), XStringFormats.TopLeft);
            _y += lineHeight + 4;
        }

        _y += 9;
    }

    private double[] ComputeColumnWidths(ScribeTable table, double fontSize)
    {
        var count = table.Columns.Count;
        var desired = new double[count];
        var total = 0.0;
        for (var c = 0; c < count; c++)
        {
            var maxChars = table.Columns[c].Header.Length;
            for (var r = 0; r < table.Rows.Count; r++)
            {
                var cell = c < table.Rows[r].Cells.Count ? table.Rows[r].Cells[c] : null;
                if (cell is null)
                {
                    continue;
                }

                var text = cell.Text.Length > 0 ? cell.Text : cell.Image?.Caption ?? cell.Image?.AltText ?? string.Empty;
                foreach (var line in text.Split('\n'))
                {
                    maxChars = Math.Max(maxChars, Math.Min(46, line.Length));
                }
            }

            var weight = Math.Max(0.2, table.Columns[c].WidthWeight);
            desired[c] = weight * Math.Clamp(maxChars + 2, 8, 42);
            total += desired[c];
        }

        var widths = new double[count];
        var minimum = Math.Min(24.0, ContentWidth / count);
        var remainingWidth = ContentWidth;
        var remainingWeight = total;
        for (var c = 0; c < count; c++)
        {
            var width = remainingWeight > 0 ? remainingWidth * desired[c] / remainingWeight : remainingWidth / (count - c);
            width = Math.Max(minimum, width);
            if (c == count - 1)
            {
                width = Math.Max(minimum, remainingWidth);
            }

            widths[c] = width;
            remainingWidth -= width;
            remainingWeight -= desired[c];
        }

        // Normalize to exactly ContentWidth if rounding or clamping changed the sum.
        var sum = widths.Sum();
        if (Math.Abs(sum - ContentWidth) > 0.01 && sum > 0)
        {
            for (var c = 0; c < count; c++)
            {
                widths[c] = widths[c] / sum * ContentWidth;
            }
        }

        return widths;
    }

    private void DrawTableHeader(ScribeTable table, double[] widths, List<string>[] headerLines, XFont headerFont, double headerHeight, double lineHeight, double padX, double padY, double fontSize)
    {
        var x = _contentLeft;
        var y = _y;
        var border = new XPen(ToXColor(_theme.BorderColor), 0.55);
        var headerBackground = new XSolidBrush(ToXColor(_theme.TableHeaderBackground));
        var textBrush = new XSolidBrush(ToXColor(_theme.TableHeaderText));
        for (var c = 0; c < widths.Length; c++)
        {
            if (table.ShowBorders)
            {
                _gfx.DrawRectangle(border, headerBackground, x, y, widths[c], headerHeight);
            }
            else
            {
                _gfx.DrawRectangle(headerBackground, x, y, widths[c], headerHeight);
            }

            var alignment = table.Columns[c].Alignment;
            var format = FormatForAlignment(alignment);
            for (var lineIndex = 0; lineIndex < headerLines[c].Count; lineIndex++)
            {
                _gfx.DrawString(headerLines[c][lineIndex], headerFont, textBrush, new XRect(x + padX, y + padY + (lineIndex * lineHeight), widths[c] - (2 * padX), lineHeight + 2), format);
            }

            if (!table.ShowBorders && table.Columns.Count > 1)
            {
                _gfx.DrawLine(new XPen(ToXColor(_theme.TableHeaderText, 70), 0.5), x + widths[c], y + 3, x + widths[c], y + headerHeight - 3);
            }

            x += widths[c];
        }
    }

    private void DrawTableBodySlice(ScribeTable table, ScribeTableRow row, double[] widths, List<string>[] cellLines, int[] starts, int[] ends, XFont regularFont, XFont boldFont, XFont italicFont, XFont boldItalicFont, double lineHeight, double padX, double padY, double fontSize, double height, bool alternate, int sliceLines)
    {
        var x = _contentLeft;
        var y = _y;
        var border = new XPen(ToXColor(_theme.BorderColor), 0.55);
        for (var c = 0; c < widths.Length; c++)
        {
            var cell = c < row.Cells.Count ? row.Cells[c] : new ScribeTableCell();
            var background = cell.BackgroundColor ?? (row.IsTotal ? _theme.SurfaceColor : alternate ? _theme.TableAlternatingRow : (ScribeColor?)null);
            if (background is { } bg)
            {
                if (table.ShowBorders)
                {
                    _gfx.DrawRectangle(border, new XSolidBrush(ToXColor(bg)), x, y, widths[c], height);
                }
                else
                {
                    _gfx.DrawRectangle(new XSolidBrush(ToXColor(bg)), x, y, widths[c], height);
                }
            }
            else if (table.ShowBorders)
            {
                _gfx.DrawRectangle(border, x, y, widths[c], height);
            }

            var cellBold = cell.Bold == true || row.IsTotal;
            var font = cellBold ? (cell.Italic == true ? boldItalicFont : boldFont) : (cell.Italic == true ? italicFont : regularFont);
            var textColor = cell.TextColor ?? _theme.TextColor;
            var alignment = cell.Alignment ?? table.Columns[c].Alignment;
            var format = FormatForAlignment(alignment);
            var text = cell.Image is not null ? cell.Image.Caption ?? cell.Image.AltText ?? string.Empty : cell.Text;
            var brush = new XSolidBrush(ToXColor(textColor));
            for (var lineIndex = starts[c]; lineIndex < ends[c]; lineIndex++)
            {
                var localIndex = lineIndex - starts[c];
                _gfx.DrawString(cellLines[c][lineIndex], font, brush, new XRect(x + padX, y + padY + (localIndex * lineHeight), widths[c] - (2 * padX), lineHeight + 2), format);
            }

            x += widths[c];
        }
    }

    private static XStringFormat FormatForAlignment(ScribeTextAlignment alignment) => alignment switch
    {
        ScribeTextAlignment.Center => XStringFormats.TopCenter,
        ScribeTextAlignment.Right => XStringFormats.TopRight,
        _ => XStringFormats.TopLeft,
    };
}
