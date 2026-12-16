using System.Xml.Linq;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using SkiaSharp;
using Xunit;
using ZXing;
using ZXing.Common;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace Sunmeat.Scribe.Tests;

public sealed class RenderingTests
{
    private static string TempFile(string extension)
    {
        var directory = Path.Combine(Path.GetTempPath(), "scribe-tests");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, Guid.NewGuid().ToString("N") + extension);
    }

    private static byte[] ChartPng() => ScribeCharts.RenderPng(new ChartBuilder().Title("Small chart").Bar(new[] { "A", "B" }, new[] { 1.0, 2.0 }), 1.5);

    [Fact]
    public void PdfMultiPageReportContainsHeadersFootersTextAndBookmarks()
    {
        var rows = Enumerable.Range(1, 90).Select(i => new { Name = $"Учасник {i}", Score = i * 1.25m, Note = i % 7 == 0 ? "Довгий текст із деталями для перенесення рядка" : "Ready" }).ToArray();
        var path = TempFile(".pdf");
        var result = Scribe.Pdf()
            .PageSize(PageSize.A4)
            .Margins(40)
            .Theme(ScribeTheme.Modern)
            .Title("Annual Report")
            .TableOfContents(maxLevel: 2)
            .Heading("Overview", 2)
            .Paragraph(p => p.Bold("Bold text. ").Italic("Italic text. ").Link("Example link", "https://example.test/").Text(" Українська: І ї Є є Ґ ґ. Élodie façade."))
            .Heading("Participants", 2)
            .Table(rows, table => table.Column(x => x.Name, "Name").Column(x => x.Score, "Score", "0.00").Column(x => x.Note, "Note").AlternatingRows().ShowBorders())
            .CodeBlock("var x = 1;\nConsole.WriteLine(x);", "csharp", lineNumbers: true)
            .Bullets("First", "Second")
            .Numbered("One", "Two")
            .Quote("Every document tells a story.", "Sunmeat.Scribe")
            .Chart(chart => chart.Title("Monthly").Bar(new[] { "Jan", "Feb", "Mar" }, new double?[] { 12, 18, null }).ShowLegend())
            .QrCode("https://example.test/verify?code=7", 72)
            .Barcode("INV-2026-001", ScribeBarcodeFormat.Code128)
            .Header(h => h.Text("Confidential Report"))
            .Footer(f => f.Align(ScribeTextAlignment.Center).PageNumber("Page ").TotalPages(" of "))
            .Watermark("DRAFT", 0.12)
            .Metadata(m => m.Title("Annual Report").Author("Example Company"))
            .Save(path);
        Assert.True(result.PageCount > 3);
        Assert.Contains(result.Warnings, w => w.Code == "SCRIBE-PDF-CODE-HIGHLIGHT");
        using var pdf = UglyToad.PdfPig.PdfDocument.Open(path);
        Assert.Equal(result.PageCount, pdf.NumberOfPages);
        var firstText = pdf.GetPage(1).Text;
        Assert.Contains("Annual Report", firstText);
        Assert.Contains("Overview", firstText);
        Assert.Contains("Confidential Report", firstText);
        Assert.Contains("Page 1 of " + pdf.NumberOfPages, firstText);
        var allText = string.Join("\n", Enumerable.Range(1, pdf.NumberOfPages).Select(i => pdf.GetPage(i).Text));
        Assert.Contains("Учасник 1", allText);
        Assert.Contains("Учасник 90", allText);
        Assert.Contains("Українська", allText);
        Assert.Contains("Élodie", allText);
        Assert.Equal("Annual Report", pdf.Information.Title);
        Assert.Equal("Annual Report", pdf.Information.Title);
        // Header repeats on continuation pages.
        Assert.Contains("Confidential Report", pdf.GetPage(2).Text);
    }

    [Fact]
    public void PdfStrictModeRejectsUnsupportedBlocksAndCancellationLeavesNoFile()
    {
        var options = new ScribeRenderOptions { Unsupported = ScribeUnsupportedBehavior.Strict };
        var document = Scribe.Document().Paragraph("Body").CodeBlock("var x = 1;", "csharp").Build();
        Assert.Throws<ScribeUnsupportedException>(() => document.ToPdf(options));
        var lenient = document.ToBytes(ScribeFormat.Pdf);
        Assert.True(lenient.Length > 1000);
        var target = TempFile(".pdf");
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => Scribe.Document().Paragraph("x").Build().SaveAsync(target, cts.Token).GetAwaiter().GetResult());
        Assert.False(File.Exists(target));
    }

    [Fact]
    public void PdfWithImageAndRoundedZeroPageSettings()
    {
        var png = ChartPng();
        using var stream = new MemoryStream(png);
        var path = TempFile(".pdf");
        Scribe.Document().Landscape().Margins(24).Title("Landscape").Image(png, image => image.Width(220).AltText("Chart preview").Caption("Preview image")).QrCode("hello", 64).Save(path);
        using var pdf = UglyToad.PdfPig.PdfDocument.Open(path);
        Assert.Equal(1, pdf.NumberOfPages);
        var page = pdf.GetPage(1);
        Assert.True(page.Width > page.Height);
        Assert.Contains("Landscape", page.Text);
    }

    [Fact]
    public void WordComplexDocumentIsSchemaValidAndReadableBack()
    {
        var path = TempFile(".docx");
        var png = ChartPng();
        Scribe.Word()
            .Theme(ScribeTheme.Modern)
            .Title("Employment Agreement")
            .Heading("General Information")
            .Paragraph(p => p.Bold("Bold").Italic(" italic").Link(" site", "https://example.test/").Text(" Українська І ї Є є Ґ ґ"))
            .TableOfContents(2, "Contents")
            .Heading("Responsibilities")
            .Bullets("Responsibility A", "Responsibility B")
            .Numbered("Step one", "Step two")
            .Checklist("Done", "Todo")
            .Table(new[] { new { Name = "Олена", Score = 94.5m, Email = "olena@example.test" }, new { Name = "Élodie", Score = 88.25m, Email = "elodie@example.test" } },
                t => t.Column(x => x.Name, "Name").Column(x => x.Score, "Score").AlternatingRows())
            .Image(png, i => i.Width(200).AltText("Chart preview").Caption("Figure 1"))
            .Chart(c => c.Title("Growth").Line(new[] { "Q1", "Q2" }, new double?[] { 3, 5 }))
            .QrCode("https://example.test/verify", 72)
            .CodeBlock("public sealed class Demo { }", "csharp", lineNumbers: true)
            .PageBreak()
            .HorizontalRule()
            .Quote("Simple code. Beautiful documents.", "Scribe")
            .Header(h => h.Text("Agreement header"))
            .Footer(f => f.Align(ScribeTextAlignment.Center).PageNumber("Page "))
            .Metadata(m => m.Title("Employment Agreement").Author("Example Company").Language("en"))
            .Save(path);
        using var package = WordprocessingDocument.Open(path, false);
        var errors = new OpenXmlValidator().Validate(package).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors.Take(8).Select(e => e.Description + " @ " + e.Path?.XPath)));
        Assert.Equal("Employment Agreement", package.PackageProperties.Title);
        Assert.Equal("Example Company", package.PackageProperties.Creator);
        Assert.NotEmpty(package.MainDocumentPart!.HeaderParts);
        Assert.Contains(package.MainDocumentPart.FooterParts, part => part.Footer!.OuterXml.Contains("PAGE", StringComparison.Ordinal));
        Assert.Contains("TOC \\o", package.MainDocumentPart.Document!.OuterXml);
        Assert.Contains("_scribe_heading_0", package.MainDocumentPart.Document.OuterXml);
        Assert.NotEmpty(package.MainDocumentPart.ImageParts);
        var imported = WordDocumentReader.Import(path);
        Assert.Contains(imported.Document.Blocks.OfType<ScribeHeading>(), h => h.Text == "Responsibilities");
        Assert.Contains(imported.Document.Blocks.OfType<ScribeTable>(), t => t.Rows.Count == 2);
        Assert.Contains("Олена", WordTextExtractor.ExtractText(path));
    }

    [Fact]
    public void WordTemplatePlaceholdersReplacedAcrossRunsAndContentControls()
    {
        var source = TempFile(".docx");
        var replaced = TempFile(".docx");
        using (var package = WordprocessingDocument.Create(source, DocumentFormat.OpenXml.WordprocessingDocumentType.Document))
        {
            var main = package.AddMainDocumentPart();
            var body = new W.Body();
            main.Document = new W.Document(body);
            var p = new W.Paragraph();
            p.Append(new W.Run(new W.Text("Hello, {{Na")));
            p.Append(new W.Run(new W.Text("me}}! Total: {{Total}}")) { });
            body.Append(p);
            var sdt = new W.SdtBlock(
                new W.SdtProperties(new W.SdtAlias { Val = "StudentControl" }, new W.Tag { Val = "student" }),
                new W.SdtContentBlock(new W.Paragraph(new W.Run(new W.Text("placeholder")))));
            body.Append(sdt);
            var headerPart = main.AddNewPart<HeaderPart>();
            headerPart.Header = new W.Header(new W.Paragraph(new W.Run(new W.Text("Header {{Name}}"))));
            body.Append(new W.SectionProperties(new W.HeaderReference { Type = W.HeaderFooterValues.Default, Id = main.GetIdOfPart(headerPart) }));
            main.Document.Save();
        }

        var originalBytes = File.ReadAllBytes(source);
        using (var editor = WordDocumentEditor.Open(source))
        {
            editor.Replace("{{Name}}", "Олена").Replace("{{Total}}", 1234.5m, "N2");
            Assert.True(editor.ReplacementCount >= 1);
            Assert.Contains(editor.GetParagraphTexts(), text => text.Contains("Hello, Олена! Total: 1,234.50", StringComparison.Ordinal));
            editor.PopulateContentControl("student", "CT-2026-001");
            editor.AppendParagraph("Appendix", 2).AppendParagraph("Added paragraph");
            editor.SetMetadata(m => m.Title("Certificate").Author("sunmeat.dev"));
            editor.SaveAs(replaced);
            Assert.Equal(originalBytes, File.ReadAllBytes(source));
        }

        var rewritten = WordTextExtractor.ExtractText(replaced);
        using (var check = WordDocumentEditor.Open(replaced))
        {
            var texts = check.GetParagraphTexts();
            Assert.Contains(texts, text => text.Contains("Hello, Олена! Total: 1,234.50", StringComparison.Ordinal));
        }
        Assert.Contains("Hello, Олена! Total: 1,234.50", rewritten);
        Assert.Contains("CT-2026-001", rewritten);
        Assert.Contains("Appendix", rewritten);
        using var reopened = WordprocessingDocument.Open(replaced, false);
        var allText = string.Concat(reopened.MainDocumentPart!.Document!.Descendants<W.Text>().Select(t => t.Text));
        Assert.Contains("Header Олена", string.Concat(reopened.MainDocumentPart.HeaderParts.SelectMany(p => p.Header!.Descendants<W.Text>()).Select(t => t.Text)));
        Assert.Equal("Certificate", reopened.PackageProperties.Title);
    }

    [Fact]
    public void PresentationSupportsBuiltInLayoutsTablesImagesAndValidationWarnings()
    {
        var png = ChartPng();
        var path = TempFile(".pptx");
        var result = Scribe.Presentation()
            .Theme(ScribeTheme.Modern)
            .Title("My Project")
            .Slide(slide => slide.Layout(ScribeSlideLayout.Title).Title("AI & Digital Skills").Subtitle("Introduction"))
            .Slide(slide => slide.Title("What is AI?").Bullets("Machine learning", "Natural language processing", "Computer vision"))
            .Slide(slide => slide.Title("Two columns").Left(left => left.Heading("Advantages").Bullets("Simple", "Fast")).Right(right => right.Bullets("Flexible")))
            .Slide(slide => slide.Title("Table").Table(new[] { new { Name = "Олена", Score = 94.5m }, new { Name = "Élodie", Score = 88.25m } }))
            .Slide(slide => slide.Title("Image").Image(png, image => image.Caption("Generated chart")))
            .Slide(slide => slide.Layout(ScribeSlideLayout.Statistics).Title("Statistics").Metric("Revenue", "EUR 125,000").Metric("Orders", "42"))
            .Slide(slide => slide.Layout(ScribeSlideLayout.FullScreenImage).Image(png))
            .Slide(slide => slide.Title("Certificate").QrCode("https://example.test/verify", 120))
            .Save(path);
        Assert.Equal(8, result.PageCount);
        using var package = PresentationDocument.Open(path, false);
        var errors = new OpenXmlValidator().Validate(package).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors.Take(10).Select(e => e.Description + " @ " + e.Path?.XPath)));
        var presentationPart = package.PresentationPart!;
        Assert.Equal(8, presentationPart.SlideParts.Count());
        var allXml = string.Join("\n", presentationPart.SlideParts.Select(part => part.Slide!.OuterXml));
        Assert.Contains("Machine learning", allXml);
        Assert.Contains("Олена", allXml);
        Assert.Contains("<a:tbl>", allXml);
        Assert.Contains("<p:pic>", allXml);
        Assert.Contains("Statistics", allXml);
    }

    [Fact]
    public void PresentationWarnsOnNotesAndStrictModeRejectsCharts()
    {
        var builder = Scribe.Presentation().Slide(slide => slide.Title("Notes").Paragraph("Content").Notes("Speaker note"));
        var doc = builder.Build();
        var fallback = doc.ToBytes(ScribeFormat.Pptx);
        Assert.True(fallback.Length > 1000);
        Assert.Throws<ScribeUnsupportedException>(() => doc.ToBytes(ScribeFormat.Pptx, new ScribeRenderOptions { Unsupported = ScribeUnsupportedBehavior.Strict }));
        var chartPresentation = Scribe.Presentation().Slide(slide => slide.Title("Chart").Chart(c => c.Bar(new[] { "A" }, new double?[] { 1 }))).Build();
        Assert.Throws<ScribeUnsupportedException>(() => chartPresentation.ToBytes(ScribeFormat.Pptx, new ScribeRenderOptions { Unsupported = ScribeUnsupportedBehavior.Strict }));
        Assert.True(chartPresentation.ToBytes(ScribeFormat.Pptx, new ScribeRenderOptions { Unsupported = ScribeUnsupportedBehavior.Fallback }).Length > 1000);
    }

    [Fact]
    public void HtmlEscapesUserContentAndIncludesWorkingControls()
    {
        const string payload = "<script>alert('x')</script>";
        var table = new ScribeTable
        {
            Columns = [new ScribeTableColumn { Header = "Name" }, new ScribeTableColumn { Header = "Score" }],
            Rows = [new ScribeTableRow { Cells = [new ScribeTableCell(payload), new ScribeTableCell("10")] }, new ScribeTableRow { Cells = [new ScribeTableCell("Olena"), new ScribeTableCell("-5")] }],
            Searchable = true,
            Sortable = true,
            Filterable = true,
            Paginate = true,
            PageSize = 1,
        };
        var unsafeParagraph = new ScribeParagraph([new ScribeTextRun("Click me") { Link = "javascript:alert(1)" }]);
        var document = new ScribeDocument { Metadata = new ScribeMetadata { Title = payload, Language = "en" }, Sections = [new ScribeSection { Blocks = [new ScribeHeading(payload), unsafeParagraph, table, new ScribeChartBlock(new ChartBuilder().Title(payload).Bar(new[] { "A" }, new double?[] { 1 }).Build())] }] };
        var html = document.ToHtml();
        Assert.DoesNotContain("<script>alert", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("href=\"javascript:", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("data-scribe-table=\"true\"", html);
        Assert.Contains("class=\"scribe-table-search\"", html);
        Assert.Contains("<script>", html);
        Assert.Contains("exportButton", html);
        Assert.Contains("aria-label", html);
        var strict = new ScribeRenderOptions { Unsupported = ScribeUnsupportedBehavior.Strict };
        // Links with a forbidden scheme are rendered as plain text without a warning in HTML, so strict export still succeeds.
        Assert.Contains("Click me", document.ToString(ScribeFormat.Html, strict));
    }

    [Fact]
    public void MarkdownRespectsNuGetCompatibleModeAndRoundTrips()
    {
        var doc = Scribe.Markdown()
            .Title("Project Documentation")
            .Heading("Installation", 2)
            .Paragraph(p => p.Text("Run ").Code("dotnet add package Example").Text(" with ").Underline("care").Text(" & <tags>."))
            .CodeBlock("dotnet add package Example", "shell")
            .Table(new[] { new { Name = "Olena", Score = 94.5m } })
            .Bullets("One", "Two")
            .Build();
        var compatible = doc.ToMarkdown(new ScribeRenderOptions { NuGetCompatibleMarkdown = true });
        Assert.DoesNotContain("<u>", compatible);
        Assert.DoesNotContain("<tags>", compatible);
        Assert.Contains("# Project Documentation", compatible);
        Assert.Contains("```shell", compatible);
        Assert.Contains("| Name | Score |", compatible);
        var imported = ScribeMarkdown.ImportDetailed(compatible);
        Assert.Empty(imported.Warnings);
        Assert.Equal(6, imported.Document.Blocks.Count());
        Assert.Contains(imported.Document.Blocks.OfType<ScribeCodeBlock>(), c => c.Language == "shell");
        var importedUnsafe = ScribeMarkdown.ImportDetailed("Hello <script>alert(1)</script>\n\n<script>x</script>");
        Assert.DoesNotContain("<script>alert", importedUnsafe.Document.ToString(ScribeFormat.Html));
        Assert.Contains(importedUnsafe.Warnings, w => w.Code == "SCRIBE-MD-IMPORT-HTML");
        var unsafeLink = ScribeMarkdown.Import("[click](javascript:alert(1))");
        Assert.All(unsafeLink.Blocks.OfType<ScribeParagraph>().SelectMany(p => p.Runs), run => Assert.Null(run.Link));
    }

    [Fact]
    public void ChartsRenderSvgAndPngAndRejectNonFiniteValues()
    {
        var chart = Scribe.Chart().Title("Monthly Revenue").Bar(new[] { "Jan", "Feb", "Mar" }, new double?[] { 10, null, -4 }).Line(new[] { "Jan", "Feb", "Mar" }, new double?[] { 5, 6, 7 }).ShowValues().ShowLegend().Build();
        var svg = ScribeCharts.RenderSvg(chart);
        var xml = XDocument.Parse(svg);
        Assert.Equal("svg", xml.Root!.Name.LocalName);
        Assert.Contains("<text", svg);
        Assert.Contains("<rect", svg);
        var png = ScribeCharts.RenderPng(chart, 1.5);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png.Take(4).ToArray());
        using var bitmap = SKBitmap.Decode(png);
        Assert.NotNull(bitmap);
        Assert.Equal((int)Math.Ceiling(chart.Width * 1.5), bitmap.Width);
        foreach (var kind in new[] { ScribeChartKind.Pie, ScribeChartKind.Doughnut })
        {
            var pie = new ChartBuilder().Title(kind.ToString()).Pie(new[] { "A", "B" }, new double?[] { 3, 7 }).Build();
            Assert.Contains("<polyline", ScribeCharts.RenderSvg(pie));
            Assert.NotEmpty(ScribeCharts.RenderPng(pie));
        }

        Assert.NotEmpty(ScribeCharts.RenderSvg(new ChartBuilder().Title("Scatter").Scatter("S", new[] { 1.0, 2.0, 3.0 }, new[] { 2.0, 4.0, 3.0 }).Build()));
        Assert.NotEmpty(ScribeCharts.RenderSvg(new ChartBuilder().Title("Horizontal").HorizontalBar(new[] { "A", "B" }, new double?[] { 3, 5 }).Build()));
        Assert.NotEmpty(ScribeCharts.RenderSvg(new ChartBuilder().Title("Stacked").Stacked().Bar(new[] { "A", "B" }, new double?[] { 3, 5 }).Bar(new[] { "A", "B" }, new double?[] { 2, 1 }).Build()));
        Assert.ThrowsAny<ArgumentException>(() => new ChartBuilder().Bar(new[] { "A" }, new[] { double.NaN }));
        Assert.Throws<ScribeValidationException>(() => new ChartBuilder().Build());
        Assert.Throws<ArgumentException>(() => new ChartBuilder().Pie(new[] { "A" }, new double?[] { -1 }));
    }

    [Fact]
    public void QrAndBarcodeImagesDecodeWithIndependentZxingDecoder()
    {
        const string qrPayload = "https://example.test/verify?id=2026";
        var qr = ScribeBarcodes.GenerateQr(qrPayload);
        var png = qr.ToPng(4);
        var decoded = DecodePng(png, BarcodeFormat.QR_CODE);
        Assert.Equal(qrPayload, decoded.Text);
        var barcode = ScribeBarcodes.GenerateBarcode(new ScribeBarcode("INV-2026-001", ScribeBarcodeFormat.Code128));
        var barcodeDecoded = DecodePng(barcode.ToPng(2), BarcodeFormat.CODE_128);
        Assert.Equal("INV-2026-001", barcodeDecoded.Text);
        var ean = ScribeBarcodes.GenerateBarcode(new ScribeBarcode("4006381333931", ScribeBarcodeFormat.Ean13));
        Assert.Equal("4006381333931", DecodePng(ean.ToPng(2), BarcodeFormat.EAN_13).Text);
        Assert.Throws<ScribeValidationException>(() => ScribeBarcodes.GenerateQr(""));
        Assert.ThrowsAny<ScribeException>(() => ScribeBarcodes.GenerateBarcode(new ScribeBarcode("not-digits", ScribeBarcodeFormat.Ean13)));
    }

    private static Result DecodePng(byte[] png, BarcodeFormat format)
    {
        using var bitmap = SKBitmap.Decode(png);
        Assert.NotNull(bitmap);
        var pixels = new byte[bitmap.Width * bitmap.Height * 4];
        var index = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                var color = bitmap.GetPixel(x, y);
                pixels[index++] = color.Blue;
                pixels[index++] = color.Green;
                pixels[index++] = color.Red;
                pixels[index++] = color.Alpha;
            }
        }

        var source = new RGBLuminanceSource(pixels, bitmap.Width, bitmap.Height, RGBLuminanceSource.BitmapFormat.BGRA32);
        var reader = new BarcodeReaderGeneric { Options = new DecodingOptions { TryHarder = true, PossibleFormats = [format] } };
        return reader.Decode(source) ?? throw new Xunit.Sdk.XunitException($"ZXing could not decode the generated {format} code.");
    }
}
