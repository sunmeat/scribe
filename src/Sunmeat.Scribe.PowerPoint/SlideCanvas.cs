using System.Globalization;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using SkiaSharp;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

namespace Sunmeat.Scribe;

internal sealed class SlideCanvas
{
    private readonly SlidePart _slidePart;
    private readonly ScribeSlide _slide;
    private readonly int _slideNumber;
    private readonly int _totalSlides;
    private readonly ScribePresentation _presentation;
    private readonly ScribeRenderOptions _options;
    private readonly List<ScribeWarning> _warnings;
    private readonly ScribeTheme _theme;
    private readonly double _width;
    private readonly double _height;
    private readonly double _scale;
    private readonly double _margin = 46;
    private readonly string _language;
    private P.ShapeTree _tree = null!;
    private uint _nextId = 2;

    internal SlideCanvas(SlidePart slidePart, ScribeSlide slide, int slideNumber, int totalSlides, ScribePresentation presentation, ScribeRenderOptions options, List<ScribeWarning> warnings)
    {
        _slidePart = slidePart;
        _slide = slide;
        _slideNumber = slideNumber;
        _totalSlides = totalSlides;
        _presentation = presentation;
        _options = options;
        _warnings = warnings;
        _theme = presentation.Theme;
        _width = presentation.Size.WidthPoints;
        _height = presentation.Size.HeightPoints;
        _scale = Math.Min(1.25, Math.Max(0.7, _height / 540.0));
        _language = string.IsNullOrWhiteSpace(presentation.Metadata.Language) ? "en-US" : presentation.Metadata.Language!;
    }

    internal void Build()
    {
        var common = new P.CommonSlideData();
        common.AppendChild(new P.Background(new P.BackgroundProperties(new A.SolidFill(Rgb(_theme.BackgroundColor)))));
        _tree = PresentationTheme.EmptyShapeTree();
        common.AppendChild(_tree);
        _slidePart.Slide = new P.Slide(common, new P.ColorMapOverride(new A.MasterColorMapping()));
        AddRect(0, 0, _width, 4.5, _theme.AccentColor);
        if (!string.IsNullOrEmpty(_slide.SpeakerNotes))
        {
            AddWarning("SCRIBE-PPTX-NOTES", $"Speaker notes on slide {_slideNumber} are not implemented in this release and were not written.", nameof(ScribeSlide), "skipped");
        }

        var hasFullImage = _slide.Layout == ScribeSlideLayout.FullScreenImage && _slide.Blocks.OfType<ScribeImage>().Any();
        if (_slide.Layout is ScribeSlideLayout.Title or ScribeSlideLayout.SectionDivider)
        {
            RenderCoverSlide(false);
        }
        else if (hasFullImage)
        {
            RenderFullImage();
        }
        else
        {
            RenderStandardSlide();
        }

        AddSlideNumber();
    }

    private void RenderCoverSlide(bool fullImage)
    {
        var titleSize = 36 * _scale;
        var hasTitle = !string.IsNullOrWhiteSpace(_slide.Title);
        var hasSubtitle = !string.IsNullOrWhiteSpace(_slide.Subtitle);
        var block = _slide.Blocks.Count > 0 ? new List<ScribeBlock>() : null;
        var gaps = (hasTitle ? 1 : 0) + (hasSubtitle ? 1 : 0) + (_slide.Blocks.Count > 0 ? 1 : 0);
        var total = (hasTitle ? titleSize * 1.4 : 0) + (hasSubtitle ? 20 * _scale * 1.5 : 0) + 14 * Math.Max(0, gaps - 1) + (_slide.Blocks.Count > 0 ? 42 : 0);
        var cursor = Math.Max(36, (_height - total) / 2);
        if (hasTitle)
        {
            var paragraphs = new List<A.Paragraph>();
            var titleBox = new A.ParagraphProperties { Alignment = A.TextAlignmentTypeValues.Center };
            paragraphs.Add(CreateParagraph(_slide.Title!, titleSize, _theme.PrimaryColor, bold: true, family: _theme.HeadingFont, alignment: A.TextAlignmentTypeValues.Center));
            var lines = EstimateLineCount(_slide.Title!, _width - _margin * 2, titleSize);
            var boxHeight = Math.Max(titleSize * 1.5, lines * titleSize * 1.25);
            AddTextBox(_margin, cursor, _width - _margin * 2, boxHeight, paragraphs, A.TextAnchoringTypeValues.Center);
            cursor += boxHeight;
        }

        if (hasSubtitle)
        {
            var size = 19 * _scale;
            var lines = EstimateLineCount(_slide.Subtitle!, _width - _margin * 2, size);
            var boxHeight = Math.Max(size * 1.5, lines * size * 1.3);
            AddTextBox(_margin, cursor, _width - _margin * 2, boxHeight, [CreateParagraph(_slide.Subtitle!, size, _theme.AccentColor, italic: true, alignment: A.TextAlignmentTypeValues.Center)], A.TextAnchoringTypeValues.Top);
            cursor += boxHeight;
        }

        AddRect((_width - 64 * _scale) / 2, cursor + 8, 64 * _scale, 2.5, _theme.AccentColor);
        cursor += 24;
        if (_slide.Blocks.Count > 0)
        {
            RenderBlocks(_slide.Blocks, _margin, cursor, _width - _margin * 2, Math.Max(40, _height - cursor - 38), 18 * _scale);
        }
    }

    private void RenderFullImage()
    {
        var image = _slide.Blocks.OfType<ScribeImage>().First();
        var (pw, ph) = SniffSize(image);
        var maxW = _width - 24;
        var maxH = _height - 24;
        var w = Math.Min(maxW, maxH * pw / ph);
        var h = w * ph / pw;
        AddPicture(image.Data, image.MediaType, (_width - w) / 2, (_height - h) / 2, w, h, image.AltText ?? image.Caption ?? "Image");
        if (_slide.Blocks.Count(b => b is not ScribeImage) > 0)
        {
            AddWarning("SCRIBE-PPTX-LAYOUT", $"Additional non-image blocks on full-screen image slide {_slideNumber} were not placed.", nameof(ScribeSlide), "skipped");
        }
    }

    private void RenderStandardSlide()
    {
        var titleSize = 26 * _scale;
        var cursor = 24 * _scale;
        if (!string.IsNullOrWhiteSpace(_slide.Title))
        {
            var lines = Math.Min(2, EstimateLineCount(_slide.Title!, _width - _margin * 2, titleSize));
            var boxHeight = Math.Max(titleSize * 1.45, lines * titleSize * 1.25);
            AddTextBox(_margin, cursor, _width - _margin * 2, boxHeight, [CreateParagraph(_slide.Title!, titleSize, _theme.PrimaryColor, bold: true, family: _theme.HeadingFont)], A.TextAnchoringTypeValues.Center);
            cursor += boxHeight - 2;
        }

        if (!string.IsNullOrWhiteSpace(_slide.Subtitle))
        {
            var size = 15 * _scale;
            var boxHeight = Math.Max(size * 1.5, EstimateLineCount(_slide.Subtitle!, _width - _margin * 2, size) * size * 1.3);
            AddTextBox(_margin, cursor, _width - _margin * 2, boxHeight, [CreateParagraph(_slide.Subtitle!, size, _theme.MutedTextColor, italic: true)], A.TextAnchoringTypeValues.Top);
            cursor += boxHeight;
        }

        AddRect(_margin, cursor + 4, 48 * _scale, 2.5, _theme.AccentColor);
        cursor += 15 * _scale;
        var contentTop = Math.Max(cursor, 78 * _scale);
        var contentBottom = _height - 32 * _scale;
        var contentHeight = contentBottom - contentTop;
        var contentWidth = _width - _margin * 2;
        var gap = 22 * _scale;
        var bodySize = 19 * _scale;
        switch (_slide.Layout)
        {
            case ScribeSlideLayout.TwoColumns or ScribeSlideLayout.Comparison or ScribeSlideLayout.ImageWithText when _slide.LeftBlocks.Count > 0 || _slide.RightBlocks.Count > 0:
                var colW = (contentWidth - gap) / 2;
                RenderBlocks(_slide.LeftBlocks, _margin, contentTop, colW, contentHeight, bodySize);
                RenderBlocks(_slide.RightBlocks, _margin + colW + gap, contentTop, colW, contentHeight, bodySize);
                break;
            case ScribeSlideLayout.ThreeColumns:
                var col3 = (contentWidth - 2 * gap) / 3;
                RenderBlocks(_slide.LeftBlocks, _margin, contentTop, col3, contentHeight, bodySize * 0.9);
                RenderBlocks(_slide.CenterBlocks, _margin + col3 + gap, contentTop, col3, contentHeight, bodySize * 0.9);
                RenderBlocks(_slide.RightBlocks, _margin + 2 * (col3 + gap), contentTop, col3, contentHeight, bodySize * 0.9);
                break;
            default:
                RenderBlocks(_slide.Blocks, _margin, contentTop, contentWidth, contentHeight, bodySize);
                break;
        }
    }

    private void AddSlideNumber()
    {
        var size = 9 * _scale;
        var text = $"{_slideNumber} / {_totalSlides}";
        AddTextBox(_width - _margin - 90, _height - 24 * _scale, 90, 16 * _scale, [CreateParagraph(text, size, _theme.MutedTextColor, alignment: A.TextAlignmentTypeValues.Right)], A.TextAnchoringTypeValues.Center);
    }

    private void AddWarning(string code, string message, string? elementType, string? strategy)
        => _warnings.Add(new ScribeWarning(code, message, elementType, strategy));

    // ---------- Text layout helpers ----------

    private static double CharWidth(char ch, double fontSize)
    {
        if (char.IsWhiteSpace(ch)) { return fontSize * 0.3; }
        if (ch >= 0x2E80) { return fontSize; }
        if (char.IsUpper(ch) || char.IsDigit(ch)) { return fontSize * 0.62; }
        return fontSize * 0.53;
    }

    private static double EstimateTextWidth(string text, double fontSize) => text.Sum(ch => CharWidth(ch, fontSize));

    private static int EstimateLineCount(string text, double width, double fontSize)
    {
        if (string.IsNullOrEmpty(text)) { return 1; }
        var lines = 0;
        foreach (var paragraph in text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n'))
        {
            lines++;
            if (paragraph.Length == 0) { continue; }
            var current = 0.0;
            foreach (Match match in Regex.Matches(paragraph, @"\S+|\s+"))
            {
                var token = match.Value;
                var w = EstimateTextWidth(token, fontSize);
                if (token.All(char.IsWhiteSpace))
                {
                    if (current > 0) { current += w; }
                    continue;
                }

                if (current > 0 && current + w > width)
                {
                    lines++;
                    current = 0;
                }

                if (w > width)
                {
                    var pieces = (int)Math.Ceiling(w / Math.Max(1, width));
                    lines += pieces - 1;
                    current = w - (pieces - 1) * width;
                }
                else
                {
                    current += w;
                }
            }
        }

        return Math.Max(1, lines);
    }

    private static string Hex(ScribeColor color) => color.ToHex().TrimStart('#');

    private static A.RgbColorModelHex Rgb(ScribeColor color) => new() { Val = Hex(color) };

    private A.Run CreateRun(string text, double fontSize, ScribeColor color, bool bold = false, bool italic = false, bool underline = false, bool strike = false, string? family = null)
    {
        var props = new A.RunProperties { Language = _language, FontSize = (int)Math.Round(fontSize * 100), Dirty = false };
        if (bold) { props.Bold = true; }
        if (italic) { props.Italic = true; }
        if (underline) { props.Underline = A.TextUnderlineValues.Single; }
        if (strike) { props.Strike = A.TextStrikeValues.SingleStrike; }
        props.AppendChild(new A.SolidFill(Rgb(color)));
        props.AppendChild(new A.LatinFont { Typeface = family ?? _theme.BodyFont });
        var run = new A.Run(props);
        var lines = (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) { run.AppendChild(new A.Break()); }
            if (lines[i].Length > 0) { run.AppendChild(new A.Text(lines[i])); }
        }

        return run;
    }

    private A.Paragraph CreateParagraph(string text, double fontSize, ScribeColor color, bool bold = false, bool italic = false, bool underline = false, string? family = null, A.TextAlignmentTypeValues? alignment = null, string? bullet = null, int level = 0, bool numbered = false, string? fontOverride = null)
    {
        var properties = new A.ParagraphProperties { Alignment = alignment ?? A.TextAlignmentTypeValues.Left };
        if (bullet is not null)
        {
            properties.Level = level;
            properties.LeftMargin = (int)Emu(22 + level * 18);
            properties.Indent = -(int)Emu(18);
            properties.AppendChild(new A.BulletFont { Typeface = "Arial" });
            properties.AppendChild(new A.CharacterBullet { Char = bullet });
        }
        else if (numbered)
        {
            properties.Level = level;
            properties.LeftMargin = (int)Emu(26 + level * 18);
            properties.Indent = -(int)Emu(22);
            properties.AppendChild(new A.AutoNumberedBullet { Type = A.TextAutoNumberSchemeValues.ArabicPeriod });
        }

        var paragraph = new A.Paragraph(properties);
        if (fontOverride is not null)
        {
            paragraph.AppendChild(CreateRun(text, fontSize, color, bold, italic, underline, family: fontOverride));
        }
        else
        {
            paragraph.AppendChild(CreateRun(text, fontSize, color, bold, italic, underline, family: family));
        }

        return paragraph;
    }

    private long Emu(double points) => PresentationWriter.Emu(points);

    private void AddTextBox(double x, double y, double width, double height, IEnumerable<A.Paragraph> paragraphs, A.TextAnchoringTypeValues anchor)
    {
        var id = _nextId++;
        var body = new A.BodyProperties
        {
            Wrap = A.TextWrappingValues.Square,
            Anchor = anchor,
            LeftInset = (int)Emu(4),
            RightInset = (int)Emu(4),
            TopInset = (int)Emu(2),
            BottomInset = (int)Emu(2),
        };
        body.AppendChild(new A.NormalAutoFit());
        var txBody = new P.TextBody(body, new A.ListStyle());
        foreach (var paragraph in paragraphs) { txBody.AppendChild(paragraph); }
        var shape = new P.Shape(
            new P.NonVisualShapeProperties(
                new P.NonVisualDrawingProperties { Id = id, Name = "TextBox " + id },
                new P.NonVisualShapeDrawingProperties(),
                new P.ApplicationNonVisualDrawingProperties()),
            new P.ShapeProperties(
                new A.Transform2D(new A.Offset { X = Emu(x), Y = Emu(y) }, new A.Extents { Cx = Emu(width), Cy = Emu(Math.Max(1, height)) }),
                new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle },
                new A.NoFill(),
                new A.Outline(new A.NoFill())),
            txBody);
        _tree.AppendChild(shape);
    }

    private void AddRect(double x, double y, double width, double height, ScribeColor fill, ScribeColor? line = null)
    {
        var id = _nextId++;
        var shapeProperties = new P.ShapeProperties(
            new A.Transform2D(new A.Offset { X = Emu(x), Y = Emu(y) }, new A.Extents { Cx = Emu(width), Cy = Emu(height) }),
            new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle },
            new A.SolidFill(Rgb(fill)),
            line is { } outline ? new A.Outline(new A.SolidFill(Rgb(outline))) { Width = 9525 } : new A.Outline(new A.NoFill()));
        var shape = new P.Shape(
            new P.NonVisualShapeProperties(
                new P.NonVisualDrawingProperties { Id = id, Name = "Shape " + id },
                new P.NonVisualShapeDrawingProperties(),
                new P.ApplicationNonVisualDrawingProperties()),
            shapeProperties);
        _tree.AppendChild(shape);
    }

    private void AddPicture(byte[] data, string mediaType, double x, double y, double width, double height, string altText)
    {
        byte[] bytes;
        PartTypeInfo partType;
        if (mediaType is "image/png" or "image/jpeg")
        {
            bytes = data;
            partType = mediaType == "image/jpeg" ? ImagePartType.Jpeg : ImagePartType.Png;
        }
        else
        {
            using var bitmap = SKBitmap.Decode(data) ?? throw new ScribeRenderException("An image could not be decoded for PPTX embedding.");
            using var image = SKImage.FromBitmap(bitmap);
            using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
            bytes = encoded.ToArray();
            partType = ImagePartType.Png;
        }

        var imagePart = _slidePart.AddImagePart(partType);
        using (var stream = new MemoryStream(bytes)) { imagePart.FeedData(stream); }
        var relationshipId = _slidePart.GetIdOfPart(imagePart);
        var id = _nextId++;
        var picture = new P.Picture(
            new P.NonVisualPictureProperties(
                new P.NonVisualDrawingProperties { Id = id, Name = "Picture " + id, Description = altText },
                new P.NonVisualPictureDrawingProperties(new A.PictureLocks { NoChangeAspect = true }),
                new P.ApplicationNonVisualDrawingProperties()),
            new P.BlipFill(new A.Blip { Embed = relationshipId }, new A.Stretch(new A.FillRectangle())),
            new P.ShapeProperties(
                new A.Transform2D(new A.Offset { X = Emu(x), Y = Emu(y) }, new A.Extents { Cx = Emu(width), Cy = Emu(height) }),
                new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle }));
        _tree.AppendChild(picture);
    }

    private (double Width, double Height) SniffSize(ScribeImage image)
    {
        try
        {
            var (_, width, height) = ScribeImageLoader.Sniff(image.Data);
            return (Math.Max(1, width), Math.Max(1, height));
        }
        catch (ScribeValidationException)
        {
            return (4, 3);
        }
    }

    // ---------- Generic block canvas ----------

    private void RenderBlocks(IReadOnlyList<ScribeBlock> blocks, double x, double y, double width, double height, double baseFontSize)
    {
        if (blocks.Count == 0 || width < 20 || height < 10)
        {
            return;
        }

        var font = baseFontSize;
        var total = EstimateBlocksHeight(blocks, width, font);
        if (total > height)
        {
            var ratio = height / total;
            font = Math.Max(10 * _scale, font * Math.Max(0.35, ratio));
            total = EstimateBlocksHeight(blocks, width, font);
        }

        if (total > height + 1)
        {
            AddWarning("SCRIBE-PPTX-OVERFLOW", $"Content on slide {_slideNumber} exceeds the available area; some elements are scaled down and the least fitting elements are omitted.", nameof(ScribeSlide), "autofit");
        }

        var cursor = y;
        var bottom = y + height;
        var truncated = false;
        foreach (var block in blocks)
        {
            var blockHeight = EstimateBlockHeight(block, width, font);
            if (cursor + blockHeight > bottom + 0.5)
            {
                if (!truncated)
                {
                    AddWarning("SCRIBE-PPTX-OVERFLOW", $"Slide {_slideNumber}: a {block.GetType().Name} block did not fit the slide area and remaining content was omitted.", block.GetType().Name, "omitted");
                    truncated = true;
                }

                continue;
            }

            var used = DrawBlock(block, x, cursor, width, blockHeight, font);
            cursor += used + 7 * _scale;
        }
    }

    private double EstimateBlocksHeight(IReadOnlyList<ScribeBlock> blocks, double width, double fontSize)
    {
        var total = 0.0;
        foreach (var block in blocks)
        {
            total += EstimateBlockHeight(block, width, fontSize) + 7 * _scale;
        }

        return total;
    }

    private double EstimateBlockHeight(ScribeBlock block, double width, double fontSize)
    {
        switch (block)
        {
            case ScribeHeading heading:
                var hSize = fontSize * (heading.Level <= 2 ? 1.18 : 1.05);
                return EstimateLineCount(heading.Text, width, hSize) * hSize * 1.3 + 4;
            case ScribeParagraph paragraph:
                return EstimateLineCount(paragraph.PlainText, width, fontSize) * fontSize * 1.35 + 4;
            case ScribeList list:
                var listHeight = 4.0;
                foreach (var item in list.Items)
                {
                    listHeight += EstimateLineCount(item.Text, width - 24 - item.Level * 16, fontSize) * fontSize * 1.32 + 2;
                }

                return listHeight;
            case ScribeCodeBlock code:
                var codeSize = fontSize * 0.78;
                var codeLines = code.Code.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n').Sum(line => Math.Max(1, (int)Math.Ceiling(EstimateTextWidth(line, codeSize * 0.92) / Math.Max(20, width - 16))));
                return codeLines * codeSize * 1.32 + 14;
            case ScribeBlockQuote quote:
                return EstimateLineCount(quote.PlainText, width - 18, fontSize * 0.97) * fontSize * 1.33 + (string.IsNullOrEmpty(quote.Attribution) ? 0 : fontSize * 1.3) + 12;
            case ScribeImage image:
                var (pw, ph) = SniffSize(image);
                var imgW = Math.Min(width, width);
                var imgH = imgW * ph / pw;
                var maxH = Math.Max(40, _height * 0.5);
                if (imgH > maxH) { imgH = maxH; }
                return imgH + (string.IsNullOrEmpty(image.Caption) ? 0 : fontSize * 1.2) + 6;
            case ScribeTable table:
                return MeasureTable(table, width, fontSize * 0.7).Height;
            case ScribeMetricCards cards:
                var rows = (int)Math.Ceiling(cards.Metrics.Count / 4.0);
                return rows * (68 * _scale + 8);
            case ScribeHorizontalRule:
                return 10;
            case ScribeQrCode qr:
                return Math.Min(qr.Size, Math.Min(width, _height * 0.5)) + 8;
            case ScribeBarcode barcode:
                return Math.Min(barcode.Height * 1.6, Math.Min(width, _height * 0.4)) + 18;
            case ScribeChartBlock:
                return _options.Unsupported == ScribeUnsupportedBehavior.Fallback ? Math.Min(_height * 0.45, width * 0.6) : 0;
            default:
                return 0;
        }
    }

    private double DrawBlock(ScribeBlock block, double x, double y, double width, double height, double fontSize)
    {
        switch (block)
        {
            case ScribeHeading heading:
                {
                    var hSize = fontSize * (heading.Level <= 2 ? 1.18 : 1.05);
                    var paragraphs = new List<A.Paragraph> { CreateParagraph(heading.Text, hSize, heading.Level <= 3 ? _theme.PrimaryColor : _theme.TextColor, bold: true) };
                    AddTextBox(x, y, width, height, paragraphs, A.TextAnchoringTypeValues.Top);
    
                return height;
                }
            case ScribeParagraph paragraph:
                {
                    var runs = paragraph.Runs.Select(run => CreateRun(run.Text, run.FontSize ?? fontSize, run.Color ?? _theme.TextColor, run.Bold, run.Italic, run.Underline, run.Strikethrough, run.IsCode ? _theme.MonospaceFont : run.FontFamily)).ToArray();
                    var p = new A.Paragraph(new A.ParagraphProperties { Alignment = paragraph.Alignment switch { ScribeTextAlignment.Center => A.TextAlignmentTypeValues.Center, ScribeTextAlignment.Right => A.TextAlignmentTypeValues.Right, ScribeTextAlignment.Justify => A.TextAlignmentTypeValues.Justified, _ => A.TextAlignmentTypeValues.Left } });
                    foreach (var run in runs) { p.AppendChild(run); }
                    AddTextBox(x, y, width, height, [p], A.TextAnchoringTypeValues.Top);
    
                return height;
                }
            case ScribeList list:
                {
                    var paragraphs = new List<A.Paragraph>();
                    var number = 0;
                    foreach (var item in list.Items)
                    {
                        number++;
                        if (list.Checklist)
                        {
                            paragraphs.Add(CreateParagraph((item.IsChecked ? "☑ " : "☐ ") + item.Text, fontSize, _theme.TextColor));
                        }
                        else if (list.Ordered)
                        {
                            paragraphs.Add(CreateParagraph(item.Text, fontSize, _theme.TextColor, numbered: true, level: Math.Clamp(item.Level, 0, 8)));
                        }
                        else
                        {
                            paragraphs.Add(CreateParagraph(item.Text, fontSize, _theme.TextColor, bullet: "•", level: Math.Clamp(item.Level, 0, 8)));
                        }
                    }

                    AddTextBox(x, y, width, height, paragraphs, A.TextAnchoringTypeValues.Top);
    
                return height;
                }
            case ScribeCodeBlock code:
                {
                    var codeSize = fontSize * 0.78;
                    AddRect(x, y, width, height, code.DarkTheme ? ScribeColor.Parse("#1E1F29") : _theme.CodeBackground);
                    var paragraphs = new List<A.Paragraph>();
                    var lines = code.Code.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
                    var numbered = code.ShowLineNumbers;
                    var text = numbered ? string.Join("\n", lines.Select((line, i) => (i + 1).ToString(CultureInfo.InvariantCulture).PadLeft(3) + "  " + line)) : string.Join("\n", lines);
                    paragraphs.Add(CreateParagraph(text, codeSize, code.DarkTheme ? ScribeColor.Parse("#F1F5F9") : _theme.CodeTextColor, family: _theme.MonospaceFont));
                    AddTextBox(x + 4, y + 2, width - 8, height - 4, paragraphs, A.TextAnchoringTypeValues.Top);
    
                return height;
                }
            case ScribeBlockQuote quote:
                {
                    AddRect(x, y, 3, height, _theme.AccentColor);
                    var paragraphs = new List<A.Paragraph> { CreateParagraph(quote.PlainText, fontSize * 0.97, _theme.TextColor, italic: true) };
                    if (!string.IsNullOrWhiteSpace(quote.Attribution))
                    {
    
                    paragraphs.Add(CreateParagraph("— " + quote.Attribution, fontSize * 0.8, _theme.MutedTextColor));
                    }

                    AddTextBox(x + 12, y, width - 12, height, paragraphs, A.TextAnchoringTypeValues.Center);
                    return height;
                }
            case ScribeImage image:
                {
                    var (pw, ph) = SniffSize(image);
                    var maxH = height - (string.IsNullOrEmpty(image.Caption) ? 0 : fontSize * 1.2);
                    var w = width;
                    var h = w * ph / pw;
                    if (h > maxH) { h = maxH; w = h * pw / ph; }
                    var px = x + (width - w) / 2;
                    AddPicture(image.Data, image.MediaType, px, y, w, h, image.AltText ?? image.Caption ?? "Image");
                    if (!string.IsNullOrEmpty(image.Caption))
                    {
                        var captionHeight = fontSize * 1.2;
                        AddTextBox(x, y + h, width, captionHeight, [CreateParagraph(image.Caption!, fontSize * 0.8, _theme.MutedTextColor, italic: true, alignment: A.TextAlignmentTypeValues.Center)], A.TextAnchoringTypeValues.Top);
                    }

                    return height;
                }
            case ScribeTable table:
                {
                    var measured = MeasureTable(table, width, fontSize * 0.7);
                    AddTable(table, x, y, width, fontSize * 0.7);
                    return Math.Min(height, measured.Height);
                }
            case ScribeMetricCards cards:
                {
                    const int perRow = 4;
                    var gap = 10.0;
                    var cardWidth = (width - gap * (Math.Min(perRow, Math.Max(1, cards.Metrics.Count)) - 1)) / Math.Min(perRow, Math.Max(1, cards.Metrics.Count));
                    var cardHeight = 68 * _scale;
                    var rowY = y;
                    for (var start = 0; start < cards.Metrics.Count; start += perRow)
                    {
                        var rowCount = Math.Min(perRow, cards.Metrics.Count - start);
                        cardWidth = (width - gap * (rowCount - 1)) / rowCount;
                        for (var i = 0; i < rowCount; i++)
                        {
                            var metric = cards.Metrics[start + i];
                            var cx = x + i * (cardWidth + gap);
                            AddRect(cx, rowY, cardWidth, cardHeight, _theme.SurfaceColor, _theme.BorderColor);
                            AddRect(cx, rowY, 3, cardHeight, _theme.AccentColor);
                            var paragraphs = new List<A.Paragraph>
                        {
                            CreateParagraph(metric.Label.ToUpperInvariant(), fontSize * 0.55, _theme.MutedTextColor, bold: true),
                            CreateParagraph(metric.Value, fontSize * 1.15, _theme.PrimaryColor, bold: true),
                        };
                            if (!string.IsNullOrWhiteSpace(metric.Hint)) { paragraphs.Add(CreateParagraph(metric.Hint!, fontSize * 0.55, _theme.MutedTextColor)); }
                            AddTextBox(cx + 10, rowY + 4, cardWidth - 16, cardHeight - 8, paragraphs, A.TextAnchoringTypeValues.Center);
                        }

                        rowY += cardHeight + 8;
                    }

                    return Math.Max(height, rowY - y);
                }
            case ScribeQrCode qr:
                {
                    var image = ScribeBarcodes.CreateQrImage(qr);
                    var (pw, ph) = SniffSize(image);
                    var size = Math.Min(qr.Size, Math.Min(width, height));
                    AddPicture(image.Data, image.MediaType, x + (width - size) / 2, y, size, size, "QR code");
                    return size;
                }
            case ScribeBarcode barcode:
                {
                    var generated = ScribeBarcodes.GenerateBarcode(barcode);
                    var png = generated.ToPng(3);
                    var img = new ScribeImage(png, "image/png");
                    var (pw, ph) = SniffSize(img);
                    var w = Math.Min(width, Math.Max(120, barcode.Width));
                    var h = Math.Min(height, w * ph / pw);
                    w = h * pw / ph;
                    AddPicture(png, "image/png", x + (width - w) / 2, y, w, h, "Barcode " + barcode.Data);
                    if (barcode.ShowText)
                    {
                        AddTextBox(x, y + h, width, 16, [CreateParagraph(barcode.Data, Math.Max(9, fontSize * 0.62), _theme.TextColor, alignment: A.TextAlignmentTypeValues.Center)], A.TextAnchoringTypeValues.Top);
                    }

                    return h + (barcode.ShowText ? 16 : 0);
                }
            case ScribeChartBlock chart:
                if (_options.Unsupported == ScribeUnsupportedBehavior.Fallback)
                {
                    AddWarning("SCRIBE-PPTX-CHART", $"Native PowerPoint charts are not implemented; the chart on slide {_slideNumber} was embedded as a raster PNG fallback.", nameof(ScribeChartBlock), "raster-png");
                    var png = ScribeCharts.RenderPng(chart.Chart, 2.0);
                    var (pw, ph) = SniffSize(new ScribeImage(png, "image/png"));
                    var w = Math.Min(width, chart.Chart.Width);
                    var h = Math.Min(height, w * ph / pw);
                    w = h * pw / ph;
                    AddPicture(png, "image/png", x + (width - w) / 2, y, w, h, string.IsNullOrEmpty(chart.Chart.Title) ? "Chart" : chart.Chart.Title);
                    return h;
                }

                AddWarning("SCRIBE-PPTX-CHART", $"Native PowerPoint charts are not implemented in this release; the chart on slide {_slideNumber} was omitted. Use Fallback mode to embed a PNG image.", nameof(ScribeChartBlock), "omitted");
                return 0;
            case ScribeHorizontalRule:
                AddRect(x, y + 4, width, 1, _theme.BorderColor);
                return 10;
            case ScribePageBreak:
                AddWarning("SCRIBE-PPTX-PAGEBREAK", $"Slide {_slideNumber}: page breaks have no meaning inside a slide and were ignored.", nameof(ScribePageBreak), "ignored");
                return 0;
            case ScribeTableOfContents:
                AddWarning("SCRIBE-PPTX-TOC", $"Slide {_slideNumber}: tables of contents are not generated on slides in this release.", nameof(ScribeTableOfContents), "omitted");
                return 0;
            case ScribeCustomBlock custom:
                AddWarning("SCRIBE-PPTX-CUSTOM-BLOCK", $"Custom block '{custom.Name}' has no PPTX renderer and was skipped.", nameof(ScribeCustomBlock), "skipped");
                return 0;
            default:
                return 0;
        }
    }

    // ---------- Tables ----------

    private sealed record TableMeasure(double Height, double[] ColumnWidths, double[] RowHeights, double FontSize, int RenderedRows);

    private TableMeasure MeasureTable(ScribeTable table, double width, double fontSize)
    {
        var columns = table.Columns.Count;
        if (columns == 0)
        {
            return new TableMeasure(0, [], [], fontSize, 0);
        }

        var widths = new double[columns];
        var desired = new double[columns];
        var totalDesired = 0.0;
        for (var c = 0; c < columns; c++)
        {
            var maxChars = table.Columns[c].Header.Length;
            foreach (var row in table.Rows)
            {
                if (c < row.Cells.Count) { maxChars = Math.Max(maxChars, Math.Min(40, row.Cells[c].Text.Length)); }
            }

            desired[c] = Math.Max(0.2, table.Columns[c].WidthWeight) * Math.Clamp(maxChars + 2, 8, 40);
            totalDesired += desired[c];
        }

        for (var c = 0; c < columns; c++) { widths[c] = width * desired[c] / totalDesired; }
        var rowHeights = new List<double>();
        if (columns > 0)
        {
            var headerHeight = WrapHeaderHeight(table, widths, fontSize);
            rowHeights.Add(headerHeight);
        }

        for (var r = 0; r < table.Rows.Count; r++)
        {
            var maxLines = 1;
            for (var c = 0; c < columns; c++)
            {
                var text = c < table.Rows[r].Cells.Count ? table.Rows[r].Cells[c].Text : string.Empty;
                maxLines = Math.Max(maxLines, EstimateLineCount(text.Length == 0 ? " " : text, Math.Max(12, widths[c] - 10), fontSize));
            }

            rowHeights.Add(maxLines * fontSize * 1.25 + 7);
        }

        return new TableMeasure(rowHeights.Sum(), widths, rowHeights.ToArray(), fontSize, table.Rows.Count);
    }

    private static double WrapHeaderHeight(ScribeTable table, double[] widths, double fontSize)
    {
        var maxLines = 1;
        for (var c = 0; c < table.Columns.Count; c++)
        {
            maxLines = Math.Max(maxLines, EstimateLineCount(string.IsNullOrEmpty(table.Columns[c].Header) ? " " : table.Columns[c].Header, Math.Max(12, widths[c] - 10), fontSize));
        }

        return maxLines * fontSize * 1.25 + 7;
    }

    private void AddTable(ScribeTable table, double x, double y, double width, double fontSize)
    {
        var tableElement = new A.Table();
        tableElement.AppendChild(new A.TableProperties { FirstRow = true, BandRow = true });
        var grid = new A.TableGrid();
        foreach (var w in MeasureTable(table, width, fontSize).ColumnWidths)
        {
            grid.AppendChild(new A.GridColumn { Width = Emu(w) });
        }

        tableElement.AppendChild(grid);
        var measure = MeasureTable(table, width, fontSize);
        if (table.Columns.Count > 0)
        {
            var headerRow = new A.TableRow { Height = Emu(measure.RowHeights[0]) };
            for (var c = 0; c < table.Columns.Count; c++)
            {
                headerRow.AppendChild(CreateTableCell(table.Columns[c].Header, fontSize, _theme.TableHeaderText, FontColorHex(table.Columns[c].Alignment), true, _theme.TableHeaderBackground, table.Columns[c].Alignment, _theme.BorderColor));
            }

            tableElement.AppendChild(headerRow);
        }

        var rowIndex = 0;
        foreach (var row in table.Rows)
        {
            var wordRow = new A.TableRow { Height = Emu(measure.RowHeights[Math.Min(rowIndex + 1, measure.RowHeights.Length - 1)]) };
            var background = row.IsTotal ? _theme.SurfaceColor : (table.AlternatingRows && rowIndex % 2 == 1 ? _theme.TableAlternatingRow : _theme.BackgroundColor);
            for (var c = 0; c < table.Columns.Count; c++)
            {
                var cell = c < row.Cells.Count ? row.Cells[c] : new ScribeTableCell();
                if (cell.Image is not null)
                {
                    AddWarning("SCRIBE-PPTX-TABLE-IMAGE", $"Slide {_slideNumber}: images inside presentation table cells are not supported; alt text was used instead.", nameof(ScribeTable), "alt-text");
                }

                var text = cell.Image is not null ? cell.Image.Caption ?? cell.Image.AltText ?? string.Empty : cell.Text;
                wordRow.AppendChild(CreateTableCell(text, fontSize, cell.TextColor ?? _theme.TextColor, false, cell.Bold == true || row.IsTotal, cell.BackgroundColor ?? background, cell.Alignment ?? table.Columns[c].Alignment, _theme.BorderColor, cell.Italic == true));
            }

            tableElement.AppendChild(wordRow);
            rowIndex++;
        }

        var height = measure.Height;
        var graphicData = new A.GraphicData(tableElement) { Uri = "http://schemas.openxmlformats.org/drawingml/2006/table" };
        var id = _nextId++;
        var frame = new P.GraphicFrame(
            new P.NonVisualGraphicFrameProperties(
                new P.NonVisualDrawingProperties { Id = id, Name = "Table " + id },
                new P.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = false }),
                new P.ApplicationNonVisualDrawingProperties()),
            new P.Transform(new A.Offset { X = Emu(x), Y = Emu(y) }, new A.Extents { Cx = Emu(width), Cy = Emu(height) }),
            new A.Graphic(graphicData));
        _tree.AppendChild(frame);
    }

    private static bool FontColorHex(ScribeTextAlignment alignment) => false;

    private static A.TableCell CreateTableCell(string text, double fontSize, ScribeColor textColor, bool unusedBold, bool bold, ScribeColor background, ScribeTextAlignment alignment, ScribeColor borderColor, bool italic = false)
    {
        var bodyProperties = new A.BodyProperties { Anchor = A.TextAnchoringTypeValues.Center, LeftInset = (int)PresentationWriter.Emu(5), RightInset = (int)PresentationWriter.Emu(5), TopInset = (int)PresentationWriter.Emu(2), BottomInset = (int)PresentationWriter.Emu(2) };
        bodyProperties.AppendChild(new A.NormalAutoFit());
        var paragraphProperties = new A.ParagraphProperties
        {
            Alignment = alignment switch
            {
                ScribeTextAlignment.Center => A.TextAlignmentTypeValues.Center,
                ScribeTextAlignment.Right => A.TextAlignmentTypeValues.Right,
                _ => A.TextAlignmentTypeValues.Left,
            },
        };
        var paragraph = new A.Paragraph(paragraphProperties);
        var runProps = new A.RunProperties { Language = "en-US", FontSize = (int)Math.Round(fontSize * 100), Dirty = false };
        if (bold) { runProps.Bold = true; }
        if (italic) { runProps.Italic = true; }
        runProps.AppendChild(new A.SolidFill(new A.RgbColorModelHex { Val = textColor.ToHex().TrimStart('#') }));
        paragraph.AppendChild(new A.Run(runProps, new A.Text(string.IsNullOrEmpty(text) ? " " : text)));
        var textBody = new A.TextBody(bodyProperties, new A.ListStyle(), paragraph);
        var borderFill = new A.SolidFill(new A.RgbColorModelHex { Val = borderColor.ToHex().TrimStart('#') });
        var cellProperties = new A.TableCellProperties(
            new A.LeftBorderLineProperties(borderFill) { Width = 6350 },
            new A.RightBorderLineProperties(new A.SolidFill(new A.RgbColorModelHex { Val = borderColor.ToHex().TrimStart('#') })) { Width = 6350 },
            new A.TopBorderLineProperties(new A.SolidFill(new A.RgbColorModelHex { Val = borderColor.ToHex().TrimStart('#') })) { Width = 6350 },
            new A.BottomBorderLineProperties(new A.SolidFill(new A.RgbColorModelHex { Val = borderColor.ToHex().TrimStart('#') })) { Width = 6350 },
            new A.SolidFill(new A.RgbColorModelHex { Val = background.ToHex().TrimStart('#') }));
        return new A.TableCell(textBody, cellProperties);
    }
}
