using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Xunit;

namespace Sunmeat.Scribe.Tests;

public sealed class SmokeTests
{
    private static readonly string Output = Path.Combine(Path.GetTempPath(), "scribe-tests-" + Guid.NewGuid().ToString("N"));

    public sealed class Student
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal Score { get; set; }
        public DateTime Enrolled { get; set; }
    }

    private static readonly Student[] Students =
    [
        new() { Name = "Олена Коваленко", Email = "olena@example.test", Score = 94.5m, Enrolled = new DateTime(2026, 9, 1) },
        new() { Name = "Élodie Durand", Email = "elodie@example.test", Score = 88.25m, Enrolled = new DateTime(2026, 9, 2) },
        new() { Name = "Іван Петренко", Email = "ivan@example.test", Score = 71.75m, Enrolled = new DateTime(2026, 9, 3) },
    ];

    [Fact]
    public void GeneratesPdfWithExtractableText()
    {
        Directory.CreateDirectory(Output);
        var path = Path.Combine(Output, "hello.pdf");
        var result = Scribe.Document()
            .Title("Hello, world!")
            .Paragraph("My first document. Українські символи: І ї Є є Ґ ґ. Élodie.")
            .PageNumbers()
            .Save(path);
        Assert.True(File.Exists(path));
        Assert.Equal(1, result.PageCount);
        using var doc = UglyToad.PdfPig.PdfDocument.Open(path);
        Assert.Equal(1, doc.NumberOfPages);
        var text = doc.GetPage(1).Text;
        Assert.Contains("Hello, world!", text);
        Assert.Contains("Українські", text);
        Assert.Contains("Ґ", text);
    }

    [Fact]
    public void GeneratesValidDocx()
    {
        Directory.CreateDirectory(Output);
        var path = Path.Combine(Output, "doc.docx");
        var result = Scribe.Word()
            .Title("Application Documentation")
            .Heading("Introduction")
            .Paragraph("Welcome to the application.")
            .Bullets("One", "Two")
            .Table(Students, table => table.Column(x => x.Name, "Name").Column(x => x.Score, "Score"))
            .Save(path);
        Assert.True(File.Exists(path));
        using var package = WordprocessingDocument.Open(path, false);
        var validator = new OpenXmlValidator(DocumentFormat.OpenXml.FileFormatVersions.Office2019);
        var errors = validator.Validate(package).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors.Take(8).Select(e => $"{e.Description} @ {e.Path?.XPath}")));
        var text = string.Concat(package.MainDocumentPart!.Document!.Body!.Descendants<DocumentFormat.OpenXml.Wordprocessing.Text>().Select(t => t.Text));
        Assert.Contains("Application Documentation", text);
        Assert.Contains("Олена Коваленко", text);
    }

    [Fact]
    public void GeneratesValidXlsx()
    {
        Directory.CreateDirectory(Output);
        var path = Path.Combine(Output, "users.xlsx");
        Scribe.Excel()
            .Sheet("Users")
            .Table(Students)
            .FreezeHeader()
            .AutoFit()
            .Save(path);
        Assert.True(File.Exists(path));
        using var package = SpreadsheetDocument.Open(path, false);
        var validator = new OpenXmlValidator(DocumentFormat.OpenXml.FileFormatVersions.Office2019);
        var errors = validator.Validate(package).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors.Take(8).Select(e => $"{e.Description} @ {e.Path?.XPath}")));
        var workbook = ExcelDocumentReader.Read(path);
        Assert.Single(workbook.Sheets);
        Assert.Equal("Users", workbook.Sheets[0].Name);
        Assert.Equal("Олена Коваленко", workbook.Sheets[0].Cells[ScribeCellAddress.Parse("A2")].Value);
    }

    [Fact]
    public void GeneratesValidPptx()
    {
        Directory.CreateDirectory(Output);
        var path = Path.Combine(Output, "presentation.pptx");
        Scribe.Presentation()
            .Theme(ScribeTheme.Modern)
            .Slide(slide => slide.Title("My Project").Subtitle("Overview"))
            .Slide(slide => slide.Title("Introduction").Paragraph("Project overview"))
            .Slide(slide => slide
                .Title("Technologies")
                .Bullets("C#", ".NET", "ASP.NET Core"))
            .Save(path);
        Assert.True(File.Exists(path));
        using var package = PresentationDocument.Open(path, false);
        var validator = new OpenXmlValidator(DocumentFormat.OpenXml.FileFormatVersions.Office2019);
        var errors = validator.Validate(package).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors.Take(10).Select(e => $"{e.Description} @ {e.Path?.XPath}")));
        Assert.Equal(3, package.PresentationPart!.Presentation!.SlideIdList!.Elements<DocumentFormat.OpenXml.Presentation.SlideId>().Count());
    }

    [Fact]
    public void GeneratesHtmlAndMarkdown()
    {
        var document = Scribe.Report()
            .Title("Application Statistics")
            .Metric("Revenue", 125000m, format: "N2")
            .Metric("Orders", 42)
            .Chart(chart => chart.Title("Monthly").Bar(new[] { "Jan", "Feb", "Mar" }, new double?[] { 10.0, 20.0, 15.0 }).ShowLegend())
            .SearchableTable(Students)
            .Build();
        var html = document.ToString(ScribeFormat.Html);
        Assert.Contains("Application Statistics", html);
        Assert.Contains("data-scribe-table=\"true\"", html);
        Assert.Contains("<svg", html);
        var markdown = document.ToString(ScribeFormat.Markdown);
        Assert.Contains("# Application Statistics", markdown);
        Assert.Contains("| Name |", markdown);
    }
}
