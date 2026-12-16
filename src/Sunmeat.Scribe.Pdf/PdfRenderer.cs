using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Annotations;

namespace Sunmeat.Scribe;

internal static class PdfPackage
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        ScribeRendererRegistry.Register(new PdfRenderer());
    }
}

internal sealed class PdfRenderer : IScribeRenderer
{
    public ScribeFormat Format => ScribeFormat.Pdf;

    public ScribeFormatCapabilities Capabilities => ScribeFormats.GetCapabilities(Format);

    public ValueTask<ScribeRenderResult> RenderAsync(ScribeDocument document, Stream destination, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (bytes, pageCount, warnings) = PdfDocumentWriter.Write(document, options, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        destination.Write(bytes, 0, bytes.Length);
        return ValueTask.FromResult(new ScribeRenderResult(Format, warnings, pageCount, bytes.Length));
    }
}

internal sealed partial class PdfDocumentWriter
{
    private static readonly Regex TokenPattern = new(@"\s+|\S+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly ScribeDocument _document;
    private readonly ScribeRenderOptions _options;
    private readonly CancellationToken _cancellationToken;
    private readonly List<ScribeWarning> _warnings;
    private readonly PdfDocument _pdf = new();
    private readonly ScribeTheme _theme;
    private readonly ScribePageSettings _pageSettings;
    private readonly double _pageWidth;
    private readonly double _pageHeight;
    private readonly double _contentLeft;
    private readonly double _contentRight;
    private readonly double _contentTop;
    private readonly double _contentBottom;
    private readonly double _headerBand;
    private readonly double _footerBand;
    private readonly Dictionary<(string Family, double Size, bool Bold, bool Italic), XFont> _fonts = new();
    private readonly List<PendingLink> _links = [];
    private readonly Dictionary<string, int> _anchorPages = new(StringComparer.Ordinal);
    private readonly List<(int Level, string Title, int PageIndex)> _bookmarks = [];
    private readonly IReadOnlyList<ScribeHeadingEntry> _outline;
    private readonly List<PdfPage> _pages = [];
    private readonly XFont _footerFont;
    private PdfPage _page = null!;
    private XGraphics _gfx = null!;
    private double _y;
    private int _pageIndex;
    private bool _pageHasContent;
    private int _headingCounter;
    private string _defaultTitle;

    private sealed record PendingLink(int PageIndex, double X, double Y, double Width, double Height, string Target);

    private PdfDocumentWriter(ScribeDocument document, ScribeRenderOptions options, CancellationToken cancellationToken, List<ScribeWarning> warnings)
    {
        _document = document;
        _options = options;
        _cancellationToken = cancellationToken;
        _warnings = warnings;
        _theme = document.Theme;
        _pageSettings = document.Page;
        _pageWidth = _pageSettings.EffectiveWidth;
        _pageHeight = _pageSettings.EffectiveHeight;
        _outline = ScribeOutline.Build(document);
        _defaultTitle = document.Metadata.Title ?? document.Blocks.OfType<ScribeHeading>().FirstOrDefault()?.Text ?? "Document";
        _headerBand = document.Header.IsEmpty ? 0 : Math.Max(20, _theme.BaseFontSize * 1.7);
        _footerBand = document.Footer.IsEmpty ? 0 : Math.Max(20, _theme.BaseFontSize * 1.7);
        _contentLeft = _pageSettings.Margins.Left;
        _contentRight = _pageWidth - _pageSettings.Margins.Right;
        _contentTop = Math.Max(_pageSettings.Margins.Top, _headerBand + 4);
        _contentBottom = Math.Min(_pageHeight - _pageSettings.Margins.Bottom, _pageHeight - _footerBand - 4);
        _footerFont = GetFont(_theme.BodyFont, Math.Max(7.5, _theme.BaseFontSize * 0.82), false, false);
    }

    private double ContentWidth => _contentRight - _contentLeft;

    private double ContentHeight => _contentBottom - _contentTop;

    internal static (byte[] Bytes, int PageCount, IReadOnlyList<ScribeWarning> Warnings) Write(ScribeDocument document, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        ScribePdfFonts.EnsureInitialized();
        var warnings = new List<ScribeWarning>();
        var writer = new PdfDocumentWriter(document, options, cancellationToken, warnings);
        return writer.Render();
    }

    private (byte[] Bytes, int PageCount, IReadOnlyList<ScribeWarning> Warnings) Render()
    {
        if (ContentWidth <= 20 || ContentHeight <= 30)
        {
            throw new ScribeRenderException("Page margins leave no usable PDF content area.");
        }

        ApplyPdfMetadata();
        NewPage();
        foreach (var section in _document.Sections)
        {
            foreach (var block in section.Blocks)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                RenderBlock(block);
            }
        }

        _gfx.Dispose();
        FinalizePdf();
        if (_options.Unsupported == ScribeUnsupportedBehavior.Strict && _warnings.Count > 0)
        {
            _pdf.Dispose();
            throw new ScribeUnsupportedException(_warnings[0].Message, _warnings);
        }

        using var memory = new MemoryStream();
        _pdf.Save(memory, false);
        var bytes = memory.ToArray();
        _pdf.Dispose();
        foreach (var stream in _imageStreams)
        {
            stream.Dispose();
        }

        return (bytes, _pages.Count, _warnings);
    }

    private void ApplyPdfMetadata()
    {
        if (!_options.IncludeDocumentMetadata)
        {
            return;
        }

        var metadata = _document.Metadata;
        if (!string.IsNullOrEmpty(metadata.Title)) { _pdf.Info.Title = metadata.Title; }
        if (!string.IsNullOrEmpty(metadata.Author)) { _pdf.Info.Author = metadata.Author; }
        if (!string.IsNullOrEmpty(metadata.Subject)) { _pdf.Info.Subject = metadata.Subject; }
        if (metadata.Keywords.Count > 0) { _pdf.Info.Keywords = string.Join("; ", metadata.Keywords); }
        if (metadata.CreatedAt.HasValue) { _pdf.Info.CreationDate = metadata.CreatedAt.Value.LocalDateTime; }
        if (metadata.ModifiedAt.HasValue) { _pdf.Info.ModificationDate = metadata.ModifiedAt.Value.LocalDateTime; }
        if (!string.IsNullOrWhiteSpace(metadata.Language)) { _pdf.Language = metadata.Language; }
        foreach (var pair in metadata.CustomProperties)
        {
            var name = "/" + new string(pair.Key.Where(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' or '.').ToArray());
            if (name.Length <= 1)
            {
                continue;
            }

            try
            {
                _pdf.Info.Elements.SetString(name, pair.Value);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or PdfSharpException)
            {
                AddWarning("SCRIBE-PDF-CUSTOM-PROPERTY", $"Custom metadata property '{pair.Key}' could not be written to PDF: {ex.Message}", "Metadata", "skipped");
            }
        }
    }

    private void NewPage()
    {
        if (_gfx is not null)
        {
            _gfx.Dispose();
        }

        _page = _pdf.AddPage();
        _page.Width = XUnit.FromPoint(_pageWidth);
        _page.Height = XUnit.FromPoint(_pageHeight);
        _gfx = XGraphics.FromPdfPage(_page);
        if (_pageSettings.BackgroundColor != ScribeColor.FromRgb(255, 255, 255))
        {
            _gfx.DrawRectangle(new XSolidBrush(ToXColor(_pageSettings.BackgroundColor)), 0, 0, _pageWidth, _pageHeight);
        }

        _pages.Add(_page);
        _pageIndex = _pages.Count - 1;
        _y = _contentTop;
        _pageHasContent = false;
    }

    private void EnsureSpace(double height)
    {
        if (_y + height <= _contentBottom + 0.01)
        {
            return;
        }

        if (_pageHasContent)
        {
            NewPage();
        }
    }

    private void ForceNewPage()
    {
        if (_pageHasContent)
        {
            NewPage();
        }
    }

    private void AddWarning(string code, string message, string? elementType, string? strategy)
    {
        _warnings.Add(new ScribeWarning(code, message, elementType, strategy));
    }

    private static XColor ToXColor(ScribeColor color) => XColor.FromArgb(color.A, color.R, color.G, color.B);

    private static XColor ToXColor(ScribeColor color, byte alpha) => XColor.FromArgb(alpha, color.R, color.G, color.B);

    private XFont GetFont(string family, double size, bool bold = false, bool italic = false)
    {
        var key = (family, Math.Round(size, 2), bold, italic);
        if (!_fonts.TryGetValue(key, out var font))
        {
            var style = (bold, italic) switch
            {
                (true, true) => XFontStyleEx.BoldItalic,
                (true, false) => XFontStyleEx.Bold,
                (false, true) => XFontStyleEx.Italic,
                _ => XFontStyleEx.Regular,
            };
            font = new XFont(family, size, style, new XPdfFontOptions(PdfFontEncoding.Unicode));
            _fonts[key] = font;
        }

        return font;
    }

    private XFont BodyFont(double? size = null, bool bold = false, bool italic = false) => GetFont(_theme.BodyFont, size ?? _theme.BaseFontSize, bold, italic);

    private static string ResolveFieldText(ScribeTextRun run, string documentTitle)
    {
        return run.Field switch
        {
            ScribeTextFieldKind.DocumentTitle => documentTitle,
            ScribeTextFieldKind.CurrentDate => DateTimeOffset.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            _ => string.Empty,
        };
    }

    // ---------- Block dispatch ----------

    private void RenderBlock(ScribeBlock block)
    {
        switch (block)
        {
            case ScribeHeading heading:
                RenderHeading(heading);
                break;
            case ScribeParagraph paragraph:
                RenderParagraph(paragraph);
                break;
            case ScribeList list:
                RenderList(list);
                break;
            case ScribeBlockQuote quote:
                RenderQuote(quote);
                break;
            case ScribeCodeBlock code:
                RenderCodeBlock(code);
                break;
            case ScribeImage image:
                RenderImage(image);
                break;
            case ScribeTable table:
                RenderTable(table);
                break;
            case ScribeMetricCards metrics:
                RenderMetrics(metrics);
                break;
            case ScribeChartBlock chart:
                RenderChart(chart.Chart);
                break;
            case ScribeTableOfContents toc:
                RenderToc(toc);
                break;
            case ScribeQrCode qr:
                RenderQr(qr);
                break;
            case ScribeBarcode barcode:
                RenderBarcode(barcode);
                break;
            case ScribePageBreak:
                ForceNewPage();
                break;
            case ScribeHorizontalRule:
                HorizontalRule();
                break;
            case ScribeCustomBlock custom:
                AddWarning("SCRIBE-PDF-CUSTOM-BLOCK", $"Custom block '{custom.Name}' has no PDF renderer and was skipped.", nameof(ScribeCustomBlock), "skipped");
                break;
            default:
                AddWarning("SCRIBE-PDF-UNKNOWN-BLOCK", $"Block {block.GetType().Name} is not supported by the PDF renderer and was skipped.", block.GetType().Name, "skipped");
                break;
        }
    }

    private void HorizontalRule()
    {
        EnsureSpace(18);
        _y += 6;
        _gfx.DrawLine(new XPen(ToXColor(_theme.BorderColor), 0.8), _contentLeft, _y, _contentRight, _y);
        _y += 12;
        _pageHasContent = true;
    }

    // ---------- Rich text layout ----------

    private sealed record RichPiece(string Text, ScribeTextRun Run, XFont Font, double Width, ScribeColor Color);

    private sealed class RichLine
    {
        internal List<RichPiece> Pieces { get; } = [];

        internal double Width => Pieces.Sum(piece => piece.Width);
    }

    private sealed record RunStyle(ScribeTextRun Run, XFont Font, ScribeColor Color, double Size);

    private RunStyle StyleForRun(ScribeTextRun run, double baseSize, ScribeColor defaultColor)
    {
        var isCode = run.IsCode;
        var family = run.FontFamily ?? (isCode ? _theme.MonospaceFont : _theme.BodyFont);
        var size = run.FontSize ?? (isCode ? baseSize * 0.92 : baseSize);
        var font = GetFont(family, size, run.Bold, run.Italic);
        var color = run.Color ?? (isCode ? _theme.CodeTextColor : defaultColor);
        return new RunStyle(run, font, color, size);
    }

    private List<RichLine> LayoutRuns(IReadOnlyList<ScribeTextRun> runs, double maxWidth, double baseSize, ScribeColor defaultColor)
    {
        var lines = new List<RichLine>();
        var current = new RichLine();
        var currentWidth = 0.0;
        var sawAny = false;

        void Commit()
        {
            lines.Add(current);
            current = new RichLine();
            currentWidth = 0;
        }

        void Append(RunStyle style, string text)
        {
            var width = _gfx.MeasureString(text, style.Font).Width;
            current.Pieces.Add(new RichPiece(text, style.Run, style.Font, width, style.Color));
            currentWidth += width;
            sawAny = true;
        }

        foreach (var run in runs)
        {
            var effectiveRun = run;
            if (run.Field != ScribeTextFieldKind.None)
            {
                effectiveRun = run with { Text = ResolveFieldText(run, _defaultTitle), Field = ScribeTextFieldKind.None };
            }

            var style = StyleForRun(effectiveRun, baseSize, defaultColor);
            var text = (effectiveRun.FieldPrefix ?? string.Empty) + effectiveRun.Text + (effectiveRun.FieldSuffix ?? string.Empty);
            text = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Replace("\t", "    ", StringComparison.Ordinal);
            var paragraphs = text.Split('\n');
            for (var p = 0; p < paragraphs.Length; p++)
            {
                if (p > 0)
                {
                    Commit();
                }

                var segment = paragraphs[p];
                if (segment.Length == 0)
                {
                    continue;
                }

                foreach (Match match in TokenPattern.Matches(segment))
                {
                    var token = match.Value;
                    if (token.All(char.IsWhiteSpace))
                    {
                        if (sawAny && current.Pieces.Count > 0)
                        {
                            var spaceWidth = _gfx.MeasureString(" ", style.Font).Width;
                            if (currentWidth + spaceWidth <= maxWidth)
                            {
                                Append(style, " ");
                            }
                            else
                            {
                                Commit();
                            }
                        }

                        continue;
                    }

                    var tokenWidth = _gfx.MeasureString(token, style.Font).Width;
                    if (currentWidth > 0 && currentWidth + tokenWidth > maxWidth)
                    {
                        Commit();
                    }

                    if (tokenWidth <= maxWidth)
                    {
                        Append(style, token);
                        continue;
                    }

                    // Break an over-long token by grapheme element so it never overflows the content box.
                    var chunk = new StringBuilder();
                    var enumerator = StringInfo.GetTextElementEnumerator(token);
                    while (enumerator.MoveNext())
                    {
                        var part = enumerator.GetTextElement();
                        var candidate = chunk.ToString() + part;
                        if (chunk.Length > 0 && _gfx.MeasureString(candidate, style.Font).Width > maxWidth)
                        {
                            Append(style, chunk.ToString());
                            Commit();
                            chunk.Clear();
                        }

                        chunk.Append(part);
                    }

                    if (chunk.Length > 0)
                    {
                        Append(style, chunk.ToString());
                    }
                }
            }
        }

        lines.Add(current);
        return lines;
    }

    private double DrawRichLine(RichLine line, double x, double y, double baseSize, bool backslash = false)
    {
        var cursor = x;
        var maxSize = baseSize;
        foreach (var piece in line.Pieces)
        {
            maxSize = Math.Max(maxSize, piece.Run.FontSize ?? baseSize);
        }

        foreach (var piece in line.Pieces)
        {
            var brush = new XSolidBrush(ToXColor(piece.Color));
            _gfx.DrawString(piece.Text, piece.Font, brush, new XRect(cursor, y, piece.Width + 2, maxSize * 1.6), XStringFormats.TopLeft);
            var size = piece.Run.FontSize ?? baseSize;
            if (piece.Run.Underline)
            {
                var underlineY = y + size * 1.02;
                _gfx.DrawLine(new XPen(ToXColor(piece.Color), 0.6), cursor, underlineY, cursor + piece.Width, underlineY);
            }

            if (piece.Run.Strikethrough)
            {
                var strikeY = y + size * 0.58;
                _gfx.DrawLine(new XPen(ToXColor(piece.Color), 0.6), cursor, strikeY, cursor + piece.Width, strikeY);
            }

            if (!string.IsNullOrEmpty(piece.Run.Link) && piece.Width > 0.5)
            {
                _links.Add(new PendingLink(_pageIndex, cursor, y, piece.Width, size * 1.25, piece.Run.Link!));
            }

            cursor += piece.Width;
        }

        return maxSize * _theme.LineHeight;
    }

    private List<string> WrapPlain(string text, XFont font, double maxWidth)
    {
        var result = new List<string>();
        foreach (var rawLine in text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Replace("\t", "    ", StringComparison.Ordinal).Split('\n'))
        {
            if (rawLine.Length == 0)
            {
                result.Add(string.Empty);
                continue;
            }

            var current = new StringBuilder();
            foreach (Match match in TokenPattern.Matches(rawLine))
            {
                var token = match.Value;
                if (token.All(char.IsWhiteSpace))
                {
                    if (current.Length > 0)
                    {
                        if (_gfx.MeasureString(current + " ", font).Width <= maxWidth)
                        {
                            current.Append(' ');
                        }
                        else
                        {
                            result.Add(current.ToString().TrimEnd());
                            current.Clear();
                        }
                    }

                    continue;
                }

                if (current.Length > 0 && _gfx.MeasureString(current + token, font).Width > maxWidth)
                {
                    result.Add(current.ToString().TrimEnd());
                    current.Clear();
                }

                if (_gfx.MeasureString(token, font).Width <= maxWidth)
                {
                    current.Append(token);
                    continue;
                }

                var enumerator = StringInfo.GetTextElementEnumerator(token);
                while (enumerator.MoveNext())
                {
                    var part = enumerator.GetTextElement();
                    if (current.Length > 0 && _gfx.MeasureString(current + part, font).Width > maxWidth)
                    {
                        result.Add(current.ToString());
                        current.Clear();
                    }

                    current.Append(part);
                }
            }

            result.Add(current.ToString().TrimEnd());
        }

        return result;
    }

    private string Ellipsize(string text, XFont font, double maxWidth)
    {
        if (_gfx.MeasureString(text, font).Width <= maxWidth)
        {
            return text;
        }

        var builder = new StringBuilder(text);
        while (builder.Length > 1)
        {
            builder.Length--;
            var candidate = builder.ToString().TrimEnd() + "…";
            if (_gfx.MeasureString(candidate, font).Width <= maxWidth)
            {
                return candidate;
            }
        }

        return "…";
    }

    // ---------- Blocks ----------

    private void RenderParagraph(ScribeParagraph paragraph)
    {
        if (paragraph.Runs.Count == 0)
        {
            _y += paragraph.SpaceAfter ?? _theme.ParagraphSpacing;
            return;
        }

        var lines = LayoutRuns(paragraph.Runs, ContentWidth, _theme.BaseFontSize, paragraph.Color ?? _theme.TextColor);
        var alignment = paragraph.Alignment;
        foreach (var line in lines)
        {
            var lineHeight = _theme.BaseFontSize * _theme.LineHeight;
            EnsureSpace(lineHeight);
            var maxSize = Math.Max(_theme.BaseFontSize, line.Pieces.Count == 0 ? 0 : line.Pieces.Max(piece => piece.Run.FontSize ?? _theme.BaseFontSize));
            var x = alignment switch
            {
                ScribeTextAlignment.Center => _contentLeft + Math.Max(0, (ContentWidth - line.Width) / 2),
                ScribeTextAlignment.Right => _contentLeft + Math.Max(0, ContentWidth - line.Width),
                _ => _contentLeft,
            };
            DrawRichLine(line, x, _y, _theme.BaseFontSize);
            _y += Math.Max(lineHeight, maxSize * _theme.LineHeight);
            _pageHasContent = true;
        }

        _y += paragraph.SpaceAfter ?? _theme.ParagraphSpacing;
    }

    private void RenderHeading(ScribeHeading heading)
    {
        var entry = _headingCounter < _outline.Count ? _outline[_headingCounter] : null;
        _headingCounter++;
        var level = heading.Level;
        var scale = level switch
        {
            1 => _theme.H1Scale,
            2 => _theme.H2Scale,
            3 => _theme.H3Scale,
            4 => _theme.H4Scale,
            _ => 1.0,
        };
        var size = _theme.BaseFontSize * scale;
        var font = GetFont(_theme.HeadingFont, size, bold: true);
        var color = level <= 3 ? _theme.PrimaryColor : _theme.TextColor;
        var lines = WrapPlain(string.IsNullOrEmpty(heading.Text) ? " " : heading.Text, font, ContentWidth);
        var lineHeight = size * 1.24;
        var before = level == 1 ? (_y > _contentTop ? 4 : 0) : (level == 2 ? 10 : 7);
        var after = level == 1 ? 10 : 5;
        var total = before + (lines.Count * lineHeight) + after + (level == 1 ? 3 : 0);
        EnsureSpace(total + 22);
        if (!_pageHasContent && total > ContentHeight)
        {
            // Extremely long heading text: never loop; let the line-by-line flow paginate it.
            before = 0;
        }

        _y += before;
        if (entry is not null)
        {
            _anchorPages[entry.Anchor] = _pageIndex;
            _bookmarks.Add((level, heading.Text, _pageIndex));
        }

        var brush = new XSolidBrush(ToXColor(color));
        foreach (var line in lines)
        {
            EnsureSpace(lineHeight);
            _gfx.DrawString(line, font, brush, new XRect(_contentLeft, _y, ContentWidth, lineHeight + 2), XStringFormats.TopLeft);
            _y += lineHeight;
            _pageHasContent = true;
        }

        if (level == 1)
        {
            EnsureSpace(4);
            _gfx.DrawLine(new XPen(ToXColor(_theme.AccentColor), 1.8), _contentLeft, _y + 1, _contentLeft + Math.Min(150, ContentWidth), _y + 1);
            _y += 3;
        }

        _y += after;
    }

    private void RenderList(ScribeList list)
    {
        var font = BodyFont();
        var textColor = _theme.TextColor;
        var lineHeight = _theme.BaseFontSize * _theme.LineHeight;
        var number = 0;
        foreach (var item in list.Items)
        {
            number++;
            var indent = 18 + (Math.Clamp(item.Level, 0, 5) * 14);
            var textWidth = Math.Max(24, ContentWidth - indent);
            var lines = WrapPlain(item.Text, font, textWidth).ToList();
            if (lines.Count == 0)
            {
                continue;
            }

            var marker = list.Checklist ? (item.IsChecked ? "■" : "□") : list.Ordered ? number.ToString(CultureInfo.InvariantCulture) + "." : "•";
            var markerWidth = _gfx.MeasureString(marker, font).Width;
            for (var lineIndex = 0; lineIndex < lines.Count; lineIndex++)
            {
                EnsureSpace(lineHeight);
                if (lineIndex == 0)
                {
                    var mx = _contentLeft + Math.Max(0, indent - 16);
                    _gfx.DrawString(marker, font, new XSolidBrush(ToXColor(_theme.PrimaryColor)), new XRect(mx, _y, Math.Max(14, markerWidth + 4), lineHeight + 2), XStringFormats.TopLeft);
                }

                _gfx.DrawString(lines[lineIndex], font, new XSolidBrush(ToXColor(textColor)), new XRect(_contentLeft + indent, _y, textWidth + 2, lineHeight + 2), XStringFormats.TopLeft);
                _y += lineHeight;
                _pageHasContent = true;
            }
        }

        _y += 5;
    }

    private void RenderQuote(ScribeBlockQuote quote)
    {
        var runs = quote.Runs.Count > 0 ? quote.Runs : [new ScribeTextRun(string.Empty)];
        var indent = 14.0;
        var lines = LayoutRuns(runs, ContentWidth - indent, _theme.BaseFontSize, _theme.TextColor);
        var startY = _y;
        var lastY = _y;
        var segmented = new List<(int Page, double Y, double Height)>();
        foreach (var line in lines)
        {
            var lineHeight = _theme.BaseFontSize * _theme.LineHeight;
            EnsureSpace(lineHeight);
            if (!segmented.Any(segment => segment.Page == _pageIndex))
            {
                startY = _y;
            }

            var maxSize = Math.Max(_theme.BaseFontSize, line.Pieces.Count == 0 ? 0 : line.Pieces.Max(piece => piece.Run.FontSize ?? _theme.BaseFontSize));
            DrawRichLine(line, _contentLeft + indent, _y, _theme.BaseFontSize);
            _y += Math.Max(lineHeight, maxSize * _theme.LineHeight);
            lastY = _y;
            _pageHasContent = true;
        }

        // Draw a simple accent bar after text placement on each page this quote occupies.
        // (Only the current page's bar is kept simple and bounded; quotes normally fit on one page.)
        if (lastY > startY)
        {
            _gfx.DrawRectangle(new XSolidBrush(ToXColor(_theme.AccentColor)), _contentLeft + 2, startY, 2.5, lastY - startY);
        }

        if (!string.IsNullOrWhiteSpace(quote.Attribution))
        {
            var attributionFont = BodyFont(_theme.BaseFontSize * 0.88, italic: true);
            var attributionLines = WrapPlain("— " + quote.Attribution, attributionFont, ContentWidth - indent);
            foreach (var line in attributionLines)
            {
                var h = _theme.BaseFontSize * _theme.LineHeight;
                EnsureSpace(h);
                _gfx.DrawString(line, attributionFont, new XSolidBrush(ToXColor(_theme.MutedTextColor)), new XRect(_contentLeft + indent, _y, ContentWidth - indent, h + 2), XStringFormats.TopLeft);
                _y += h;
            }
        }

        _y += 6;
    }

    private void RenderToc(ScribeTableOfContents toc)
    {
        var entries = _outline.Where(entry => entry.Level <= toc.MaxLevel).ToArray();
        if (entries.Length == 0)
        {
            return;
        }

        EnsureSpace(34);
        var titleFont = GetFont(_theme.HeadingFont, _theme.BaseFontSize * 1.3, true);
        var titleBrush = new XSolidBrush(ToXColor(_theme.PrimaryColor));
        _gfx.DrawString(toc.Title ?? "Contents", titleFont, titleBrush, new XRect(_contentLeft, _y, ContentWidth, 24), XStringFormats.TopLeft);
        _y += 24;
        var font = BodyFont();
        var lineHeight = _theme.BaseFontSize * 1.5;
        foreach (var entry in entries)
        {
            var indent = (Math.Clamp(entry.Level, 1, 6) - 1) * 12;
            var fontForLevel = GetFont(_theme.BodyFont, _theme.BaseFontSize, bold: entry.Level == 1);
            var text = Ellipsize(entry.Text, fontForLevel, ContentWidth - indent - 8);
            EnsureSpace(lineHeight);
            var brush = new XSolidBrush(ToXColor(entry.Level == 1 ? _theme.PrimaryColor : _theme.TextColor));
            _gfx.DrawString(text, fontForLevel, brush, new XRect(_contentLeft + indent, _y, ContentWidth - indent, lineHeight + 2), XStringFormats.TopLeft);
            var width = _gfx.MeasureString(text, fontForLevel).Width;
            _links.Add(new PendingLink(_pageIndex, _contentLeft + indent, _y, width, lineHeight, "#" + entry.Anchor));
            _y += lineHeight;
            _pageHasContent = true;
        }

        _y += 8;
    }

    // ---------- Pass 2: headers, footers, outlines, links, watermarks ----------

    private void FinalizePdf()
    {
        var totalPages = _pages.Count;
        for (var i = 0; i < _pages.Count; i++)
        {
            var page = _pages[i];
            var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);
            try
            {
                DrawHeaderFooter(gfx, i + 1, totalPages, _document.Header, isHeader: true);
                DrawHeaderFooter(gfx, i + 1, totalPages, _document.Footer, isHeader: false);
                DrawWatermark(gfx);
            }
            finally
            {
                gfx.Dispose();
            }
        }

        var stack = new List<(int Level, PdfOutline Outline)>();
        foreach (var (level, title, pageIndex) in _bookmarks)
        {
            if (pageIndex < 0 || pageIndex >= _pages.Count)
            {
                continue;
            }

            PdfOutline? parent = null;
            for (var i = stack.Count - 1; i >= 0; i--)
            {
                if (stack[i].Level < level)
                {
                    parent = stack[i].Outline;
                    break;
                }
            }

            PdfOutline? outline;
            try
            {
                outline = parent is null
                    ? _pdf.Outlines.Add(title, _pages[pageIndex], level <= 2)
                    : parent.Outlines.Add(title, _pages[pageIndex], level <= 2);
            }
            catch (Exception ex) when (ex is PdfSharpException or ArgumentException or InvalidOperationException)
            {
                AddWarning("SCRIBE-PDF-BOOKMARK", $"PDF bookmark '{title}' could not be written: {ex.Message}", "Heading", "skipped");
                continue;
            }

            stack.RemoveAll(item => item.Level >= level);
            stack.Add((level, outline));
        }

        if (_bookmarks.Count > 0)
        {
            try
            {
                _pdf.PageMode = PdfPageMode.UseOutlines;
            }
            catch (PdfSharpException)
            {
                // Viewer preference is optional.
            }
        }

        foreach (var link in _links)
        {
            if (link.PageIndex < 0 || link.PageIndex >= _pages.Count || link.Width <= 0 || link.Height <= 0)
            {
                continue;
            }

            var rect = new PdfSharp.Pdf.PdfRectangle(new XRect(link.X, link.Y, link.Width, link.Height));
            try
            {
                if (link.Target.StartsWith('#'))
                {
                    if (_anchorPages.TryGetValue(link.Target[1..], out var targetPage) && targetPage >= 0 && targetPage < _pages.Count)
                    {
                        _pages[link.PageIndex].AddDocumentLink(rect, targetPage + 1, null);
                    }
                }
                else if (Uri.TryCreate(link.Target, UriKind.Absolute, out var uri))
                {
                    var scheme = uri.Scheme.ToLowerInvariant();
                    if (scheme is "http" or "https")
                    {
                        _pages[link.PageIndex].AddWebLink(rect, uri.AbsoluteUri);
                    }
                    else if (scheme is "mailto" or "tel")
                    {
                        _pages[link.PageIndex].AddWebLink(rect, uri.AbsoluteUri);
                    }
                }
            }
            catch (Exception ex) when (ex is PdfSharpException or ArgumentException or InvalidOperationException)
            {
                AddWarning("SCRIBE-PDF-LINK", $"A PDF link annotation for '{link.Target}' could not be written: {ex.Message}", "Hyperlink", "text-only");
            }
        }
    }

    private XBrush BrushFor(ScribeColor color, byte alpha = 255) => new XSolidBrush(alpha == 255 ? ToXColor(color) : ToXColor(color, alpha));

    private void DrawHeaderFooter(XGraphics gfx, int pageNumber, int totalPages, ScribeHeaderFooter part, bool isHeader)
    {
        if (part.IsEmpty || (!part.ShowOnFirstPage && pageNumber == 1) || (part.OddPagesOnly && pageNumber % 2 == 0) || (part.EvenPagesOnly && pageNumber % 2 == 1))
        {
            return;
        }

        var bandTop = isHeader ? 0 : _contentBottom + 3;
        var bandHeight = isHeader ? Math.Max(_contentTop - 5, _headerBand) : Math.Max(_pageHeight - _contentBottom - 5, _footerBand);
        var y = bandTop + Math.Max(1, (bandHeight - _theme.BaseFontSize * 1.25) / 2);
        foreach (var block in part.Blocks)
        {
            if (block is ScribeParagraph paragraph)
            {
                var pieces = new List<(string Text, XFont Font, XBrush Brush, double Width)>();
                var total = 0.0;
                foreach (var run in paragraph.Runs)
                {
                    var text = run.Field switch
                    {
                        ScribeTextFieldKind.PageNumber => (run.FieldPrefix ?? string.Empty) + pageNumber.ToString(CultureInfo.InvariantCulture) + (run.FieldSuffix ?? string.Empty),
                        ScribeTextFieldKind.TotalPages => (run.FieldPrefix ?? string.Empty) + totalPages.ToString(CultureInfo.InvariantCulture) + (run.FieldSuffix ?? string.Empty),
                        ScribeTextFieldKind.DocumentTitle => (run.FieldPrefix ?? string.Empty) + _defaultTitle + (run.FieldSuffix ?? string.Empty),
                        ScribeTextFieldKind.CurrentDate => (run.FieldPrefix ?? string.Empty) + DateTimeOffset.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + (run.FieldSuffix ?? string.Empty),
                        _ => (run.FieldPrefix ?? string.Empty) + run.Text + (run.FieldSuffix ?? string.Empty),
                    };
                    var font = GetFont(run.FontFamily ?? _theme.BodyFont, Math.Min(run.FontSize ?? _theme.BaseFontSize, _theme.BaseFontSize * 0.88), run.Bold, run.Italic);
                    var width = gfx.MeasureString(text, font).Width;
                    pieces.Add((text, font, BrushFor(run.Color ?? _theme.MutedTextColor), width));
                    total += width;
                }

                var x = paragraph.Alignment switch
                {
                    ScribeTextAlignment.Center => _contentLeft + Math.Max(0, (ContentWidth - total) / 2),
                    ScribeTextAlignment.Right => _contentRight - total,
                    _ => _contentLeft,
                };
                foreach (var (text, font, brush, width) in pieces)
                {
                    gfx.DrawString(text, font, brush, new XRect(x, y, width + 2, _theme.BaseFontSize * 1.5), XStringFormats.TopLeft);
                    x += width;
                }
            }
            else if (block is ScribeImage image)
            {
                var displayHeight = Math.Min(bandHeight - 2, isHeader ? 24 : 22);
                var displayWidth = displayHeight * 3;
                var x = image.Alignment switch
                {
                    ScribeTextAlignment.Left => _contentLeft,
                    ScribeTextAlignment.Right => _contentRight - displayWidth,
                    _ => _contentLeft + (ContentWidth - displayWidth) / 2,
                };
                using var ximage = LoadXImage(image);
                gfx.DrawImage(ximage, x, bandTop + 1, displayWidth, displayHeight);
            }
        }
    }

    private void DrawWatermark(XGraphics gfx)
    {
        if (_document.Watermark is not { } watermark)
        {
            return;
        }

        if (watermark.ImageData is { Length: > 0 })
        {
            AddWarning("SCRIBE-PDF-IMAGE-WATERMARK", "Image watermarks are not supported by the PDF renderer; only text watermarks are drawn.", nameof(ScribeWatermark), "skipped");
            return;
        }

        if (string.IsNullOrEmpty(watermark.Text))
        {
            return;
        }

        var font = GetFont(_theme.HeadingFont, Math.Min(watermark.FontSize, Math.Max(24, _pageWidth * 0.12)), bold: true);
        var alpha = (byte)Math.Clamp((int)Math.Round(watermark.Opacity * 255), 0, 255);
        var state = gfx.Save();
        gfx.TranslateTransform(_pageWidth / 2, _pageHeight / 2);
        gfx.RotateTransform(-watermark.Angle);
        var width = gfx.MeasureString(watermark.Text, font).Width + 20;
        gfx.DrawString(watermark.Text, font, new XSolidBrush(ToXColor(watermark.Color, alpha)), new XRect(-width / 2, -font.Size, width, font.Size * 2), XStringFormats.Center);
        gfx.Restore(state);
    }
}
