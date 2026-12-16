using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Sunmeat.Scribe;

internal static class MarkdownPackage
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        ScribeRendererRegistry.Register(new MarkdownRenderer());
    }
}

internal sealed class MarkdownRenderer : IScribeRenderer
{
    public ScribeFormat Format => ScribeFormat.Markdown;

    public ScribeFormatCapabilities Capabilities => ScribeFormats.GetCapabilities(Format);

    public async ValueTask<ScribeRenderResult> RenderAsync(ScribeDocument document, Stream destination, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        var (markdown, warnings) = MarkdownDocumentWriter.Build(document, options);
        var bytes = new UTF8Encoding(false).GetBytes(markdown);
        await destination.WriteAsync(bytes.AsMemory(), cancellationToken).ConfigureAwait(false);
        return new ScribeRenderResult(Format, warnings, null, bytes.Length);
    }
}

internal static class MarkdownDocumentWriter
{
    internal static (string Markdown, IReadOnlyList<ScribeWarning> Warnings) Build(ScribeDocument document, ScribeRenderOptions options)
    {
        var writer = new Writer(document, options);
        return (writer.Write(), writer.Warnings);
    }

    private sealed class Writer
    {
        private readonly ScribeDocument _document;
        private readonly ScribeRenderOptions _options;
        private readonly StringBuilder _output = new();
        private readonly HashSet<string> _reported = new(StringComparer.Ordinal);
        private readonly IReadOnlyList<ScribeHeadingEntry> _outline;
        private int _headingIndex;

        internal Writer(ScribeDocument document, ScribeRenderOptions options)
        {
            _document = document;
            _options = options;
            _outline = ScribeOutline.Build(document);
        }

        internal List<ScribeWarning> Warnings { get; } = [];

        internal string Write()
        {
            if (_document.Watermark is not null)
            {
                Warn("SCRIBE-MD-WATERMARK", "Markdown cannot represent watermarks; the watermark was omitted.", nameof(ScribeWatermark), "omitted");
            }

            if (!_document.Header.IsEmpty)
            {
                Warn("SCRIBE-MD-HEADER", "Markdown has no page headers; the header was omitted.", nameof(ScribeHeaderFooter), "omitted");
            }

            if (!_document.Footer.IsEmpty)
            {
                Warn("SCRIBE-MD-FOOTER", "Markdown has no page footers or page numbers; the footer was omitted.", nameof(ScribeHeaderFooter), "omitted");
            }

            foreach (var section in _document.Sections)
            {
                foreach (var block in section.Blocks)
                {
                    WriteBlock(block);
                }
            }

            var text = _output.ToString().TrimEnd() + "\n";
            if (_options.Unsupported == ScribeUnsupportedBehavior.Strict && Warnings.Count > 0)
            {
                throw new ScribeUnsupportedException(Warnings[0].Message, Warnings);
            }

            return text;
        }

        private void Warn(string code, string message, string? elementType, string? strategy)
        {
            var key = code + "|" + elementType;
            if (_reported.Add(key))
            {
                Warnings.Add(new ScribeWarning(code, message, elementType, strategy));
            }
        }

        private void Separate()
        {
            if (_output.Length > 0 && !_output.ToString().EndsWith("\n\n", StringComparison.Ordinal))
            {
                if (_output.Length > 0 && _output[^1] != '\n')
                {
                    _output.Append('\n');
                }

                _output.Append('\n');
            }
        }

        private void WriteBlock(ScribeBlock block)
        {
            switch (block)
            {
                case ScribeHeading heading:
                    var entry = _outline[_headingIndex++];
                    Separate();
                    _output.Append('#', heading.Level).Append(' ').Append(EscapeInlineText(heading.Text)).Append('\n');
                    break;
                case ScribeParagraph paragraph:
                    if (paragraph.Alignment != ScribeTextAlignment.Left || paragraph.Color is not null || paragraph.SpaceAfter is not null)
                    {
                        Warn("SCRIBE-MD-PARAGRAPH-FORMAT", "Markdown cannot represent paragraph color, spacing or alignment; text was preserved without that formatting.", nameof(ScribeParagraph), "formatting-loss");
                    }

                    Separate();
                    _output.Append(RenderRuns(paragraph.Runs)).Append('\n');
                    break;
                case ScribeList list:
                    WriteList(list);
                    break;
                case ScribeBlockQuote quote:
                    Separate();
                    foreach (var line in RenderRuns(quote.Runs).Split('\n'))
                    {
                        _output.Append("> ").Append(line).Append('\n');
                    }

                    if (!string.IsNullOrWhiteSpace(quote.Attribution))
                    {
                        _output.Append(">\n> — ").Append(EscapeInlineText(quote.Attribution!)).Append('\n');
                    }

                    break;
                case ScribeCodeBlock code:
                    Separate();
                    var language = SafeInfoString(code.Language);
                    if (code.ShowLineNumbers)
                    {
                        Warn("SCRIBE-MD-CODE-LINES", "Markdown fenced code blocks do not support line numbers; they were omitted.", nameof(ScribeCodeBlock), "formatting-loss");
                    }

                    if (code.DarkTheme)
                    {
                        Warn("SCRIBE-MD-CODE-THEME", "Markdown code block colors are determined by the viewer; the requested dark code theme was omitted.", nameof(ScribeCodeBlock), "formatting-loss");
                    }

                    var fence = code.Code.Contains("```", StringComparison.Ordinal) ? "~~~~" : "```";
                    _output.Append(fence).Append(language).Append('\n').Append(code.Code.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n'));
                    if (!code.Code.EndsWith('\n'))
                    {
                        _output.Append('\n');
                    }

                    _output.Append(fence).Append('\n');
                    break;
                case ScribeTable table:
                    WriteTable(table);
                    break;
                case ScribeImage image:
                    WriteImage(image);
                    break;
                case ScribeChartBlock chart:
                    if (_options.Unsupported == ScribeUnsupportedBehavior.Fallback)
                    {
                        Warn("SCRIBE-MD-CHART", "Markdown has no native charts; the SVG chart was embedded as a data-URI image.", nameof(ScribeChartBlock), "data-uri-image");
                        Separate();
                        _output.Append("![Chart](data:image/svg+xml;base64,")
                            .Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(ScribeCharts.RenderSvg(chart.Chart)))).Append(")\n");
                    }
                    else
                    {
                        Warn("SCRIBE-MD-CHART", "Markdown has no native chart support; the chart was omitted. Use Fallback mode to embed it as a data-URI image.", nameof(ScribeChartBlock), "omitted");
                    }

                    break;
                case ScribeQrCode qr:
                case ScribeBarcode:
                    if (_options.Unsupported == ScribeUnsupportedBehavior.Fallback)
                    {
                        var data = block is ScribeQrCode qrCode ? ScribeBarcodes.GenerateQr(qrCode.Data).ToPng(2) : ScribeBarcodes.GenerateBarcode((ScribeBarcode)block).ToPng(2);
                        Warn("SCRIBE-MD-BARCODE", "Markdown has no native barcode support; a PNG data-URI image was embedded in fallback mode.", block.GetType().Name, "data-uri-image");
                        Separate();
                        _output.Append("![").Append(block is ScribeQrCode ? "QR code" : "Barcode").Append("](data:image/png;base64,").Append(Convert.ToBase64String(data)).Append(")\n");
                    }
                    else
                    {
                        Warn("SCRIBE-MD-BARCODE", "Markdown has no native barcode support; the code was omitted.", block.GetType().Name, "omitted");
                    }

                    break;
                case ScribeMetricCards metrics:
                    Warn("SCRIBE-MD-METRICS", "Summary cards were rendered as a Markdown table of label and value pairs.", nameof(ScribeMetricCards), "table");
                    Separate();
                    _output.Append("| Metric | Value |\n| --- | --- |\n");
                    foreach (var metric in metrics.Metrics)
                    {
                        _output.Append("| ").Append(EscapeTableCell(metric.Label)).Append(" | ").Append(EscapeTableCell(metric.Value + (string.IsNullOrEmpty(metric.Hint) ? string.Empty : " — " + metric.Hint))).Append(" |\n");
                    }

                    break;
                case ScribeTableOfContents toc:
                    var entries = _outline.Where(entry => entry.Level <= toc.MaxLevel).ToArray();
                    if (entries.Length == 0)
                    {
                        break;
                    }

                    Separate();
                    _output.Append("## ").Append(toc.Title ?? "Contents").Append("\n\n");
                    foreach (var tocEntry in entries)
                    {
                        _output.Append("- [").Append(EscapeInlineText(tocEntry.Text)).Append("](#").Append(tocEntry.Anchor).Append(")\n");
                    }

                    break;
                case ScribePageBreak:
                    if (_options.Unsupported == ScribeUnsupportedBehavior.Fallback)
                    {
                        Warn("SCRIBE-MD-PAGEBREAK", "Markdown has no page breaks; a horizontal rule was emitted as a fallback.", nameof(ScribePageBreak), "horizontal-rule");
                        Separate();
                        _output.Append("---\n");
                    }
                    else
                    {
                        Warn("SCRIBE-MD-PAGEBREAK", "Markdown has no page breaks; the break was omitted.", nameof(ScribePageBreak), "omitted");
                    }

                    break;
                case ScribeHorizontalRule:
                    Separate();
                    _output.Append("---\n");
                    break;
                case ScribeCustomBlock custom:
                    Warn("SCRIBE-MD-CUSTOM", $"Custom block '{custom.Name}' has no Markdown representation and was omitted.", nameof(ScribeCustomBlock), "omitted");
                    break;
                default:
                    Warn("SCRIBE-MD-UNKNOWN", $"Block {block.GetType().Name} has no Markdown representation and was omitted.", block.GetType().Name, "omitted");
                    break;
            }
        }

        private void WriteList(ScribeList list)
        {
            if (list.Items.Count == 0)
            {
                return;
            }

            Separate();
            var index = 1;
            foreach (var item in list.Items)
            {
                var level = Math.Clamp(item.Level, 0, 5);
                _output.Append(' ', level * 2);
                if (list.Checklist)
                {
                    _output.Append(item.IsChecked ? "- [x] " : "- [ ] ");
                }
                else if (list.Ordered)
                {
                    _output.Append(index++.ToString(CultureInfo.InvariantCulture)).Append(". ");
                }
                else
                {
                    _output.Append("- ");
                }

                _output.Append(EscapeInlineText(item.Text)).Append('\n');
            }
        }

        private void WriteTable(ScribeTable table)
        {
            if (table.Columns.Count == 0)
            {
                return;
            }

            if (table.Searchable || table.Sortable || table.Filterable || table.Paginate)
            {
                Warn("SCRIBE-MD-TABLE-INTERACTIVE", "Markdown tables are static; search, sorting, filters and pagination were omitted.", nameof(ScribeTable), "formatting-loss");
            }

            if (table.AlternatingRows || !table.ShowBorders || table.HeaderStyle != ScribeStyle.Bold || table.RepeatHeader == false)
            {
                Warn("SCRIBE-MD-TABLE-STYLE", "Markdown tables use the renderer's fixed styling; custom borders, alternating rows and header styles were omitted.", nameof(ScribeTable), "formatting-loss");
            }

            Separate();
            if (!string.IsNullOrWhiteSpace(table.Caption))
            {
                _output.Append("**").Append(EscapeInlineText(table.Caption!)).Append("**\n\n");
            }

            _output.Append('|');
            foreach (var column in table.Columns)
            {
                _output.Append(' ').Append(EscapeTableCell(column.Header)).Append(" |");
            }

            _output.Append('\n').Append('|');
            foreach (var column in table.Columns)
            {
                _output.Append(column.Alignment switch
                {
                    ScribeTextAlignment.Center => " :---: |",
                    ScribeTextAlignment.Right => " ---: |",
                    _ => " --- |",
                });
            }

            _output.Append('\n');
            foreach (var row in table.Rows)
            {
                _output.Append('|');
                for (var i = 0; i < table.Columns.Count; i++)
                {
                    var cell = i < row.Cells.Count ? row.Cells[i] : new ScribeTableCell();
                    if (cell.BackgroundColor is not null || cell.TextColor is not null || cell.Bold is not null || cell.Italic is not null)
                    {
                        Warn("SCRIBE-MD-TABLE-CELL-STYLE", "Inline table cell styles (colors and emphasis) were omitted in Markdown.", nameof(ScribeTable), "formatting-loss");
                    }

                    var text = cell.Image is not null ? cell.Image.AltText ?? cell.Image.Caption ?? "[image]" : cell.Text;
                    if (cell.Text.Contains('\n') || cell.Text.Contains('|'))
                    {
                        text = text.Replace("\r\n", " ", StringComparison.Ordinal).Replace('\n', ' ').Replace('\r', ' ').Replace("|", "\\|", StringComparison.Ordinal);
                    }

                    _output.Append(' ').Append(EscapeTableCell(text)).Append(" |");
                }

                _output.Append('\n');
            }
        }

        private void WriteImage(ScribeImage image)
        {
            var alt = EscapeAltText(image.AltText ?? image.Caption ?? "Image");
            if (image.Width is not null || image.Height is not null || image.Alignment != ScribeTextAlignment.Center || !string.IsNullOrEmpty(image.Caption) || image.AltText is not null && image.Caption is not null)
            {
                Warn("SCRIBE-MD-IMAGE-OPTIONS", "Markdown cannot control image dimensions, alignment or captions; some presentation options were omitted.", nameof(ScribeImage), "formatting-loss");
            }

            Separate();
            _output.Append("![").Append(alt).Append("](data:").Append(image.MediaType).Append(";base64,").Append(Convert.ToBase64String(image.Data)).Append(")\n");
            if (!string.IsNullOrWhiteSpace(image.Caption))
            {
                _output.Append('\n').Append('*').Append(EscapeInlineText(image.Caption!)).Append("*\n");
            }
        }

        private string RenderRuns(IReadOnlyList<ScribeTextRun> runs)
        {
            var builder = new StringBuilder();
            foreach (var run in runs)
            {
                if (run.Field != ScribeTextFieldKind.None)
                {
                    continue;
                }

                if (run.Color is not null || run.FontFamily is not null || run.FontSize is not null)
                {
                    Warn("SCRIBE-MD-RUN-FORMAT", "Custom text color, font family and font size are not representable in Markdown and were omitted.", nameof(ScribeTextRun), "formatting-loss");
                }

                var text = run.IsCode ? "`" + run.Text.Replace("`", "``", StringComparison.Ordinal) + "`" : EscapeInlineText(run.Text);
                if (run.Bold)
                {
                    text = "**" + text + "**";
                }

                if (run.Italic)
                {
                    text = "*" + text + "*";
                }

                if (run.Strikethrough)
                {
                    text = "~~" + text + "~~";
                }

                if (run.Underline)
                {
                    if (_options.NuGetCompatibleMarkdown)
                    {
                        Warn("SCRIBE-MD-UNDERLINE", "Underline requires HTML, which is disabled in NuGet-compatible Markdown; the underline was omitted.", nameof(ScribeTextRun), "plain-text");
                    }
                    else
                    {
                        Warn("SCRIBE-MD-UNDERLINE", "Underline was rendered with inline HTML <u> tags. Use NuGet-compatible mode to avoid raw HTML.", nameof(ScribeTextRun), "inline-html");
                        text = "<u>" + text + "</u>";
                    }
                }

                if (!string.IsNullOrEmpty(run.Link))
                {
                    text = "[" + text + "](" + run.Link!.Replace(")", "%29", StringComparison.Ordinal).Replace(" ", "%20", StringComparison.Ordinal) + ")";
                }

                builder.Append(text);
            }

            return builder.ToString();
        }

        private static string EscapeInlineText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(text.Length + 8);
            for (var i = 0; i < text.Length; i++)
            {
                var ch = text[i];
                if (ch is '\\' or '`' or '*' or '_' or '[' or ']' or '<' or '>')
                {
                    builder.Append('\\').Append(ch);
                }
                else if (ch == '|')
                {
                    builder.Append("\\|");
                }
                else if (ch == '\n')
                {
                    builder.Append("  \n");
                }
                else if (ch == '\r')
                {
                    continue;
                }
                else if (ch == '#' && (i == 0 || text[i - 1] == ' '))
                {
                    builder.Append("\\#");
                }
                else if ((ch == '-' || ch == '+' || ch == '=') && (i == 0 || text[i - 1] == '\n'))
                {
                    builder.Append('\\').Append(ch);
                }
                else
                {
                    builder.Append(ch);
                }
            }

            return builder.ToString();
        }

        private static string EscapeTableCell(string text) => text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("|", "\\|", StringComparison.Ordinal).Replace("\r\n", " ", StringComparison.Ordinal).Replace('\n', ' ').Replace('\r', ' ');

        private static string EscapeAltText(string text) => text.Replace("[", "\\[", StringComparison.Ordinal).Replace("]", "\\]", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Replace("\r", " ", StringComparison.Ordinal);

        private static string SafeInfoString(string? language)
        {
            if (string.IsNullOrWhiteSpace(language))
            {
                return string.Empty;
            }

            var safe = new string(language.Trim().Where(ch => char.IsAsciiLetterOrDigit(ch) || ch is '+' or '#' or '-' or '_' or '.').ToArray());
            return safe.Length > 24 ? safe[..24] : safe;
        }
    }
}
