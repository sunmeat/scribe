using System.Globalization;
using System.Text;
using Sunmeat.Scribe;

// Isolated consumer smoke test. It must compile and run using only the installed
// Sunmeat.Scribe 1.0.0 NuGet package (no ProjectReference, no direct DLL/source links).
var output = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "scribe-consumer-out"));
Directory.CreateDirectory(output);
var checks = 0;

void Check(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException("CONSUMER CHECK FAILED: " + message);
    }

    checks++;
}

void CheckFile(string path, long minimumBytes = 200, string? magic = null)
{
    Check(File.Exists(path), "missing output file " + path);
    var info = new FileInfo(path);
    Check(info.Length >= minimumBytes, $"file too small: {path} ({info.Length} bytes)");
    if (magic is not null)
    {
        var bytes = File.ReadAllBytes(path);
        Check(Encoding.ASCII.GetString(bytes, 0, Math.Min(magic.Length, bytes.Length)).StartsWith(magic, StringComparison.Ordinal), $"unexpected magic for {path}");
    }
}

var people = new[]
{
    new Person { Id = 1, Name = "Олена Коваленко", Email = "olena@example.test", Score = 94.5m, Enrolled = new DateTime(2026, 9, 1), Active = true },
    new Person { Id = 2, Name = "Élodie Durand", Email = "elodie@example.test", Score = 88.25m, Enrolled = new DateTime(2026, 9, 2), Active = false },
    new Person { Id = 3, Name = "Ґанна Їжакевич", Email = "hanna@example.test", Score = 77.0m, Enrolled = new DateTime(2026, 9, 3), Active = true },
};

// PDF
var pdfPath = Path.Combine(output, "report.pdf");
Scribe.Document().Theme(ScribeTheme.Modern).Title("Звіт про продажі — Київ, Україна")
    .Paragraph("Український текст: І ї Ї є Є ґ Ґ. Élodie façade.").Table(people)
    .Header(h => h.Text("Sunmeat.Scribe consumer")).Footer(f => f.Align(ScribeTextAlignment.Center).PageNumber("Page ")).Save(pdfPath);
CheckFile(pdfPath, 1500, "%PDF-");
var ukrainianPdf = Path.Combine(output, "ukrainian.pdf");
Scribe.Pdf().Title("Український звіт").Paragraph("Кирилиця: Олена, Їжак, Ґанна.").Save(ukrainianPdf);
CheckFile(ukrainianPdf, 1000, "%PDF-");

// DOCX generate, read and edit
var docxPath = Path.Combine(output, "document.docx");
Scribe.Word().Title("Consumer document").Paragraph("Hello {{Name}} — Українська: І ї Є є Ґ ґ").Paragraph("Score: {{Score}}")
    .Heading("People", 2).Table(people).Save(docxPath);
CheckFile(docxPath, 1000, "PK");
Check(WordTextExtractor.ExtractText(docxPath).Contains("{{Name}}", StringComparison.Ordinal), "DOCX text extraction lost placeholder");
var importedDocx = WordDocumentReader.Import(docxPath);
Check(importedDocx.Document.Blocks.OfType<ScribeHeading>().Any(h => h.Text == "People"), "WordDocumentReader did not import heading");
var editedDocx = Path.Combine(output, "document-edited.docx");
using (var editor = WordDocumentEditor.Open(docxPath))
{
    editor.Replace("{{Name}}", "Олена Коваленко").Replace("{{Score}}", 94.5m, "N2");
    editor.AppendParagraph("Edited by the NuGet consumer", 2);
    editor.SaveAs(editedDocx);
}
var editedText = WordTextExtractor.ExtractText(editedDocx);
Check(editedText.Contains("Hello Олена Коваленко", StringComparison.Ordinal), "DOCX editor did not replace placeholder");
Check(editedText.Contains("Score: 94.50", StringComparison.Ordinal) && editedText.Contains("Edited by the NuGet consumer", StringComparison.Ordinal), "DOCX editor output incomplete");

// XLSX generate, read and typed import
var xlsxPath = Path.Combine(output, "students.xlsx");
var workbookBuilder = Scribe.Excel();
workbookBuilder.Sheet("Students").Table(people, table => table
    .Column(x => x.Id, "Id").Column(x => x.Name, "Name").Column(x => x.Email, "Email").Column(x => x.Score, "Score")
    .Column(x => x.Enrolled, "Enrolled").Column(x => x.Active, "Active")).FreezeHeader().AutoFit();
workbookBuilder.Save(xlsxPath);
CheckFile(xlsxPath, 1000, "PK");
var workbook = ExcelDocumentReader.Read(xlsxPath);
Check(workbook.Sheets.Count == 1 && workbook.Sheets[0].Name == "Students", "XLSX workbook/sheet read mismatch");
Check(Equals(workbook.Sheets[0].Cells[ScribeCellAddress.Parse("B2")].Value, "Олена Коваленко"), "XLSX read lost Ukrainian text");
var typedImport = Scribe.Excel().Open(xlsxPath).Sheet("Students").Read<Person>();
Check(typedImport.Errors.Count == 0 && typedImport.Rows.Count == people.Length, "XLSX typed import failed: " + string.Join("; ", typedImport.Errors.Select(e => e.Message)));
Check(typedImport.Rows[0].Score == 94.5m && typedImport.Rows[1].Name == "Élodie Durand", "XLSX typed import values differ");

// PPTX
var pptxPath = Path.Combine(output, "presentation.pptx");
Scribe.Presentation().Theme(ScribeTheme.Modern)
    .Slide(slide => slide.Title("AI & Digital Skills").Bullets("PDF", "DOCX", "XLSX", "PPTX"))
    .Slide(slide => slide.Title("Students").Table(people))
    .Slide(slide => slide.Layout(ScribeSlideLayout.Statistics).Title("Statistics").Metric("Students", people.Length.ToString(CultureInfo.InvariantCulture)).Metric("Average", "86.58"))
    .Save(pptxPath);
CheckFile(pptxPath, 3000, "PK");

// HTML and Markdown
var htmlPath = Path.Combine(output, "report.html");
Scribe.Report().Theme(ScribeTheme.Modern).Title("Interactive report").Metric("Students", people.Length).SearchableTable(people)
    .Save(htmlPath);
CheckFile(htmlPath, 3000);
var html = File.ReadAllText(htmlPath, Encoding.UTF8);
Check(html.Contains("Олена Коваленко", StringComparison.Ordinal) && html.Contains("data-scribe-table", StringComparison.Ordinal), "HTML report content missing");
var markdownPath = Path.Combine(output, "report.md");
Scribe.Markdown().Title("Consumer documentation").Heading("Students", 2).Table(people).Save(markdownPath);
var markdown = File.ReadAllText(markdownPath, Encoding.UTF8);
Check(markdown.Contains("# Consumer documentation", StringComparison.Ordinal) && markdown.Contains("Олена Коваленко", StringComparison.Ordinal), "Markdown content missing");
var importedMarkdown = ScribeMarkdown.Import(markdown);
Check(importedMarkdown.Blocks.Any(), "Markdown import returned no blocks");

// CSV and TSV export + import
var csvPath = Path.Combine(output, "people.csv");
var csvExport = Scribe.Export(people, csvPath);
Check(csvExport.Format == ScribeFormat.Csv, "CSV export format mismatch");
var csvText = File.ReadAllText(csvPath, Encoding.UTF8);
var csvRows = CsvReader.ReadRows(new StringReader(csvText)).ToList();
Check(csvRows.Count == people.Length + 1 && csvRows[0].Contains("Name"), "CSV parser row/header mismatch");
var csvImported = new ScribeCsvBuilder().Read<Person>(new StringReader(csvText));
Check(csvImported.Errors.Count == 0 && csvImported.Rows.Count == people.Length && csvImported.Rows[0].Name == "Олена Коваленко", "CSV typed import mismatch");
var tsvText = new ScribeCsvBuilder().Delimiter('\t').ToCsv(people);
var tsvPath = Path.Combine(output, "people.tsv");
File.WriteAllText(tsvPath, tsvText, new UTF8Encoding(false));
Check(tsvText.Contains('\t') && CsvReader.ReadRows(new StringReader(tsvText), '\t').Count() == people.Length + 1, "TSV export mismatch");
var tsvImported = new ScribeCsvBuilder().Delimiter('\t').Read<Person>(new StringReader(tsvText));
Check(tsvImported.Errors.Count == 0 && tsvImported.Rows.Count == people.Length && tsvImported.Rows[2].Name == "Ґанна Їжакевич", "TSV typed import mismatch");

// Charts, QR and barcodes
var months = new[] { "Jan", "Feb", "Mar" };
var revenue = new[] { 12.0, 18.5, 21.0 };
var chart = Scribe.Chart().Title("Monthly revenue").Bar(months, revenue).Line(months, new[] { 10.0, 14.0, 19.0 }).ShowLegend().ShowValues().Build();
var svg = ScribeCharts.RenderSvg(chart);
var chartPng = ScribeCharts.RenderPng(chart, 1.5);
File.WriteAllText(Path.Combine(output, "chart.svg"), svg, new UTF8Encoding(false));
File.WriteAllBytes(Path.Combine(output, "chart.png"), chartPng);
Check(svg.Contains("<svg", StringComparison.Ordinal) && svg.Contains("Monthly revenue", StringComparison.Ordinal), "chart SVG missing");
Check(chartPng.Length > 1000 && chartPng[0] == 0x89 && chartPng[1] == 0x50 && chartPng[2] == 0x4E && chartPng[3] == 0x47, "chart PNG signature mismatch");
var qr = ScribeBarcodes.GenerateQr("https://example.test/verify/CERT-2026-001");
var qrPng = qr.ToPng(4);
File.WriteAllBytes(Path.Combine(output, "qr.png"), qrPng);
Check(qrPng.Length > 400 && qrPng[0] == 0x89 && qrPng[1] == 0x50, "QR PNG missing");
var barcode = ScribeBarcodes.GenerateBarcode(new ScribeBarcode("INV-2026-001", ScribeBarcodeFormat.Code128));
var barcodeSvg = barcode.ToSvg();
File.WriteAllText(Path.Combine(output, "barcode.svg"), barcodeSvg, new UTF8Encoding(false));
Check(barcodeSvg.Contains("<svg", StringComparison.Ordinal), "barcode SVG missing");

// Certificates and invoices
var certificatePath = Path.Combine(output, "certificate.pdf");
Scribe.Certificate().Recipient("Олена Коваленко").Title("Certificate of Completion").Course("AI & Digital Skills")
    .Issuer("Example Academy").Instructor("Oleksandr Zahoruiko").IssuedOn(new DateTime(2026, 12, 16))
    .CertificateId("CERT-2026-001").QrCode("https://example.test/verify/CERT-2026-001").Theme(CertificateTheme.Elegant).Save(certificatePath);
CheckFile(certificatePath, 3000, "%PDF-");
var invoiceItems = new[]
{
    new ScribeInvoiceItem { Description = "Widget", Quantity = 3, UnitPrice = 19.99m, DiscountPercent = 10, TaxRatePercent = 20 },
    new ScribeInvoiceItem { Description = "Service", Quantity = 1, UnitPrice = 100m, TaxRatePercent = 20 },
};
var invoiceBuilder = Scribe.Invoice().Number("INV-2026-001").Seller("Seller LLC").Customer("Customer Inc").Currency("EUR").Items(invoiceItems);
var totals = invoiceBuilder.Calculate();
Check(totals.GrandTotal == 184.76m, $"invoice grand total mismatch: {totals.GrandTotal}");
var invoicePath = Path.Combine(output, "invoice.pdf");
invoiceBuilder.Save(invoicePath);
CheckFile(invoicePath, 3000, "%PDF-");

// Word templates, nested data, formatting and batch generation
var templatePath = Path.Combine(output, "certificate-template.docx");
Scribe.Word().Title("Certificate template").Paragraph("Recipient: {{Name}}").Paragraph("Score: {{Score:N2}}").Paragraph("Enrolled: {{Enrolled:yyyy-MM-dd}}").Save(templatePath);
var templateModel = new TemplateModel { Id = 1, Name = "Олена Коваленко", Score = 94.5m, Enrolled = new DateTime(2026, 9, 1) };
var templateResultPath = Path.Combine(output, "certificate-from-template.docx");
Scribe.Template(templatePath).WithModel(templateModel).Save(templateResultPath);
var templateText = WordTextExtractor.ExtractText(templateResultPath);
Check(templateText.Contains("Recipient: Олена Коваленко", StringComparison.Ordinal) && templateText.Contains("Score: 94.50", StringComparison.Ordinal) && templateText.Contains("Enrolled: 2026-09-01", StringComparison.Ordinal), "template substitution mismatch");
var batchDirectory = Path.Combine(output, "batch");
var progress = new CountingProgress();
var batchModels = new[]
{
    new TemplateModel { Id = 1, Name = "Олена Коваленко", Score = 94.5m, Enrolled = new DateTime(2026, 9, 1) },
    new TemplateModel { Id = 2, Name = "Élodie Durand", Score = 88.25m, Enrolled = new DateTime(2026, 9, 2) },
};
var batchResult = await Scribe.Template(templatePath).GenerateManyAsync(batchModels, options =>
{
    options.OutputDirectory = batchDirectory;
    options.FileName = model => $"certificate-{model.Id}.docx";
    options.MaxConcurrency = 2;
    options.Progress = progress;
});
Check(batchResult.Completed == 2 && batchResult.Failed == 0 && !batchResult.Cancelled, "batch generation failed: " + string.Join("; ", batchResult.Items.Where(i => !i.Success).Select(i => i.Error)));
Check(File.Exists(Path.Combine(batchDirectory, "certificate-1.docx")) && File.Exists(Path.Combine(batchDirectory, "certificate-2.docx")), "batch outputs missing");
Check(WordTextExtractor.ExtractText(Path.Combine(batchDirectory, "certificate-2.docx")).Contains("Élodie Durand", StringComparison.Ordinal), "batch item content mismatch");

// Flat JSON export (Scribe.Export)
var jsonPath = Path.Combine(output, "people.json");
var jsonExport = Scribe.Export(people, jsonPath);
Check(jsonExport.Format == ScribeFormat.Json && File.ReadAllText(jsonPath, Encoding.UTF8).Contains("Олена Коваленко", StringComparison.Ordinal), "flat JSON export mismatch");

// Structural conversions
var markdownSource = Path.Combine(output, "conversion.md");
File.WriteAllText(markdownSource, "# Conversion title\n\nHello **Scribe** from Markdown.\n\n- One\n- Two\n", new UTF8Encoding(false));
var markdownToPdf = await Scribe.ConvertAsync(markdownSource, Path.Combine(output, "converted-markdown.pdf"));
Check(markdownToPdf.Success && File.Exists(Path.Combine(output, "converted-markdown.pdf")), "Markdown->PDF conversion failed: " + markdownToPdf.Error);
var csvToXlsx = await Scribe.ConvertAsync(csvPath, Path.Combine(output, "converted-csv.xlsx"));
Check(csvToXlsx.Success && File.Exists(Path.Combine(output, "converted-csv.xlsx")), "CSV->XLSX conversion failed: " + csvToXlsx.Error);
var xlsxToCsv = await Scribe.ConvertAsync(xlsxPath, Path.Combine(output, "converted-xlsx.csv"));
Check(xlsxToCsv.Success && File.Exists(Path.Combine(output, "converted-xlsx.csv")), "XLSX->CSV conversion failed: " + xlsxToCsv.Error);
var docxToPdf = await Scribe.ConvertAsync(docxPath, Path.Combine(output, "converted-docx.pdf"));
Check(docxToPdf.Success && File.Exists(Path.Combine(output, "converted-docx.pdf")), "DOCX->PDF conversion failed: " + docxToPdf.Error);
Check(!Scribe.CanConvert(ScribeFormat.Pdf, ScribeFormat.Docx), "PDF->DOCX should not be advertised");
var unsupportedConversion = await Scribe.ConvertAsync(Path.Combine(output, "converted-markdown.pdf"), Path.Combine(output, "unsupported.docx"));
Check(!unsupportedConversion.Success, "unsupported conversion should return failed result");

Console.WriteLine($"CONSUMER SMOKE PASSED: {checks} checks, {Directory.GetFiles(output, "*", SearchOption.AllDirectories).Length} output files, package version 1.0.0");

public sealed class Person
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public DateTime Enrolled { get; set; }
    public bool Active { get; set; }
}

public sealed class TemplateModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public DateTime Enrolled { get; set; }
}

public sealed class CountingProgress : IProgress<BatchProgress>
{
    private int _count;
    public int Count => Volatile.Read(ref _count);
    public void Report(BatchProgress value) => Interlocked.Increment(ref _count);
}
