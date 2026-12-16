using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using SkiaSharp;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace Sunmeat.Scribe;

internal static class WordPackage
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        ScribeRendererRegistry.Register(new WordRenderer());
    }
}

internal sealed class WordRenderer : IScribeRenderer
{
    public ScribeFormat Format => ScribeFormat.Docx;

    public ScribeFormatCapabilities Capabilities => ScribeFormats.GetCapabilities(Format);

    public ValueTask<ScribeRenderResult> RenderAsync(ScribeDocument document, Stream destination, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (bytes, warnings) = WordDocumentWriter.Write(document, options, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        destination.Write(bytes, 0, bytes.Length);
        return ValueTask.FromResult(new ScribeRenderResult(Format, warnings, null, bytes.Length));
    }
}

internal sealed class WordDocumentWriter
{
    private readonly ScribeDocument _document;
    private readonly ScribeRenderOptions _options;
    private readonly CancellationToken _cancellationToken;
    private readonly List<ScribeWarning> _warnings = [];
    private readonly ScribeTheme _theme;
    private readonly IReadOnlyList<ScribeHeadingEntry> _outline;
    private readonly Dictionary<string, string> _anchorToBookmark;
    private MainDocumentPart _main = null!;
    private int _nextDocPrId = 1;
    private int _nextBookmarkId = 1;
    private int _headingCounter;
    private string _defaultTitle;
    private double _contentWidthPt;
    private double _contentHeightPt;
    private const double EmuPerPoint = 12700;

    private WordDocumentWriter(ScribeDocument document, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        _document = document;
        _options = options;
        _cancellationToken = cancellationToken;
        _theme = document.Theme;
        _outline = ScribeOutline.Build(document);
        _anchorToBookmark = _outline.ToDictionary(entry => entry.Anchor, entry => entry.WordBookmark, StringComparer.Ordinal);
        _defaultTitle = document.Metadata.Title ?? document.Blocks.OfType<ScribeHeading>().FirstOrDefault()?.Text ?? "Document";
    }

    internal static (byte[] Bytes, IReadOnlyList<ScribeWarning> Warnings) Write(ScribeDocument document, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        var writer = new WordDocumentWriter(document, options, cancellationToken);
        return writer.Render();
    }

    private (byte[] Bytes, IReadOnlyList<ScribeWarning> Warnings) Render()
    {
        using var memory = new MemoryStream();
        using (var package = WordprocessingDocument.Create(memory, WordprocessingDocumentType.Document))
        {
            BuildPackage(package);
        }

        if (_options.Unsupported == ScribeUnsupportedBehavior.Strict && _warnings.Count > 0)
        {
            throw new ScribeUnsupportedException(_warnings[0].Message, _warnings);
        }

        return (memory.ToArray(), _warnings);
    }

    private void BuildPackage(WordprocessingDocument package)
    {
        _main = package.AddMainDocumentPart();
        var body = new W.Body();
        _main.Document = new W.Document(body);
        _contentWidthPt = _document.Page.EffectiveWidth - _document.Page.Margins.Left - _document.Page.Margins.Right;
        _contentHeightPt = _document.Page.EffectiveHeight - _document.Page.Margins.Top - _document.Page.Margins.Bottom;

        AddStyles(_main, _theme);
        AddNumbering(_main);
        AddSettingsIfNeeded(_main);
        ApplyMetadata(package);

        foreach (var section in _document.Sections)
        {
            foreach (var block in section.Blocks)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                if (block is ScribeParagraph paragraph)
                {
                    body.AppendChild(CreateParagraph(paragraph));
                }
                else if (block is ScribeHeading heading)
                {
                    body.AppendChild(CreateHeading(heading));
                }
                else if (block is ScribeTable table)
                {
                    body.AppendChild(CreateTable(table));
                    body.AppendChild(new W.Paragraph());
                }
                else if (block is ScribeImage image)
                {
                    body.AppendChild(CreateImageParagraph(image));
                }
                else if (block is ScribeMetricCards cards)
                {
                    AppendMetrics(body, cards);
                }
                else if (block is ScribePageBreak)
                {
                    body.AppendChild(new W.Paragraph(new W.Run(new W.Break { Type = W.BreakValues.Page })));
                }
                else if (block is ScribeHorizontalRule)
                {
                    body.AppendChild(new W.Paragraph(new W.ParagraphProperties(new W.ParagraphBorders(new W.BottomBorder { Val = W.BorderValues.Single, Size = 6, Color = _theme.BorderColor.ToHex().TrimStart('#') }))));
                }
                else if (block is ScribeTableOfContents toc)
                {
                    if (!string.IsNullOrWhiteSpace(toc.Title))
                    {
                        body.AppendChild(new W.Paragraph(new W.ParagraphProperties(new W.ParagraphStyleId { Val = "Heading2" }), new W.Run(new W.Text(toc.Title) { Space = SpaceProcessingModeValues.Preserve })));
                    }

                    body.AppendChild(CreateTocParagraph(toc));
                }
                else if (block is ScribeCodeBlock code)
                {
                    AppendCodeBlock(body, code);
                }
                else if (block is ScribeList list)
                {
                    AppendList(body, list);
                }
                else if (block is ScribeBlockQuote quote)
                {
                    body.AppendChild(CreateQuoteParagraph(quote));
                }
                else if (block is ScribeChartBlock chart)
                {
                    var png = ScribeCharts.RenderPng(chart.Chart, 2.0);
                    body.AppendChild(CreateImageParagraph(new ScribeImage(png, "image/png")
                    {
                        Width = Math.Min(chart.Chart.Width, _contentWidthPt),
                        AltText = string.IsNullOrEmpty(chart.Chart.Title) ? "Chart" : chart.Chart.Title,
                    }));
                }
                else if (block is ScribeQrCode qr)
                {
                    var qrImage = ScribeBarcodes.CreateQrImage(qr);
                    body.AppendChild(CreateImageParagraph(qrImage with { Width = Math.Min(qr.Size, _contentWidthPt), Height = Math.Min(qr.Size, _contentWidthPt) }));
                }
                else if (block is ScribeBarcode barcode)
                {
                    var generated = ScribeBarcodes.GenerateBarcode(barcode);
                    var png = generated.ToPng(3);
                    body.AppendChild(CreateImageParagraph(new ScribeImage(png, "image/png")
                    {
                        Width = Math.Min(barcode.Width, _contentWidthPt),
                        AltText = "Barcode " + barcode.Data,
                    }));
                    if (barcode.ShowText)
                    {
                        body.AppendChild(new W.Paragraph(new W.ParagraphProperties(new W.Justification { Val = W.JustificationValues.Center }), CreateTextRun(barcode.Data, size: _theme.BaseFontSize * 0.85)));
                    }
                }
                else if (block is ScribeCustomBlock custom)
                {
                    _warnings.Add(new ScribeWarning("SCRIBE-DOCX-CUSTOM-BLOCK", $"Custom block '{custom.Name}' has no DOCX renderer and was skipped.", nameof(ScribeCustomBlock), "skipped"));
                }
                else
                {
                    _warnings.Add(new ScribeWarning("SCRIBE-DOCX-UNKNOWN-BLOCK", $"Block {block.GetType().Name} is not supported by the DOCX renderer and was skipped.", block.GetType().Name, "skipped"));
                }
            }
        }

        if (_document.Watermark is not null)
        {
            _warnings.Add(new ScribeWarning("SCRIBE-DOCX-WATERMARK", "Wordprocessing watermarks are not implemented in this release; the requested watermark was not written.", nameof(ScribeWatermark), "skipped"));
        }

        body.AppendChild(CreateSectionProperties());
    }

    private void ApplyMetadata(WordprocessingDocument package)
    {
        if (!_options.IncludeDocumentMetadata)
        {
            return;
        }

        var core = package.PackageProperties;
        var metadata = _document.Metadata;
        if (!string.IsNullOrEmpty(metadata.Title)) { core.Title = metadata.Title; }
        if (!string.IsNullOrEmpty(metadata.Author)) { core.Creator = metadata.Author; }
        if (!string.IsNullOrEmpty(metadata.Subject)) { core.Subject = metadata.Subject; }
        if (!string.IsNullOrEmpty(metadata.Description)) { core.Description = metadata.Description; }
        if (metadata.Keywords.Count > 0) { core.Keywords = string.Join("; ", metadata.Keywords); }
        if (!string.IsNullOrEmpty(metadata.Language)) { core.Language = metadata.Language; }
        if (metadata.CreatedAt.HasValue) { core.Created = metadata.CreatedAt.Value.LocalDateTime; }
        if (metadata.ModifiedAt.HasValue) { core.Modified = metadata.ModifiedAt.Value.LocalDateTime; }
        core.Creator = core.Creator ?? string.Empty;
    }

    private W.SectionProperties CreateSectionProperties()
    {
        var section = new W.SectionProperties();
        var header = _document.Header;
        var footer = _document.Footer;
        if (!header.IsEmpty)
        {
            if (header.OddPagesOnly || header.EvenPagesOnly)
            {
                var defaultId = AddHeaderPart(header.OddPagesOnly ? header : ScribeHeaderFooter.Empty, W.HeaderFooterValues.Default);
                var evenId = AddHeaderPart(header.EvenPagesOnly ? header : ScribeHeaderFooter.Empty, W.HeaderFooterValues.Even);
                section.AppendChild(new W.HeaderReference { Type = W.HeaderFooterValues.Default, Id = defaultId });
                section.AppendChild(new W.HeaderReference { Type = W.HeaderFooterValues.Even, Id = evenId });
            }
            else
            {
                var id = AddHeaderPart(header, W.HeaderFooterValues.Default);
                section.AppendChild(new W.HeaderReference { Type = W.HeaderFooterValues.Default, Id = id });
                if (!header.ShowOnFirstPage)
                {
                    var emptyId = AddHeaderPart(ScribeHeaderFooter.Empty, W.HeaderFooterValues.First);
                    section.AppendChild(new W.HeaderReference { Type = W.HeaderFooterValues.First, Id = emptyId });
                }
            }
        }

        if (!footer.IsEmpty)
        {
            if (footer.OddPagesOnly || footer.EvenPagesOnly)
            {
                var defaultId = AddFooterPart(footer.OddPagesOnly ? footer : ScribeHeaderFooter.Empty, W.HeaderFooterValues.Default);
                var evenId = AddFooterPart(footer.EvenPagesOnly ? footer : ScribeHeaderFooter.Empty, W.HeaderFooterValues.Even);
                section.AppendChild(new W.FooterReference { Type = W.HeaderFooterValues.Default, Id = defaultId });
                section.AppendChild(new W.FooterReference { Type = W.HeaderFooterValues.Even, Id = evenId });
            }
            else
            {
                var id = AddFooterPart(footer, W.HeaderFooterValues.Default);
                section.AppendChild(new W.FooterReference { Type = W.HeaderFooterValues.Default, Id = id });
                if (!footer.ShowOnFirstPage)
                {
                    var emptyId = AddFooterPart(ScribeHeaderFooter.Empty, W.HeaderFooterValues.First);
                    section.AppendChild(new W.FooterReference { Type = W.HeaderFooterValues.First, Id = emptyId });
                }
            }
        }

        if ((!header.IsEmpty && !header.ShowOnFirstPage && !header.OddPagesOnly && !header.EvenPagesOnly) ||
            (!footer.IsEmpty && !footer.ShowOnFirstPage && !footer.OddPagesOnly && !footer.EvenPagesOnly))
        {
            section.AppendChild(new W.TitlePage());
        }

        section.AppendChild(new W.PageSize { Width = TwipsUInt(_document.Page.EffectiveWidth), Height = TwipsUInt(_document.Page.EffectiveHeight), Orient = _document.Page.Orientation == ScribeOrientation.Landscape ? W.PageOrientationValues.Landscape : W.PageOrientationValues.Portrait });
        section.AppendChild(new W.PageMargin
        {
            Top = TwipsInt(_document.Page.Margins.Top),
            Right = TwipsUInt(_document.Page.Margins.Right),
            Bottom = TwipsInt(_document.Page.Margins.Bottom),
            Left = TwipsUInt(_document.Page.Margins.Left),
            Header = TwipsUInt(Math.Min(720, Math.Max(200, _document.Page.Margins.Top / 2))),
            Footer = TwipsUInt(Math.Min(720, Math.Max(200, _document.Page.Margins.Bottom / 2))),
            Gutter = 0U,
        });
        section.AppendChild(new W.Columns { Space = "720" });
        return section;
    }

    private string AddHeaderPart(ScribeHeaderFooter part, W.HeaderFooterValues type)
    {
        var headerPart = _main.AddNewPart<HeaderPart>();
        var header = new W.Header();
        if (part.Blocks.Count > 0)
        {
            AppendHeaderFooterContent(header, part);
        }

        if (header.ChildElements.Count == 0)
        {
            header.AppendChild(new W.Paragraph());
        }

        headerPart.Header = header;
        return _main.GetIdOfPart(headerPart);
    }

    private string AddFooterPart(ScribeHeaderFooter part, W.HeaderFooterValues type)
    {
        var footerPart = _main.AddNewPart<FooterPart>();
        var footer = new W.Footer();
        if (part.Blocks.Count > 0)
        {
            AppendHeaderFooterContent(footer, part);
        }

        if (footer.ChildElements.Count == 0)
        {
            footer.AppendChild(new W.Paragraph());
        }

        footerPart.Footer = footer;
        return _main.GetIdOfPart(footerPart);
    }

    private void AppendHeaderFooterContent(OpenXmlCompositeElement container, ScribeHeaderFooter part)
    {
        foreach (var block in part.Blocks)
        {
            if (block is ScribeParagraph paragraph)
            {
                var p = new W.Paragraph();
                var pPr = new W.ParagraphProperties(new W.ParagraphStyleId { Val = "Normal" });
                p.AppendChild(pPr);
                foreach (var run in paragraph.Runs)
                {
                    if (run.Field != ScribeTextFieldKind.None)
                    {
                        var smallSize = Math.Min(run.FontSize ?? _theme.BaseFontSize, _theme.BaseFontSize * 0.88);
                        if (!string.IsNullOrEmpty(run.FieldPrefix))
                        {
                            p.AppendChild(CreateTextRun(run.FieldPrefix, size: smallSize, color: run.Color?.ToHex() ?? _theme.MutedTextColor.ToHex(), headingFooter: true));
                        }

                        var fieldElement = CreateFieldElement(run);
                        if (fieldElement is not null) { p.AppendChild(fieldElement); }
                        if (!string.IsNullOrEmpty(run.FieldSuffix))
                        {
                            p.AppendChild(CreateTextRun(run.FieldSuffix, size: smallSize, color: run.Color?.ToHex() ?? _theme.MutedTextColor.ToHex(), headingFooter: true));
                        }

                        continue;
                    }

                    var element = CreateRunElement(run, headingFooter: true);
                    if (element is not null)
                    {
                        p.AppendChild(element);
                    }
                }

                if (p.Elements<W.Run>().Any() == false && p.Elements<W.SimpleField>().Any() == false)
                {
                    p.AppendChild(CreateTextRun(" ", forceFieldPlain: true));
                }

                container.AppendChild(p);
            }
            else if (block is ScribeImage image)
            {
                container.AppendChild(CreateImageParagraph(image, headerFooter: true));
            }
        }
    }

    // ---------- Runs and paragraphs ----------

    private W.Run CreateTextRun(string text, bool bold = false, bool italic = false, bool underline = false, bool strike = false, bool code = false, string? color = null, string? family = null, double? size = null, bool headingFooter = false, bool forceFieldPlain = false)
    {
        var run = new W.Run();
        var props = new W.RunProperties();
        var fontFamily = family ?? (code ? _theme.MonospaceFont : _theme.BodyFont);
        props.AppendChild(new W.RunFonts { Ascii = fontFamily, HighAnsi = fontFamily, EastAsia = fontFamily, ComplexScript = fontFamily });
        if (bold) { props.AppendChild(new W.Bold()); }
        if (italic) { props.AppendChild(new W.Italic()); }
        if (strike) { props.AppendChild(new W.Strike()); }
        var actualColor = color ?? (code ? _theme.CodeTextColor.ToHex() : _theme.TextColor.ToHex());
        var hex = actualColor.StartsWith('#') ? actualColor : "#" + actualColor;
        props.AppendChild(new W.Color { Val = hex.TrimStart('#').ToUpperInvariant() });
        var fontSize = size ?? (code ? _theme.BaseFontSize * 0.9 : _theme.BaseFontSize);
        props.AppendChild(new W.FontSize { Val = HalfPoints(fontSize) });
        props.AppendChild(new W.FontSizeComplexScript { Val = HalfPoints(fontSize) });
        if (underline) { props.AppendChild(new W.Underline { Val = W.UnderlineValues.Single }); }
        run.AppendChild(props);
        var textValue = (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var lines = textValue.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) { run.AppendChild(new W.Break()); }
            if (lines[i].Length > 0)
            {
                run.AppendChild(new W.Text(lines[i]) { Space = SpaceProcessingModeValues.Preserve });
            }
        }

        return run;
    }

    private OpenXmlElement? CreateRunElement(ScribeTextRun run, bool headingFooter = false)
    {
        if (run.Field != ScribeTextFieldKind.None)
        {
            return CreateFieldElement(run);
        }

        var color = run.Color?.ToHex() ?? (run.Link is not null ? _theme.PrimaryColor.ToHex() : null);
        return CreateTextRun(run.Text, run.Bold, run.Italic, run.Underline || run.Link is not null, run.Strikethrough, run.IsCode, color, run.FontFamily, run.FontSize, headingFooter);
    }

    private W.SimpleField? CreateFieldElement(ScribeTextRun run)
    {
        var instruction = run.Field switch
        {
            ScribeTextFieldKind.PageNumber => " PAGE ",
            ScribeTextFieldKind.TotalPages => " NUMPAGES ",
            ScribeTextFieldKind.DocumentTitle => " TITLE ",
            ScribeTextFieldKind.CurrentDate => " DATE \\@ \"yyyy-MM-dd\" ",
            _ => null,
        };
        if (instruction is null)
        {
            return null;
        }

        var field = new W.SimpleField { Instruction = instruction };
        field.AppendChild(CreateTextRun(run.Field == ScribeTextFieldKind.TotalPages ? "1" : "1", size: Math.Min(run.FontSize ?? _theme.BaseFontSize * 0.88, _theme.BaseFontSize * 0.88), color: run.Color?.ToHex() ?? _theme.MutedTextColor.ToHex()));
        return field;
    }

    private W.Paragraph CreateParagraph(ScribeParagraph paragraph)
    {
        var p = new W.Paragraph();
        var properties = new W.ParagraphProperties(new W.ParagraphStyleId { Val = "Normal" });
        var justification = paragraph.Alignment switch
        {
            ScribeTextAlignment.Center => W.JustificationValues.Center,
            ScribeTextAlignment.Right => W.JustificationValues.Right,
            ScribeTextAlignment.Justify => W.JustificationValues.Both,
            _ => (W.JustificationValues?)null,
        };
        if (justification is not null)
        {
            // Spacing must precede justification in the OOXML paragraph property sequence.
        }

        if (paragraph.SpaceAfter.HasValue)
        {
            properties.AppendChild(new W.SpacingBetweenLines { After = Twips(paragraph.SpaceAfter.Value) });
        }

        if (justification is not null)
        {
            properties.AppendChild(new W.Justification { Val = justification });
        }

        p.AppendChild(properties);
        AppendRuns(p, paragraph.Runs);
        return p;
    }

    private void AppendRuns(OpenXmlCompositeElement paragraph, IReadOnlyList<ScribeTextRun> runs)
    {
        foreach (var run in runs)
        {
            if (!string.IsNullOrEmpty(run.Link))
            {
                try
                {
                    ScribeLinkGuard.Validate(run.Link!);
                }
                catch (ArgumentException ex)
                {
                    _warnings.Add(new ScribeWarning("SCRIBE-DOCX-BAD-LINK", $"A DOCX hyperlink was rendered as plain text: {ex.Message}", nameof(ScribeTextRun), "plain-text"));
                    var plain = CreateRunElement(run with { Link = null });
                    if (plain is not null) { paragraph.AppendChild(plain); }
                    continue;
                }

                var href = run.Link!;
                var hyperlink = new W.Hyperlink { History = true };
                if (href.StartsWith('#'))
                {
                    if (_anchorToBookmark.TryGetValue(href[1..], out var bookmark))
                    {
                        hyperlink.Anchor = bookmark;
                    }
                    else
                    {
                        _warnings.Add(new ScribeWarning("SCRIBE-DOCX-MISSING-ANCHOR", $"Internal link '{href}' does not match any heading anchor and was rendered as plain text.", nameof(ScribeTextRun), "plain-text"));
                        var plain = CreateRunElement(run with { Link = null });
                        if (plain is not null) { paragraph.AppendChild(plain); }
                        continue;
                    }
                }
                else
                {
                    var relationship = _main.AddHyperlinkRelationship(new Uri(href, UriKind.Absolute), true);
                    hyperlink.Id = relationship.Id;
                }

                var linkRun = CreateRunElement(run);
                if (linkRun is not null) { hyperlink.AppendChild(linkRun); }
                paragraph.AppendChild(hyperlink);
                continue;
            }

            var element = CreateRunElement(run);
            if (element is not null) { paragraph.AppendChild(element); }
        }
    }

    private W.Paragraph CreateHeading(ScribeHeading heading)
    {
        var entry = _headingCounter < _outline.Count ? _outline[_headingCounter] : null;
        _headingCounter++;
        var p = new W.Paragraph();
        p.AppendChild(new W.ParagraphProperties(new W.ParagraphStyleId { Val = "Heading" + heading.Level }));
        if (entry is not null)
        {
            var id = _nextBookmarkId++;
            p.AppendChild(new W.BookmarkStart { Id = id.ToString(CultureInfo.InvariantCulture), Name = entry.WordBookmark });
            p.AppendChild(new W.Run(new W.Text(heading.Text) { Space = SpaceProcessingModeValues.Preserve }));
            p.AppendChild(new W.BookmarkEnd { Id = id.ToString(CultureInfo.InvariantCulture) });
        }
        else
        {
            p.AppendChild(new W.Run(new W.Text(heading.Text) { Space = SpaceProcessingModeValues.Preserve }));
        }

        return p;
    }

    private W.Paragraph CreateQuoteParagraph(ScribeBlockQuote quote)
    {
        var p = new W.Paragraph();
        var properties = new W.ParagraphProperties(
            new W.ParagraphStyleId { Val = "Normal" },
            new W.ParagraphBorders(new W.LeftBorder { Val = W.BorderValues.Single, Size = 18, Space = 8, Color = _theme.AccentColor.ToHex().TrimStart('#') }),
            new W.Indentation { Left = "360" });
        p.AppendChild(properties);
        foreach (var run in quote.Runs)
        {
            p.AppendChild(CreateTextRun(run.Text, run.Bold, italic: true, run.Underline, run.Strikethrough, run.IsCode, _theme.MutedTextColor.ToHex(), run.FontFamily, run.FontSize));
        }

        if (!string.IsNullOrWhiteSpace(quote.Attribution))
        {
            p.AppendChild(new W.Run(new W.Break()));
            p.AppendChild(CreateTextRun("— " + quote.Attribution, italic: true, color: _theme.MutedTextColor.ToHex()));
        }

        return p;
    }

    private void AppendList(W.Body body, ScribeList list)
    {
        foreach (var item in list.Items)
        {
            var p = new W.Paragraph();
            var level = Math.Clamp(item.Level, 0, 8);
            var properties = new W.ParagraphProperties(new W.ParagraphStyleId { Val = "Normal" });
            if (list.Checklist)
            {
                properties.AppendChild(new W.Indentation { Left = ((level + 1) * 360).ToString(CultureInfo.InvariantCulture), Hanging = "240" });
                p.AppendChild(properties);
                p.AppendChild(CreateTextRun((item.IsChecked ? "☑ " : "☐ ") + item.Text));
            }
            else
            {
                properties.AppendChild(new W.NumberingProperties(new W.NumberingLevelReference { Val = level }, new W.NumberingId { Val = list.Ordered ? 2 : 1 }));
                properties.AppendChild(new W.SpacingBetweenLines { After = "80" });
                p.AppendChild(properties);
                p.AppendChild(CreateTextRun(item.Text));
            }

            body.AppendChild(p);
        }
    }

    private void AppendCodeBlock(W.Body body, ScribeCodeBlock code)
    {
        var lines = code.Code.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var lineNumber = 0;
        foreach (var line in lines)
        {
            lineNumber++;
            var p = new W.Paragraph();
            p.AppendChild(new W.ParagraphProperties(new W.ParagraphStyleId { Val = "Code" }, new W.KeepLines()));
            var text = code.ShowLineNumbers ? lineNumber.ToString(CultureInfo.InvariantCulture).PadLeft(3) + "  " + line : line;
            var run = new W.Run();
            var props = new W.RunProperties(
                new W.RunFonts { Ascii = _theme.MonospaceFont, HighAnsi = _theme.MonospaceFont, EastAsia = _theme.MonospaceFont, ComplexScript = _theme.MonospaceFont },
                new W.Color { Val = (code.DarkTheme ? "#F1F5F9" : _theme.CodeTextColor.ToHex()).TrimStart('#').ToUpperInvariant() },
                new W.FontSize { Val = HalfPoints(_theme.BaseFontSize * 1.7) });
            run.AppendChild(props);
            run.AppendChild(new W.Text(text.Length == 0 ? " " : text) { Space = SpaceProcessingModeValues.Preserve });
            p.AppendChild(run);
            if (code.DarkTheme)
            {
                p.ParagraphProperties?.AppendChild(new W.Shading { Val = W.ShadingPatternValues.Clear, Color = "auto", Fill = "1E1F29" });
            }

            body.AppendChild(p);
        }
    }

    private W.Paragraph CreateTocParagraph(ScribeTableOfContents toc)
    {
        var p = new W.Paragraph();
        p.AppendChild(new W.Run(new W.FieldChar { FieldCharType = W.FieldCharValues.Begin }, new W.FieldCode { Space = SpaceProcessingModeValues.Preserve, Text = $" TOC \\o \"1-{Math.Clamp(toc.MaxLevel, 1, 6)}\" \\h \\z \\u " }, new W.FieldChar { FieldCharType = W.FieldCharValues.Separate }));
        p.AppendChild(CreateTextRun("Right-click and choose Update Field to build the table of contents."));
        p.AppendChild(new W.Run(new W.FieldChar { FieldCharType = W.FieldCharValues.End }));
        return p;
    }

    // ---------- Images ----------

    private W.Paragraph CreateImageParagraph(ScribeImage image, bool headerFooter = false)
    {
        byte[] bytes;
        PartTypeInfo partType;
        int pixelWidth = 1, pixelHeight = 1;
        if (image.MediaType is "image/png" or "image/jpeg")
        {
            bytes = image.Data;
            partType = image.MediaType == "image/jpeg" ? ImagePartType.Jpeg : ImagePartType.Png;
            var info = image.MediaType == "image/jpeg" ? ReadJpegSize(image.Data) : ReadPngSize(image.Data);
            pixelWidth = info.Width;
            pixelHeight = info.Height;
        }
        else
        {
            using var bitmap = SKBitmap.Decode(image.Data) ?? throw new ScribeRenderException("An image could not be decoded for DOCX embedding.");
            pixelWidth = bitmap.Width;
            pixelHeight = bitmap.Height;
            using var skImage = SKImage.FromBitmap(bitmap);
            using var encoded = skImage.Encode(SKEncodedImageFormat.Png, 100);
            bytes = encoded.ToArray();
            partType = ImagePartType.Png;
        }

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

        if (!headerFooter)
        {
            if (width > _contentWidthPt)
            {
                height *= _contentWidthPt / width;
                width = _contentWidthPt;
            }

            var maxHeight = Math.Max(60, _contentHeightPt * 0.72);
            if (height > maxHeight)
            {
                width *= maxHeight / height;
                height = maxHeight;
            }
        }
        else
        {
            var maxHeaderHeight = 26.0;
            if (height > maxHeaderHeight)
            {
                width *= maxHeaderHeight / height;
                height = maxHeaderHeight;
            }
            else if (width > 150)
            {
                height *= 150 / width;
                width = 150;
            }
        }

        var imagePart = _main.AddImagePart(partType);
        using (var stream = new MemoryStream(bytes))
        {
            imagePart.FeedData(stream);
        }

        var relationshipId = _main.GetIdOfPart(imagePart);
        var cx = (long)Math.Round(width * EmuPerPoint);
        var cy = (long)Math.Round(height * EmuPerPoint);
        var docPrId = (uint)_nextDocPrId++;
        var drawing = new W.Drawing(
            new DW.Inline(
                new DW.Extent { Cx = cx, Cy = cy },
                new DW.EffectExtent { LeftEdge = 0, TopEdge = 0, RightEdge = 0, BottomEdge = 0 },
                new DW.DocProperties { Id = docPrId, Name = "Picture " + docPrId, Description = image.AltText ?? string.Empty },
                new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
                new A.Graphic(
                    new A.GraphicData(
                        new PIC.Picture(
                            new PIC.NonVisualPictureProperties(
                                new PIC.NonVisualDrawingProperties { Id = 0U, Name = "image" + docPrId + ".png" },
                                new PIC.NonVisualPictureDrawingProperties()),
                            new PIC.BlipFill(new A.Blip { Embed = relationshipId }, new A.SourceRectangle()),
                            new PIC.ShapeProperties(
                                new A.Transform2D(new A.Offset { X = 0L, Y = 0L }, new A.Extents { Cx = cx, Cy = cy }),
                                new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle })))
                    { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" })));
        var paragraph = new W.Paragraph();
        var pPr = new W.ParagraphProperties();
        if (!headerFooter)
        {
            var jc = image.Alignment switch
            {
                ScribeTextAlignment.Left => W.JustificationValues.Left,
                ScribeTextAlignment.Right => W.JustificationValues.Right,
                _ => W.JustificationValues.Center,
            };
            pPr.AppendChild(new W.Justification { Val = jc });
        }

        paragraph.AppendChild(pPr);
        paragraph.AppendChild(new W.Run(drawing));
        if (!headerFooter && !string.IsNullOrWhiteSpace(image.Caption))
        {
            paragraph.AppendChild(new W.Run(new W.Break()));
            paragraph.AppendChild(CreateTextRun(image.Caption!, italic: true, color: _theme.MutedTextColor.ToHex(), size: Math.Max(8, _theme.BaseFontSize * 0.85)));
        }
        else if (headerFooter && !string.IsNullOrWhiteSpace(image.Caption))
        {
            paragraph.AppendChild(new W.Run(new W.Break()));
            paragraph.AppendChild(CreateTextRun(image.Caption!, italic: true, color: _theme.MutedTextColor.ToHex(), size: 8, headingFooter: true));
        }

        return paragraph;
    }

    private static (int Width, int Height) ReadPngSize(byte[] data)
    {
        if (data.Length < 24) { return (1, 1); }
        var width = (data[16] << 24) | (data[17] << 16) | (data[18] << 8) | data[19];
        var height = (data[20] << 24) | (data[21] << 16) | (data[22] << 8) | data[23];
        return (Math.Max(1, width), Math.Max(1, height));
    }

    private static (int Width, int Height) ReadJpegSize(byte[] data)
    {
        var offset = 2;
        while (offset + 9 < data.Length)
        {
            if (data[offset] != 0xFF) { break; }
            var marker = data[offset + 1];
            if (marker is 0xD8 or 0x01 || marker is >= 0xD0 and <= 0xD7) { offset += 2; continue; }
            var length = (data[offset + 2] << 8) | data[offset + 3];
            if (length < 2) { break; }
            var isSof = marker is 0xC0 or 0xC1 or 0xC2 or 0xC3 or 0xC5 or 0xC6 or 0xC7 or 0xC9 or 0xCA or 0xCB or 0xCD or 0xCE or 0xCF;
            if (isSof && offset + 8 < data.Length)
            {
                return ((data[offset + 7] << 8) | data[offset + 8], (data[offset + 5] << 8) | data[offset + 6]);
            }

            offset += 2 + length;
        }

        return (1, 1);
    }

    // ---------- Tables ----------

    private W.Table CreateTable(ScribeTable table)
    {
        var columns = table.Columns;
        var wordTable = new W.Table();
        var widths = ComputeColumnWidthsTwips(table);
        var tableProperties = new W.TableProperties();
        tableProperties.AppendChild(new W.TableWidth { Width = ((long)(_contentWidthPt * 20)).ToString(CultureInfo.InvariantCulture), Type = W.TableWidthUnitValues.Dxa });
        var borders = new W.TableBorders();
        var borderColor = _theme.BorderColor.ToHex().TrimStart('#');
        foreach (var side in new[] { "top", "left", "bottom", "right", "insideH", "insideV" })
        {
            var border = new W.TopBorder { Val = table.ShowBorders ? W.BorderValues.Single : W.BorderValues.Nil, Size = 4U, Color = borderColor };
            switch (side)
            {
                case "top": borders.AppendChild(border); break;
                case "left": borders.AppendChild(new W.LeftBorder { Val = border.Val, Size = border.Size, Color = borderColor }); break;
                case "bottom": borders.AppendChild(new W.BottomBorder { Val = border.Val, Size = border.Size, Color = borderColor }); break;
                case "right": borders.AppendChild(new W.RightBorder { Val = border.Val, Size = border.Size, Color = borderColor }); break;
                case "insideH": borders.AppendChild(new W.InsideHorizontalBorder { Val = border.Val, Size = border.Size, Color = borderColor }); break;
                case "insideV": borders.AppendChild(new W.InsideVerticalBorder { Val = border.Val, Size = border.Size, Color = borderColor }); break;
            }
        }

        tableProperties.AppendChild(borders);
        tableProperties.AppendChild(new W.TableLayout { Type = W.TableLayoutValues.Fixed });
        tableProperties.AppendChild(new W.TableCellMarginDefault(
            new W.TopMargin { Width = "60", Type = W.TableWidthUnitValues.Dxa },
            new W.TableCellLeftMargin { Width = 100, Type = W.TableWidthValues.Dxa },
            new W.BottomMargin { Width = "60", Type = W.TableWidthUnitValues.Dxa },
            new W.TableCellRightMargin { Width = 100, Type = W.TableWidthValues.Dxa }));
        wordTable.AppendChild(tableProperties);
        var grid = new W.TableGrid();
        foreach (var width in widths)
        {
            grid.AppendChild(new W.GridColumn { Width = ((int)Math.Round(width)).ToString(CultureInfo.InvariantCulture) });
        }

        wordTable.AppendChild(grid);
        if (columns.Count > 0)
        {
            var headerRow = new W.TableRow(new W.TableRowProperties(new W.TableHeader(), new W.CantSplit()));
            for (var c = 0; c < columns.Count; c++)
            {
                headerRow.AppendChild(CreateTableCell(columns[c].Header, widths[c], true, false, columns[c].Alignment, _theme.TableHeaderBackground.ToHex().TrimStart('#'), _theme.TableHeaderText.ToHex().TrimStart('#'), true));
            }

            wordTable.AppendChild(headerRow);
        }

        for (var rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
        {
            var row = table.Rows[rowIndex];
            var wordRow = new W.TableRow(new W.TableRowProperties(new W.CantSplit()));
            for (var c = 0; c < columns.Count; c++)
            {
                var cell = c < row.Cells.Count ? row.Cells[c] : new ScribeTableCell();
                var background = cell.BackgroundColor ?? (row.IsTotal ? _theme.SurfaceColor : (table.AlternatingRows && rowIndex % 2 == 1 ? _theme.TableAlternatingRow : (ScribeColor?)null));
                var text = cell.Image is not null ? cell.Image.Caption ?? cell.Image.AltText ?? string.Empty : cell.Text;
                wordRow.AppendChild(CreateTableCell(text, widths[c], cell.Bold == true || row.IsTotal, cell.Italic == true, cell.Alignment ?? columns[c].Alignment, background?.ToHex().TrimStart('#'), cell.TextColor?.ToHex().TrimStart('#'), false));
            }

            wordTable.AppendChild(wordRow);
        }

        if (table.Rows.Count == 0 && !string.IsNullOrWhiteSpace(table.EmptyText) && columns.Count > 0)
        {
            wordTable.AppendChild(new W.TableRow(CreateTableCell(table.EmptyText!, widths.Sum(), false, true, ScribeTextAlignment.Left, null, null, false)));
        }

        return wordTable;
    }

    private W.TableCell CreateTableCell(string text, double widthTwips, bool bold, bool italic, ScribeTextAlignment alignment, string? backgroundHex, string? colorHex, bool header)
    {
        var cell = new W.TableCell();
        var properties = new W.TableCellProperties();
        properties.AppendChild(new W.TableCellWidth { Width = ((int)Math.Round(widthTwips)).ToString(CultureInfo.InvariantCulture), Type = W.TableWidthUnitValues.Dxa });
        if (backgroundHex is not null)
        {
            properties.AppendChild(new W.Shading { Val = W.ShadingPatternValues.Clear, Color = "auto", Fill = backgroundHex.TrimStart('#').ToUpperInvariant() });
        }

        properties.AppendChild(new W.TableCellVerticalAlignment { Val = W.TableVerticalAlignmentValues.Center });
        cell.AppendChild(properties);
        var p = new W.Paragraph();
        var pPr = new W.ParagraphProperties(new W.ParagraphStyleId { Val = "Normal" });
        var jc = alignment switch
        {
            ScribeTextAlignment.Center => W.JustificationValues.Center,
            ScribeTextAlignment.Right => W.JustificationValues.Right,
            _ => (W.JustificationValues?)null,
        };
        if (jc is not null) { pPr.AppendChild(new W.Justification { Val = jc }); }
        pPr.AppendChild(new W.SpacingBetweenLines { After = "0", Before = "0", Line = "248", LineRule = W.LineSpacingRuleValues.Auto });
        p.AppendChild(pPr);
        p.AppendChild(CreateTextRun(string.IsNullOrEmpty(text) ? " " : text, bold, italic, color: colorHex ?? (header ? _theme.TableHeaderText.ToHex() : _theme.TextColor.ToHex()), size: _theme.BaseFontSize * 0.92));
        cell.AppendChild(p);
        return cell;
    }

    private double[] ComputeColumnWidthsTwips(ScribeTable table)
    {
        var count = table.Columns.Count;
        var desired = new double[count];
        var total = 0.0;
        for (var c = 0; c < count; c++)
        {
            var maxChars = table.Columns[c].Header.Length;
            foreach (var row in table.Rows)
            {
                var cell = c < row.Cells.Count ? row.Cells[c] : null;
                if (cell is not null)
                {
                    maxChars = Math.Max(maxChars, Math.Min(46, cell.Text.Length));
                }
            }

            desired[c] = Math.Max(0.2, table.Columns[c].WidthWeight) * Math.Clamp(maxChars + 2, 8, 42);
            total += desired[c];
        }

        var result = new double[count];
        var contentWidthTwips = _contentWidthPt * 20;
        for (var c = 0; c < count; c++)
        {
            result[c] = total > 0 ? contentWidthTwips * desired[c] / total : contentWidthTwips / count;
        }

        return result;
    }

    private void AppendMetrics(W.Body body, ScribeMetricCards cards)
    {
        const int columnsPerRow = 4;
        for (var start = 0; start < cards.Metrics.Count; start += columnsPerRow)
        {
            var rowMetrics = cards.Metrics.Skip(start).Take(columnsPerRow).ToArray();
            var table = new W.Table();
            table.AppendChild(new W.TableProperties(new W.TableWidth { Width = "5000", Type = W.TableWidthUnitValues.Pct }, new W.TableBorders(
                new W.TopBorder { Val = W.BorderValues.Single, Size = 4U, Color = _theme.BorderColor.ToHex().TrimStart('#') },
                new W.LeftBorder { Val = W.BorderValues.Single, Size = 4U, Color = _theme.BorderColor.ToHex().TrimStart('#') },
                new W.BottomBorder { Val = W.BorderValues.Single, Size = 4U, Color = _theme.BorderColor.ToHex().TrimStart('#') },
                new W.RightBorder { Val = W.BorderValues.Single, Size = 4U, Color = _theme.BorderColor.ToHex().TrimStart('#') },
                new W.InsideHorizontalBorder { Val = W.BorderValues.Single, Size = 4U, Color = _theme.BorderColor.ToHex().TrimStart('#') },
                new W.InsideVerticalBorder { Val = W.BorderValues.Single, Size = 4U, Color = _theme.BorderColor.ToHex().TrimStart('#') })));
            var row = new W.TableRow();
            foreach (var metric in rowMetrics)
            {
                var cell = new W.TableCell(new W.TableCellProperties(new W.TableCellWidth { Width = "2500", Type = W.TableWidthUnitValues.Pct }, new W.Shading { Val = W.ShadingPatternValues.Clear, Color = "auto", Fill = _theme.SurfaceColor.ToHex().TrimStart('#') }));
                cell.AppendChild(new W.Paragraph(new W.ParagraphProperties(new W.SpacingBetweenLines { After = "0" }), CreateTextRun(metric.Label.ToUpperInvariant(), color: _theme.MutedTextColor.ToHex(), size: _theme.BaseFontSize * 0.72)));
                cell.AppendChild(new W.Paragraph(new W.ParagraphProperties(new W.SpacingBetweenLines { After = "0" }), CreateTextRun(metric.Value, bold: true, color: _theme.PrimaryColor.ToHex(), size: _theme.BaseFontSize * 1.5)));
                if (!string.IsNullOrWhiteSpace(metric.Hint))
                {
                    cell.AppendChild(new W.Paragraph(new W.ParagraphProperties(new W.SpacingBetweenLines { After = "0" }), CreateTextRun(metric.Hint!, color: _theme.MutedTextColor.ToHex(), size: _theme.BaseFontSize * 0.72)));
                }

                row.AppendChild(cell);
            }

            table.AppendChild(row);
            body.AppendChild(table);
            body.AppendChild(new W.Paragraph());
        }
    }

    private static string Twips(double points) => ((int)Math.Round(points * 20)).ToString(CultureInfo.InvariantCulture);

    private static string HalfPoints(double points) => ((int)Math.Max(2, Math.Round(points * 2, MidpointRounding.AwayFromZero))).ToString(CultureInfo.InvariantCulture);

    private static uint TwipsUInt(double points) => (uint)Math.Max(0, Math.Round(points * 20));

    private static int TwipsInt(double points) => (int)Math.Round(points * 20);

    // ---------- Styles, numbering, settings ----------

    private static void AddStyles(MainDocumentPart main, ScribeTheme theme)
    {
        var stylesPart = main.AddNewPart<StyleDefinitionsPart>();
        var styles = new W.Styles();
        var bodyFont = new W.RunFonts { Ascii = theme.BodyFont, HighAnsi = theme.BodyFont, EastAsia = theme.BodyFont, ComplexScript = theme.BodyFont };
        styles.AppendChild(new W.DocDefaults(
            new W.RunPropertiesDefault(new W.RunPropertiesBaseStyle(
                bodyFont,
                new W.Color { Val = theme.TextColor.ToHex().TrimStart('#') },
                new W.FontSize { Val = HalfPoints(theme.BaseFontSize) },
                new W.FontSizeComplexScript { Val = HalfPoints(theme.BaseFontSize) })),
            new W.ParagraphPropertiesDefault(new W.ParagraphPropertiesBaseStyle(new W.SpacingBetweenLines { After = Twips(theme.ParagraphSpacing), Line = ((int)(theme.LineHeight * 240)).ToString(CultureInfo.InvariantCulture), LineRule = W.LineSpacingRuleValues.Auto }))));

        styles.AppendChild(new W.Style(new W.StyleName { Val = "Normal" }, new W.PrimaryStyle())
        {
            Type = W.StyleValues.Paragraph,
            StyleId = "Normal",
            Default = true,
        });

        for (var level = 1; level <= 6; level++)
        {
            var scale = level switch { 1 => theme.H1Scale, 2 => theme.H2Scale, 3 => theme.H3Scale, 4 => theme.H4Scale, 5 => 1.0, _ => 0.95 };
            var size = theme.BaseFontSize * scale;
            var color = level <= 3 ? theme.PrimaryColor : theme.TextColor;
            var style = new W.Style
            {
                Type = W.StyleValues.Paragraph,
                StyleId = "Heading" + level,
            };
            style.AppendChild(new W.StyleName { Val = "heading " + level });
            style.AppendChild(new W.BasedOn { Val = "Normal" });
            style.AppendChild(new W.NextParagraphStyle { Val = "Normal" });
            style.AppendChild(new W.PrimaryStyle());
            style.AppendChild(new W.ParagraphProperties(
                new W.KeepNext(),
                new W.KeepLines(),
                new W.SpacingBetweenLines { Before = Twips(level == 1 ? 4 : 10), After = Twips(level == 1 ? 8 : 5), Line = ((int)(1.2 * 240)).ToString(CultureInfo.InvariantCulture), LineRule = W.LineSpacingRuleValues.Auto },
                new W.OutlineLevel { Val = level - 1 }));
            style.AppendChild(new W.RunProperties(
                new W.RunFonts { Ascii = theme.HeadingFont, HighAnsi = theme.HeadingFont, EastAsia = theme.HeadingFont, ComplexScript = theme.HeadingFont },
                new W.Bold(),
                new W.Color { Val = color.ToHex().TrimStart('#') },
                new W.FontSize { Val = HalfPoints(size) },
                new W.FontSizeComplexScript { Val = HalfPoints(size) }));
            styles.AppendChild(style);
        }

        var codeStyle = new W.Style
        {
            Type = W.StyleValues.Paragraph,
            StyleId = "Code",
        };
        codeStyle.AppendChild(new W.StyleName { Val = "Code" });
        codeStyle.AppendChild(new W.BasedOn { Val = "Normal" });
        codeStyle.AppendChild(new W.NextParagraphStyle { Val = "Code" });
        codeStyle.AppendChild(new W.ParagraphProperties(
            new W.Shading { Val = W.ShadingPatternValues.Clear, Color = "auto", Fill = theme.CodeBackground.ToHex().TrimStart('#') },
            new W.SpacingBetweenLines { Before = "0", After = "0", Line = "228", LineRule = W.LineSpacingRuleValues.Auto },
            new W.Indentation { Left = "120", Right = "120" }));
        codeStyle.AppendChild(new W.RunProperties(
            new W.RunFonts { Ascii = theme.MonospaceFont, HighAnsi = theme.MonospaceFont, EastAsia = theme.MonospaceFont, ComplexScript = theme.MonospaceFont },
            new W.Color { Val = theme.CodeTextColor.ToHex().TrimStart('#') },
            new W.FontSize { Val = HalfPoints(theme.BaseFontSize * 1.7) }));
        styles.AppendChild(codeStyle);
        stylesPart.Styles = styles;
    }

    private static void AddNumbering(MainDocumentPart main)
    {
        var numberingPart = main.AddNewPart<NumberingDefinitionsPart>();
        var numbering = new W.Numbering();
        foreach (var (abstractId, format, template) in new[] { (0, W.NumberFormatValues.Bullet, "•"), (1, W.NumberFormatValues.Decimal, "%1.") })
        {
            var abstractNum = new W.AbstractNum { AbstractNumberId = abstractId, MultiLevelType = new W.MultiLevelType { Val = W.MultiLevelValues.HybridMultilevel } };
            for (var level = 0; level < 9; level++)
            {
                var levelElement = new W.Level(
                    new W.StartNumberingValue { Val = 1 },
                    new W.NumberingFormat { Val = format },
                    new W.LevelText { Val = format == W.NumberFormatValues.Decimal ? $"%{level + 1}." : (level % 3 == 0 ? "•" : level % 3 == 1 ? "◦" : "▪") },
                    new W.LevelJustification { Val = W.LevelJustificationValues.Left },
                    new W.PreviousParagraphProperties(new W.Indentation { Left = ((level + 1) * 360).ToString(CultureInfo.InvariantCulture), Hanging = "360" }))
                { LevelIndex = level };
                if (format == W.NumberFormatValues.Bullet)
                {
                    var runFonts = new W.RunFonts { Ascii = themeFontOrDefault(main), HighAnsi = themeFontOrDefault(main) };
                    levelElement.AppendChild(new W.NumberingSymbolRunProperties(runFonts));
                }

                abstractNum.AppendChild(levelElement);
            }

            numbering.AppendChild(abstractNum);
        }

        numbering.AppendChild(new W.NumberingInstance(new W.AbstractNumId { Val = 0 }) { NumberID = 1 });
        numbering.AppendChild(new W.NumberingInstance(new W.AbstractNumId { Val = 1 }) { NumberID = 2 });
        numberingPart.Numbering = numbering;
    }

    private static string themeFontOrDefault(MainDocumentPart main) => "Arial";

    private static void AddSettingsIfNeeded(MainDocumentPart main)
    {
        var settingsPart = main.AddNewPart<DocumentSettingsPart>();
        settingsPart.Settings = new W.Settings(new W.EvenAndOddHeaders());
    }
}
