using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Sunmeat.Scribe.Tests;

public sealed class WorkflowTests
{
    public sealed class PersonInfo
    {
        public string Name { get; set; } = string.Empty;
    }

    public sealed class TemplateModel
    {
        public PersonInfo Student { get; set; } = new();
        public string Course { get; set; } = string.Empty;
        public DateTime Enrolled { get; set; }
        public decimal Total { get; set; }
    }

    private static string TempFile(string extension, string? directory = null)
    {
        var folder = directory ?? Path.Combine(Path.GetTempPath(), "scribe-tests");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, Guid.NewGuid().ToString("N") + extension);
    }

    private static string CreateTemplate()
    {
        var path = TempFile(".docx");
        Scribe.Word()
            .Title("Certificate")
            .Paragraph("This certifies that {{Student.Name}}")
            .Paragraph("Course: {{Course}}")
            .Paragraph("Date: {{Enrolled:yyyy-MM-dd}}")
            .Paragraph("Total: {{Total:N2}}")
            .Paragraph("Greeting: {{Nickname ?? Valued student}}")
            .Paragraph("Upper: {{Shout}}")
            .Save(path);
        return path;
    }

    [Fact]
    public void TemplateRendersNestedModelFormattingDefaultsAndCustomFormatter()
    {
        var template = CreateTemplate();
        var output = TempFile(".docx");
        var result = Scribe.Template(template)
            .WithModel(new TemplateModel { Student = new PersonInfo { Name = "Олена Коваленко" }, Course = "Advanced .NET", Enrolled = new DateTime(2026, 9, 1), Total = 1234.5m })
            .Set("Shout", "olena")
            .Format("Shout", value => value?.ToString()?.ToUpperInvariant() ?? string.Empty)
            .Save(output);
        Assert.Equal(ScribeFormat.Docx, result.Format);
        var text = WordTextExtractor.ExtractText(output);
        Assert.Contains("This certifies that Олена Коваленко", text);
        Assert.Contains("Course: Advanced .NET", text);
        Assert.Contains("Date: 2026-09-01", text);
        Assert.Contains("Total: 1,234.50", text);
        Assert.Contains("Greeting: Valued student", text);
        Assert.Contains("Upper: OLENA", text);
        Assert.DoesNotContain("{{", text);
    }

    [Fact]
    public void TemplateMissingValuesArePredictableAndDataIsNeverReinterpretedAsTemplate()
    {
        var template = TempFile(".docx");
        Scribe.Word().Paragraph("Value: {{Missing}} / {{Present}}").Save(template);
        Assert.Throws<ScribeTemplateException>(() => Scribe.Template(template).Set("Present", "ok").Save(TempFile(".docx")));
        var empty = TempFile(".docx");
        Scribe.Template(template).Set("Present", "ok").OnMissingValue(MissingValueBehavior.Empty).Save(empty);
        Assert.Contains("Value:  / ok", WordTextExtractor.ExtractText(empty));
        var kept = TempFile(".docx");
        Scribe.Template(template).Set("Present", "ok").OnMissingValue(MissingValueBehavior.KeepPlaceholder).Save(kept);
        Assert.Contains("{{Missing}} / ok", WordTextExtractor.ExtractText(kept));
        var injectionTemplate = TempFile(".docx");
        Scribe.Word().Paragraph("A={{A}} B={{B}}").Save(injectionTemplate);
        var injectionOut = TempFile(".docx");
        Scribe.Template(injectionTemplate).Set("A", "{{B}}").Set("B", "SECRET-VALUE").OnMissingValue(MissingValueBehavior.KeepPlaceholder).Save(injectionOut);
        var text = WordTextExtractor.ExtractText(injectionOut);
        Assert.Contains("A={{B}} B=SECRET-VALUE", text);
        // Invalid expressions are rejected rather than evaluated.
        var bad = TempFile(".docx");
        Scribe.Word().Paragraph("x={{System.Environment.MachineName}}").Save(bad);
        Assert.Throws<ScribeTemplateException>(() => Scribe.Template(bad).Save(TempFile(".docx")));
    }

    [Fact]
    public async Task TemplateBatchGeneratesIsolatedFilesReportsProgressAndBlocksTraversal()
    {
        var template = CreateTemplate();
        var outputDir = Path.Combine(Path.GetTempPath(), "scribe-tests", "batch-" + Guid.NewGuid().ToString("N"));
        var models = Enumerable.Range(1, 6).Select(i => new TemplateModel { Student = new PersonInfo { Name = $"Student {i}" }, Course = "Course A", Enrolled = new DateTime(2026, 1, i), Total = i * 10.25m }).ToArray();
        var progress = new List<BatchProgress>();
        var result = await Scribe.Template(template).Set("Shout", "batch").GenerateManyAsync(models, options =>
        {
            options.OutputDirectory = outputDir;
            options.FileName = model => $"certificate-{model.Student.Name.Replace(" ", "-", StringComparison.Ordinal)}.docx";
            options.MaxConcurrency = 3;
            options.Progress = new SyncProgress(progress);
        });
        Assert.True(result.Failed == 0, string.Join("; ", result.Items.Where(item => !item.Success).Select(item => item.Error)));
        Assert.Equal(6, result.Completed);
        Assert.False(result.Cancelled);
        Assert.Equal(6, progress.Count);
        foreach (var model in models)
        {
            var file = Path.Combine(outputDir, $"certificate-{model.Student.Name.Replace(" ", "-", StringComparison.Ordinal)}.docx");
            var text = WordTextExtractor.ExtractText(file);
            Assert.Contains(model.Student.Name, text);
            Assert.Contains($"Total: {model.Total.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)}", text);
            var otherName = models.First(m => !ReferenceEquals(m, model)).Student.Name;
            Assert.DoesNotContain(otherName, text);
        }

        var unsafeDir = Path.Combine(Path.GetTempPath(), "scribe-tests", "batch-unsafe-" + Guid.NewGuid().ToString("N"));
        var unsafeResult = await Scribe.Template(template).GenerateManyAsync(models.Take(2), options =>
        {
            options.OutputDirectory = unsafeDir;
            options.FileName = model => "../escape-" + model.Student.Name + ".docx";
        });
        Assert.Equal(2, unsafeResult.Failed);
        Assert.Equal(0, unsafeResult.Completed);
        Assert.False(File.Exists(Path.Combine(Path.GetTempPath(), "scribe-tests", "escape-Student 1.docx")));
        // Batch to PDF converts the rendered DOCX structurally.
        var pdfDir = Path.Combine(Path.GetTempPath(), "scribe-tests", "batch-pdf-" + Guid.NewGuid().ToString("N"));
        var pdfResult = await Scribe.Template(template).Set("Shout", "batch").GenerateManyAsync(models.Take(2), options =>
        {
            options.OutputDirectory = pdfDir;
            options.FileName = model => $"{model.Student.Name.Replace(" ", "-", StringComparison.Ordinal)}.pdf";
            options.MaxConcurrency = 2;
        });
        Assert.Equal(2, pdfResult.Completed);
        using var pdf = UglyToad.PdfPig.PdfDocument.Open(Path.Combine(pdfDir, "Student-1.pdf"));
        Assert.Contains("Student 1", string.Join(" ", pdf.GetPage(1).Text));
    }

    private sealed class SyncProgress(List<BatchProgress> progress) : IProgress<BatchProgress>
    {
        public void Report(BatchProgress value)
        {
            lock (progress)
            {
                progress.Add(value);
            }
        }
    }

    private static ScribeInvoiceItem Item(string description, decimal quantity, decimal unitPrice, decimal discountPercent = 0, decimal taxPercent = 0)
        => new() { Description = description, Quantity = quantity, UnitPrice = unitPrice, DiscountPercent = discountPercent, TaxRatePercent = taxPercent };

    [Fact]
    public void InvoiceCalculationsUseDecimalAndExplicitRounding()
    {
        var items = new[] { Item("Widget", 3, 19.99m, discountPercent: 10, taxPercent: 20), Item("Service", 1, 100m, taxPercent: 20) };
        var builder = Scribe.Invoice().Number("INV-2026-001").Seller(new ScribeParty { Name = "Seller LLC", Email = "billing@example.test" }).Customer("Customer Inc").Currency("EUR").Items(items).DueDate(new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero));
        var totals = builder.Calculate();
        Assert.Equal(2, totals.Lines.Count);
        Assert.Equal(59.97m, totals.Lines[0].Net);
        Assert.Equal(6.00m, totals.Lines[0].Discount);
        Assert.Equal(53.97m, totals.Lines[0].TaxableAmount);
        Assert.Equal(10.79m, totals.Lines[0].Tax);
        Assert.Equal(64.76m, totals.Lines[0].Total);
        Assert.Equal(159.97m, totals.Subtotal);
        Assert.Equal(6.00m, totals.DiscountTotal);
        Assert.Equal(153.97m, totals.TaxableSubtotal);
        Assert.Equal(30.79m, totals.TaxTotal);
        Assert.Equal(184.76m, totals.GrandTotal);
        var away = Scribe.Invoice().Seller("S").Customer("C").Items([Item("Half cent", 1, 0.125m)]).Rounding(MidpointRounding.AwayFromZero).Calculate();
        Assert.Equal(0.13m, away.GrandTotal);
        var even = Scribe.Invoice().Seller("S").Customer("C").Items([Item("Half cent", 1, 0.125m)]).Rounding(MidpointRounding.ToEven).Calculate();
        Assert.Equal(0.12m, even.GrandTotal);
        Assert.Throws<ScribeValidationException>(() => Scribe.Invoice().Seller("S").Customer("C").Items([]).Build());
        Assert.Throws<ScribeValidationException>(() => Scribe.Invoice().Seller("S").Customer("C").Items([Item("Bad", 1, 1, taxPercent: 150)]).Calculate());

        var pdfPath = TempFile(".pdf");
        var png = ScribeCharts.RenderPng(new ChartBuilder().Title("Logo").Bar(new[] { "A" }, new double?[] { 1 }), 1.0);
        Scribe.Invoice().Number("INV-2026-001").Seller(new ScribeParty { Name = "Seller LLC", AddressLine1 = "1 Market Street", Email = "billing@example.test" }).Customer(new ScribeParty { Name = "Customer Inc" }).Currency("EUR").Items(items).DueDate(new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero)).PaymentDetails("Bank transfer to the account supplied by the seller.").Notes("Thank you for your business.").Logo(png).QrCode("https://example.test/invoices/INV-2026-001").Save(pdfPath);
        using (var pdf = UglyToad.PdfPig.PdfDocument.Open(pdfPath))
        {
            var text = string.Join("\n", Enumerable.Range(1, pdf.NumberOfPages).Select(i => pdf.GetPage(i).Text));
            Assert.Contains("INV-2026-001", text);
            Assert.Contains("184.76", text);
            Assert.Contains("Customer Inc", text);
        }

        var data = new InvoiceBuilder().Number("X-1").Seller("S").Customer("C").Currency("EUR").Items(items);
        var jsonPath = TempFile(".json");
        data.Save(jsonPath);
        using var json = JsonDocument.Parse(File.ReadAllText(jsonPath));
        Assert.Equal("X-1", json.RootElement.GetProperty("number").GetString());
        Assert.Equal(184.76m, json.RootElement.GetProperty("totals").GetProperty("grandTotal").GetDecimal());
        var xlsxPath = TempFile(".xlsx");
        data.Save(xlsxPath);
        var invoiceWorkbook = ExcelDocumentReader.Read(xlsxPath);
        Assert.Equal("Invoice", invoiceWorkbook.Sheets[0].Name);
        Assert.Contains(invoiceWorkbook.Sheets[0].Cells.Values, cell => Equals(cell.Value, "Widget"));
        var csvPath = TempFile(".csv");
        data.Save(csvPath);
        Assert.Contains("Widget", File.ReadAllText(csvPath));
    }

    [Fact]
    public void CertificateGeneratesPdfWithRecipientCourseIdAndUserQrData()
    {
        var png = ScribeCharts.RenderPng(new ChartBuilder().Title("Logo").Bar(new[] { "A" }, new double?[] { 1 }), 1.0);
        var pdfPath = TempFile(".pdf");
        Scribe.Certificate()
            .Recipient("Олена Коваленко")
            .Title("Certificate of Completion")
            .Course("AI & Digital Skills")
            .Issuer("Sunmeat Academy")
            .Instructor("Oleksandr Zahoruiko")
            .IssuedOn(new DateTime(2026, 12, 16))
            .CertificateId("CERT-2026-00042")
            .QrCode("https://example.test/verify/CERT-2026-00042")
            .Logo(png)
            .Theme(CertificateTheme.Elegant)
            .Save(pdfPath);
        using var pdf = UglyToad.PdfPig.PdfDocument.Open(pdfPath);
        Assert.Equal(1, pdf.NumberOfPages);
        var text = pdf.GetPage(1).Text;
        Assert.Contains("Олена Коваленко", text);
        Assert.Contains("AI & Digital Skills", text);
        Assert.Contains("CERT-2026-00042", text);
        Assert.Throws<ScribeValidationException>(() => Scribe.Certificate().Build());
        Assert.NotEmpty(Scribe.Certificate().Recipient("Test").ToPdf());
    }

    [Fact]
    public async Task ConversionMatrixProducesDocumentsAndReportsUnsupportedPairs()
    {
        Assert.False(Scribe.CanConvert(ScribeFormat.Pdf, ScribeFormat.Docx));
        Assert.True(Scribe.CanConvert(ScribeFormat.Markdown, ScribeFormat.Pdf));
        Assert.True(Scribe.CanConvert(ScribeFormat.Csv, ScribeFormat.Xlsx));
        Assert.Contains(Scribe.ConversionCapabilities, capability => capability.Source == ScribeFormat.Docx && capability.Destination == ScribeFormat.Pdf);
        var md = TempFile(".md");
        await File.WriteAllTextAsync(md, "# Conversion Title\n\nHello **Scribe** world.\n\n- One\n- Two\n");
        var mdPdf = TempFile(".pdf");
        var mdResult = await Scribe.ConvertAsync(md, mdPdf);
        Assert.True(mdResult.Success, mdResult.Error);
        Assert.Equal(ScribeFormat.Markdown, mdResult.SourceFormat);
        Assert.Equal(ScribeFormat.Pdf, mdResult.DestinationFormat);
        Assert.True(mdResult.Duration > TimeSpan.Zero);
        using (var pdf = UglyToad.PdfPig.PdfDocument.Open(mdPdf))
        {
            var text = pdf.GetPage(1).Text;
            Assert.Contains("Conversion Title", text);
            Assert.Contains("Scribe", text);
        }

        var csvSource = TempFile(".csv");
        await File.WriteAllTextAsync(csvSource, "Name,Score\nOlena,94.5\nIvan,72\n");
        var xlsx = TempFile(".xlsx");
        var csvToXlsx = await Scribe.ConvertAsync(csvSource, xlsx);
        Assert.True(csvToXlsx.Success, csvToXlsx.Error);
        var read = ExcelDocumentReader.Read(xlsx).Sheets[0];
        Assert.Equal("Name", read.Cells[ScribeCellAddress.Parse("A1")].Value);
        Assert.Equal("Olena", read.Cells[ScribeCellAddress.Parse("A2")].Value);
        var csvBack = TempFile(".csv");
        var xlsxToCsv = await Scribe.ConvertAsync(xlsx, csvBack);
        Assert.True(xlsxToCsv.Success, xlsxToCsv.Error);
        Assert.Contains("Olena", File.ReadAllText(csvBack));

        var docx = TempFile(".docx");
        Scribe.Word().Title("Source Report").Paragraph("Content that will be converted.").Save(docx);
        var docxPdf = TempFile(".pdf");
        var docxToPdf = await Scribe.ConvertAsync(docx, docxPdf);
        Assert.True(docxToPdf.Success, docxToPdf.Error);
        using (var pdf = UglyToad.PdfPig.PdfDocument.Open(docxPdf))
        {
            Assert.Contains("Content that will be converted.", pdf.GetPage(1).Text);
        }

        var unsupportedTarget = TempFile(".docx");
        var unsupported = await Scribe.ConvertAsync(mdPdf, unsupportedTarget);
        Assert.False(unsupported.Success);
        Assert.Contains("not implemented", unsupported.Error, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(unsupportedTarget));
        var original = await File.ReadAllTextAsync(md);
        var samePath = await Scribe.ConvertAsync(md, md);
        Assert.False(samePath.Success);
        Assert.Equal(original, await File.ReadAllTextAsync(md));
    }

    [Fact]
    public void PackageGuardsRejectZipSlipZipBombsMacrosAndUnsafeImages()
    {
        using var normal = new MemoryStream();
        using (var zip = new ZipArchive(normal, ZipArchiveMode.Create, true))
        {
            var entry = zip.CreateEntry("safe.txt");
            using var writer = new StreamWriter(entry.Open());
            writer.Write("hello");
        }
        normal.Position = 0;
        ScribePackageGuard.ValidateZip(normal);
        Assert.False(ScribePackageGuard.ContainsMacros(normal));

        using var traversal = new MemoryStream();
        using (var zip = new ZipArchive(traversal, ZipArchiveMode.Create, true))
        {
            var entry = zip.CreateEntry("../evil.txt");
            using var writer = new StreamWriter(entry.Open());
            writer.Write("escape");
        }
        traversal.Position = 0;
        Assert.Throws<ScribeValidationException>(() => ScribePackageGuard.ValidateZip(traversal));

        using var bomb = new MemoryStream();
        using (var zip = new ZipArchive(bomb, ZipArchiveMode.Create, true))
        {
            var entry = zip.CreateEntry("big.bin", CompressionLevel.Optimal);
            using var writer = entry.Open();
            writer.Write(new byte[4_000_000]);
        }
        bomb.Position = 0;
        Assert.Throws<ScribeValidationException>(() => ScribePackageGuard.ValidateZip(bomb));
        Assert.Throws<ScribeValidationException>(() => ScribePackageGuard.ValidateZip(normal, new ScribePackageLimits { MaxEntries = 0 }));

        using var macro = new MemoryStream();
        using (var zip = new ZipArchive(macro, ZipArchiveMode.Create, true))
        {
            zip.CreateEntry("word/vbaProject.bin");
        }
        macro.Position = 0;
        Assert.True(ScribePackageGuard.ContainsMacros(macro));

        Assert.Throws<ScribeValidationException>(() => ScribeImageLoader.FromBytes(Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>")));
        var fakePng = new byte[33];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(fakePng, 0);
        fakePng[16] = 1; fakePng[19] = 0;
        fakePng[20] = 1; fakePng[23] = 0;
        Assert.Throws<ScribeValidationException>(() => ScribeImageLoader.FromBytes(fakePng));
        Assert.Throws<ScribeValidationException>(() => ScribeImageLoader.FromBytes([1, 2, 3, 4, 5]));
        var png = ScribeCharts.RenderPng(new ChartBuilder().Title("Safe").Bar(new[] { "A" }, new double?[] { 1 }), 1.0);
        var loaded = ScribeImageLoader.FromBytes(png);
        Assert.Equal("image/png", loaded.MediaType);
    }
}
