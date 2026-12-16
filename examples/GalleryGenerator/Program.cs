using System.Globalization;
using System.Text;
using Sunmeat.Scribe;

// Gallery generator: all data is synthetic. Usage: dotnet run --project examples/GalleryGenerator -c Release -- <output-directory>
var output = Path.GetFullPath(args.Length > 0 ? args[0] : "examples/gallery/out");
var templatesRoot = Path.GetFullPath(Path.Combine(output, "..", "..", "..", "templates"));
foreach (var folder in new[] { "business", "education", "development", "personal" })
{
    Directory.CreateDirectory(Path.Combine(output, folder));
}

Directory.CreateDirectory(templatesRoot);
Directory.CreateDirectory(Path.Combine(templatesRoot, "en"));
Directory.CreateDirectory(Path.Combine(templatesRoot, "uk"));

var culture = CultureInfo.GetCultureInfo("en-US");
var students = new[]
{
    new Student(1, "Олена Коваленко", "olena@example.test", 94.5m, new DateTime(2026, 9, 1)),
    new Student(2, "Élodie Durand", "elodie@example.test", 88.25m, new DateTime(2026, 9, 2)),
    new Student(3, "Іван Петренко", "ivan@example.test", 76.5m, new DateTime(2026, 9, 3)),
    new Student(4, "Maya Chen", "maya@example.test", 91m, new DateTime(2026, 9, 4)),
    new Student(5, "Omar Haddad", "omar@example.test", 82.75m, new DateTime(2026, 9, 5)),
};

// Business — invoice PDF
var invoiceItems = new[]
{
    new ScribeInvoiceItem { Description = "Scribe document platform — annual subscription", Quantity = 1, UnitPrice = 1200m, DiscountPercent = 0, TaxRatePercent = 20 },
    new ScribeInvoiceItem { Description = "Custom report template design", Quantity = 3, UnitPrice = 240m, DiscountPercent = 5, TaxRatePercent = 20 },
    new ScribeInvoiceItem { Description = "Onboarding workshop", Quantity = 1, UnitPrice = 450m, DiscountPercent = 0, TaxRatePercent = 20 },
};

var invoice = Scribe.Invoice()
    .Number("INV-2026-001")
    .IssueDate(new DateTimeOffset(2026, 11, 16, 0, 0, 0, TimeSpan.Zero))
    .DueDate(new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero))
    .Seller(new ScribeParty { Name = "Northwind Studio LLC", AddressLine1 = "12 Market Street", City = "Kyiv", PostalCode = "01001", Country = "Ukraine", Email = "billing@northwind.example", TaxId = "UA-000000000" })
    .Customer(new ScribeParty { Name = "Example Learning Ltd", AddressLine1 = "48 Oak Avenue", City = "Lviv", PostalCode = "79000", Country = "Ukraine", Email = "accounts@example.test" })
    .Currency("EUR")
    .Theme(ScribeTheme.Modern)
    .Items(invoiceItems)
    .PaymentDetails("Bank transfer to Northwind Studio LLC. Reference the invoice number.")
    .Notes("Thank you for choosing Sunmeat.Scribe. All figures are synthetic demonstration data.");
invoice.Save(Path.Combine(output, "business", "invoice.pdf"));

var months = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun" };
var revenue = new[] { 18200.0, 21500.0, 19800.0, 24200.0, 27600.0, 31900.0 };
var growthChart = Scribe.Chart().Title("Revenue, EUR").Bar(months, revenue).Line(months, new[] { 17000.0, 19500.0, 21000.0, 23000.0, 26000.0, 29500.0 }).ShowLegend().ShowValues();

// Business — annual report PDF
Scribe.Report()
    .Theme(ScribeTheme.Corporate)
    .Title("Northwind Studio")
    .Subtitle("Annual Report 2026 · synthetic demonstration data")
    .PageNumbers()
    .Metric("Revenue", 148250m, "EUR, FY2026", "N0")
    .Metric("Projects delivered", 42, "across 9 clients")
    .Metric("Client retention", "94%", "rolling 12 months")
    .Metric("Team members", 18, "full-time")
    .Heading("Executive summary", 2)
    .Paragraph("The studio grew across all quarters of the synthetic reporting year. Delivery capacity improved while client satisfaction remained high. All figures on this page were generated for demonstration purposes and do not describe a real company.")
    .Heading("Quarterly performance", 2)
    .Chart(growthChart.Build())
    .Table(students, table => table.Column(x => x.Name, "Client contact").Column(x => x.Email, "Email").Column(x => x.Score, "Satisfaction", "0.0").Caption("Synthetic client satisfaction summary").AlternatingRows())
    .Heading("Priorities for next year", 2)
    .Bullets("Deepen the document automation portfolio", "Expand educational template packs", "Improve accessibility of interactive reports")
    .Quote("Every document tells a story.", "Sunmeat.Scribe")
    .Save(Path.Combine(output, "business", "annual-report.pdf"));

// Business — commercial proposal DOCX
Scribe.Word()
    .Theme(ScribeTheme.Modern)
    .Title("Commercial Proposal")
    .Subtitle("Document automation for Example Learning Ltd")
    .Paragraph("Prepared by Northwind Studio LLC · Proposal number P-2026-014")
    .Heading("Scope", 2)
    .Bullets("Unified document model and themes", "PDF, Word, Excel and PowerPoint export", "Interactive HTML reports", "Personalized certificate batch generation")
    .Heading("Investment", 2)
    .Table(invoiceItems, table => table.Column(x => x.Description, "Item").Column(x => x.Quantity, "Qty").Column(x => x.UnitPrice, "Unit price", "N2").Column(x => x.TaxRatePercent, "Tax %", "0"))
    .Paragraph("This proposal is a synthetic demonstration and is not a binding offer.")
    .Save(Path.Combine(output, "business", "commercial-proposal.docx"));

// Business — product catalog PDF
Scribe.Report().Theme(ScribeTheme.Elegant).Title("Product Catalog").Subtitle("Document tooling for modern .NET teams").PageNumbers()
    .Table(students, table => table.Column(x => x.Id, "Code").Column(x => x.Name, "Product").Column(x => x.Score, "Rating", "0.0").AlternatingRows().ShowBorders())
    .Paragraph("Synthetic catalog. Prices and ratings are illustrative only.")
    .Save(Path.Combine(output, "business", "product-catalog.pdf"));

// Education — certificate and diploma
var seal = ScribeCharts.RenderPng(Scribe.Chart().Title("S").Bar(new[] { "A", "B" }, new[] { 1.0, 2.0 }).Theme(ChartTheme.Minimal).Size(400, 160), 1.0);
Scribe.Certificate().Recipient("Олена Коваленко").Title("Certificate of Completion").Course("AI & Digital Skills").Issuer("Example Academy").Instructor("Oleksandr Zahoruiko").IssuedOn(new DateTime(2026, 12, 16)).CertificateId("CERT-2026-00042").QrCode("https://example.test/verify/CERT-2026-00042").Theme(CertificateTheme.Elegant).Save(Path.Combine(output, "education", "certificate.pdf"));
Scribe.Templates.Diploma("uk").Recipient("Олена Коваленко").Course("Прикладна інформатика").Issuer("Прикладний університет").Instructor("Олександр Загоруйко").IssuedOn(new DateTime(2026, 6, 30)).CertificateId("DIP-2026-001").Theme(CertificateTheme.Academic).Save(Path.Combine(output, "education", "diploma.pdf"));

// Education — students workbook
var wb = Scribe.Excel(); wb.ApplyTheme(ScribeTheme.Modern);
wb.Sheet("Students").Table(students, table => table.Column(x => x.Id, "ID").Column(x => x.Name, "Student").Column(x => x.Email, "Email").Column(x => x.Score, "Score", "0.00").Column(x => x.Enrolled, "Enrolled")).FreezeHeader().AutoFit().ApplyTheme(ScribeTheme.Modern);
wb.Metadata(m => m.Title("Synthetic Students"));
wb.Save(Path.Combine(output, "education", "students.xlsx"));

// Education — grade report
Scribe.Report().Theme(ScribeTheme.Modern).Title("Grade Report").Subtitle("AI & Digital Skills · Autumn 2026").PageNumbers()
    .Metric("Average score", students.Average(s => s.Score), format: "0.00").Metric("Students", students.Length).Metric("Passed", students.Count(s => s.Score >= 80))
    .Heading("Results", 2).Table(students, table => table.Column(x => x.Name, "Name").Column(x => x.Email, "Email").Column(x => x.Score, "Score", "0.00").AlternatingRows())
    .Paragraph("Synthetic grade data for demonstration.")
    .Save(Path.Combine(output, "education", "grade-report.pdf"));

// Education — lesson PPTX
Scribe.Presentation().Theme(ScribeTheme.Modern)
    .Slide(slide => slide.Layout(ScribeSlideLayout.Title).Title("AI & Digital Skills").Subtitle("Lesson 1 · Introduction"))
    .Slide(slide => slide.Title("What is Artificial Intelligence?").Bullets("Machine learning", "Natural language processing", "Computer vision"))
    .Slide(slide => slide.Title("How models learn").Bullets("Examples", "Feedback", "Improvement over time"))
    .Slide(slide => slide.Title("Course structure").Table(students.Take(3).Select(s => new { Module = $"Module {s.Id}", Topic = s.Name, Hours = s.Id * 2 })).Paragraph("Synthetic lesson content."))
    .Slide(slide => slide.Layout(ScribeSlideLayout.Statistics).Title("At a glance").Metric("Lessons", "8").Metric("Exercises", "24").Metric("Final project", "1"))
    .Slide(slide => slide.Layout(ScribeSlideLayout.Conclusion).Title("Thank you").Paragraph("Questions and discussion."))
    .Save(Path.Combine(output, "education", "lesson.pptx"));

// Development — architecture PDF
Scribe.Report().Theme(ScribeTheme.Technology).Title("Architecture Report").Subtitle("Generated from synthetic project data").PageNumbers()
    .Heading("Layers", 2).Bullets("Core document model", "Fluent composition", "Renderer registry", "Format engines", "Processing modules")
    .Heading("Renderers", 2).Table(students.Take(4).Select((s, i) => new { Layer = new[] { "PDF", "DOCX", "XLSX", "PPTX" }[i], Package = $"Sunmeat.Scribe.{new[] { "Pdf", "Word", "Excel", "PowerPoint" }[i]}", Maturity = "Tested" }), t => t.Column(x => x.Layer, "Layer").Column(x => x.Package, "Package").Column(x => x.Maturity, "Verification").AlternatingRows())
    .CodeBlock("public interface IScribeRenderer\n{\n    ScribeFormat Format { get; }\n    ScribeFormatCapabilities Capabilities { get; }\n}", "csharp")
    .Save(Path.Combine(output, "development", "architecture.pdf"));

// Development — interactive HTML benchmark-style report (measured values are not claimed as Scribe benchmarks)
var records = students.Select((s, i) => new { Scenario = $"Scenario {i + 1}", Students = (i + 1) * 100, AverageScore = s.Score, Status = s.Score >= 80 ? "Ready" : "Review" }).ToArray();
Scribe.Report().Theme(ScribeTheme.Modern).Title("Quality Dashboard").Subtitle("Synthetic interactive report").PageNumbers()
    .Metric("Records", records.Length).Metric("Average score", students.Average(s => s.Score), format: "0.0")
    .Chart(Scribe.Chart().Title("Average score by student").Bar(students.Select(s => s.Name.Split(' ')[0]).ToArray(), students.Select(s => (double?)s.Score).ToArray()).ShowValues().ShowLegend())
    .SearchableTable(records)
    .Save(Path.Combine(output, "development", "benchmark-report.html"));

// Development — API documentation Markdown
Scribe.Markdown().Theme(ScribeTheme.Minimal).Title("Synthetic API Notes").Heading("Renderers", 2)
    .Table(students.Take(3).Select((s, i) => new { Package = $"Sunmeat.Scribe.{new[] { "Pdf", "Word", "Excel" }[i]}", Purpose = s.Name }))
    .Heading("Example", 2).CodeBlock("var document = Scribe.Document().Title(\"Hello\").Build();\nbyte[] pdf = document.ToPdf();", "csharp")
    .Paragraph("Synthetic documentation produced by Scribe's Markdown renderer.")
    .Save(Path.Combine(output, "development", "api-documentation.md"));

// Development — test-results workbook
var testsBook = Scribe.Excel(); testsBook.Sheet("Test Results").Table(students, t => t.Column(x => x.Id, "ID").Column(x => x.Name, "Test suite").Column(x => x.Score, "Coverage estimate", "0.0").Column(x => x.Enrolled, "Run date")).FreezeHeader().AutoFit();
testsBook.Save(Path.Combine(output, "development", "test-results.xlsx"));

// Personal — resume PDF
Scribe.Report().Theme(ScribeTheme.Minimal).Title("Olena Kovalenko").Subtitle("Document automation engineer · synthetic profile").PageNumbers()
    .Heading("Profile", 2).Paragraph("Engineer focused on reliable data-to-document pipelines, accessible reports and thoughtful typography.")
    .Heading("Experience", 2).Bullets("Document automation engineer, Northwind Studio (synthetic)", "Teaching assistant, Example Academy (synthetic)")
    .Heading("Skills", 2).Table(new[] { new { Area = "Languages", Skills = "C#, .NET, TypeScript", Level = "Advanced" }, new { Area = "Documents", Skills = "PDF, OOXML, HTML", Level = "Advanced" } }, t => t.Column(x => x.Area, "Area").Column(x => x.Skills, "Skills").Column(x => x.Level, "Level"))
    .Save(Path.Combine(output, "personal", "resume.pdf"));

// Personal — budget workbook
var budget = Scribe.Excel(); var budgetSheet = budget.Sheet("Budget");
budgetSheet.Cell("A1").SetValue("Monthly Budget").Bold().FontSize(16);
budgetSheet.Cell("A3").SetValue("Category").Bold(); budgetSheet.Cell("B3").SetValue("Planned").Bold(); budgetSheet.Cell("C3").SetValue("Actual").Bold(); budgetSheet.Cell("D3").SetValue("Difference").Bold();
var expenses = new[] { ("Housing", 1200m, 1180m), ("Groceries", 450m, 472.35m), ("Transport", 120m, 96.5m), ("Education", 200m, 180m), ("Savings", 600m, 640m) };
var row = 4;
foreach (var (category, planned, actual) in expenses)
{
    budgetSheet.Cell(row, 1).SetValue(category); budgetSheet.Cell(row, 2).SetValue(planned).NumberFormat("#,##0.00"); budgetSheet.Cell(row, 3).SetValue(actual).NumberFormat("#,##0.00"); budgetSheet.Cell(row += 0, 4).SetFormula($"C{row}-B{row}").NumberFormat("#,##0.00"); row++;
}
var totalRow = row;
budgetSheet.Cell(totalRow, 1).SetValue("Total").Bold();
budgetSheet.Cell(totalRow, 2).SetFormula($"SUM(B4:B{totalRow - 1})").Bold().NumberFormat("#,##0.00");
budgetSheet.Cell(totalRow, 3).SetFormula($"SUM(C4:C{totalRow - 1})").Bold().NumberFormat("#,##0.00");
budgetSheet.Cell(totalRow, 4).SetFormula($"SUM(D4:D{totalRow - 1})").Bold().NumberFormat("#,##0.00");
budgetSheet.Range($"A3:D3").Background("#4338CA").TextColor("#FFFFFF").Bold();
budgetSheet.AutoFit();
budget.Save(Path.Combine(output, "personal", "budget.xlsx"));

// Personal — planner PDF
Scribe.Document().Theme(ScribeTheme.Pastel).Title("Weekly Planner").Subtitle("Synthetic sample week · 14–20 December 2026").PageNumbers()
    .Table(new[]
    {
        new { Day = "Monday", Focus = "Deep work: renderer layout", Done = "[ ]" },
        new { Day = "Tuesday", Focus = "Review pull requests", Done = "[ ]" },
        new { Day = "Wednesday", Focus = "Documentation", Done = "[ ]" },
        new { Day = "Thursday", Focus = "Template tests", Done = "[ ]" },
        new { Day = "Friday", Focus = "Retrospective and planning", Done = "[ ]" },
    }, t => t.Column(x => x.Day, "Day").Column(x => x.Focus, "Focus").Column(x => x.Done, "Done"))
    .Checklist("Plan the week", "Review progress")
    .Save(Path.Combine(output, "personal", "planner.pdf"));

// Development — extra sources for screenshots (charts and theme gallery HTML)
var chartHtml = new StringBuilder("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>Chart gallery</title><style>body{margin:0;padding:28px;background:#F8FAFC;color:#111827;font-family:Segoe UI,Arial,sans-serif}h1{font-size:26px;margin:0 0 18px}.grid{display:grid;grid-template-columns:1fr 1fr;gap:18px}.card{background:#fff;border:1px solid #E2E8F0;border-radius:14px;padding:10px 12px 6px;box-shadow:0 1px 3px rgba(15,23,42,.08)}.card h2{font-size:13px;font-weight:600;color:#64748B;margin:4px 8px 0;text-transform:uppercase;letter-spacing:.06em}svg{width:100%;height:auto;display:block}</style></head><body><h1>Sunmeat.Scribe · generated chart gallery</h1><div class=\"grid\">");
void AddChartCard(string title, ChartBuilder b, ChartTheme theme)
{
    chartHtml.Append("<div class=\"card\"><h2>").Append(System.Net.WebUtility.HtmlEncode(title)).Append("</h2>").Append(ScribeCharts.RenderSvg(b.Theme(theme).Size(520, 270).Build())).Append("</div>");
}
AddChartCard("Bar · monthly revenue", Scribe.Chart().Title("Monthly Revenue").ShowValues().ShowLegend().Bar(months, revenue), ChartTheme.Modern);
AddChartCard("Line + area · trend", Scribe.Chart().Title("Pipeline").ShowLegend().Area(months, new double?[] { 4.0, 6.0, 5.5, 8.0, 9.5, null }).Line(months, new double?[] { 4.5, 5.8, 6.2, 7.5, 9.0, 11.0 }), ChartTheme.Corporate);
AddChartCard("Doughnut · mix", Scribe.Chart().Title("Project mix").ShowValues().ShowLegend().Doughnut(new[] { "Reports", "Invoices", "Certificates", "Workbooks" }, new double?[] { 38, 27, 19, 16 }), ChartTheme.Elegant);
AddChartCard("Stacked bars · teams", Scribe.Chart().Title("Deliveries by team").ShowLegend().Stacked().Bar(new[] { "Q1", "Q2", "Q3", "Q4" }, new double?[] { 8, 11, 13, 16 }).Bar(new[] { "Q1", "Q2", "Q3", "Q4" }, new double?[] { 5, 6, 8, 9 }).Bar(new[] { "Q1", "Q2", "Q3", "Q4" }, new double?[] { 3, 4, 5, 7 }), ChartTheme.Dark);
AddChartCard("Horizontal bars · channels", Scribe.Chart().Title("Documents by channel").HorizontalBar(new[] { "PDF", "DOCX", "HTML", "XLSX" }, new double?[] { 420, 280, 190, 140 }), ChartTheme.Academic);
AddChartCard("Scatter · score vs hours", Scribe.Chart().Title("Study hours vs score").ShowLegend().Scatter("Cohort A", new[] { 2.0, 3.5, 5.0, 6.5, 8.0, 9.5 }, new[] { 62.0, 71.0, 78.0, 84.0, 91.0, 95.0 }).Scatter("Cohort B", new[] { 2.5, 4.0, 5.5, 7.0, 8.5 }, new[] { 58.0, 69.0, 75.0, 82.0, 88.0 }), ChartTheme.Colorful);
chartHtml.Append("</div></body></html>");
File.WriteAllText(Path.Combine(output, "chart-gallery.html"), chartHtml.ToString(), new UTF8Encoding(false));

var themeNames = ScribeTheme.BuiltInNames.Where(n => n != "Custom").ToArray();
var themeHtml = new StringBuilder("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>Theme gallery</title><style>body{margin:0;padding:28px;background:#0F172A;color:#F8FAFC;font-family:Segoe UI,Arial,sans-serif}h1{font-size:26px;margin:0 0 18px}.grid{display:grid;grid-template-columns:repeat(3,1fr);gap:16px}.theme{border-radius:14px;padding:18px 20px;min-height:138px;box-shadow:0 2px 8px rgba(0,0,0,.25);display:flex;flex-direction:column;justify-content:space-between}.theme h2{font-size:19px;margin:0 0 6px}.theme p{margin:0;font-size:13px;opacity:.9}.swatches{display:flex;gap:6px;margin-top:14px}.swatch{width:28px;height:28px;border-radius:7px;border:1px solid rgba(127,127,127,.35)}small{color:#94A3B8;display:block;margin-bottom:16px}</style></head><body><h1>Sunmeat.Scribe · 17 built-in themes</h1><small>Design tokens rendered from ScribeTheme presets</small><div class=\"grid\">");
foreach (var name in themeNames)
{
    var t = ScribeTheme.Get(name);
    string Hex(ScribeColor c) => c.ToHex();
    themeHtml.Append($"<div class=\"theme\" style=\"background:{Hex(t.BackgroundColor)};color:{Hex(t.TextColor)};font-family:'{System.Net.WebUtility.HtmlEncode(t.HeadingFont)}',Arial,sans-serif\"><div><h2 style=\"color:{Hex(t.PrimaryColor)}\">{System.Net.WebUtility.HtmlEncode(t.Name)}</h2><p>Your data. Beautiful documents.</p></div><div class=\"swatches\"><span class=\"swatch\" style=\"background:{Hex(t.PrimaryColor)}\"></span><span class=\"swatch\" style=\"background:{Hex(t.AccentColor)}\"></span><span class=\"swatch\" style=\"background:{Hex(t.TableHeaderBackground)}\"></span><span class=\"swatch\" style=\"background:{Hex(t.SurfaceColor)}\"></span><span class=\"swatch\" style=\"background:{Hex(t.ChartPalette[1 % t.ChartPalette.Count])}\"></span></div></div>");
}
themeHtml.Append("</div></body></html>");
File.WriteAllText(Path.Combine(output, "theme-gallery.html"), themeHtml.ToString(), new UTF8Encoding(false));

// Editable DOCX templates for both languages (real placeholder documents)
foreach (var language in new[] { "en", "uk" })
{
    var uk = language == "uk";
    var dir = Path.Combine(templatesRoot, language);
    Scribe.Word().Title(uk ? "ШАБЛОН РАХУНКУ" : "INVOICE TEMPLATE")
        .Paragraph(uk ? "Номер: {{Number}}" : "Invoice number: {{Number}}")
        .Paragraph(uk ? "Покупець: {{Customer.Name}}" : "Customer: {{Customer.Name}}")
        .Paragraph(uk ? "Дата: {{Date:yyyy-MM-dd}}" : "Date: {{Date:yyyy-MM-dd}}")
        .Paragraph(uk ? "Сума: {{Total:N2}} {{Currency}}" : "Total: {{Total:N2}} {{Currency}}")
        .Paragraph(uk ? "Примітки: {{Notes ?? —}}" : "Notes: {{Notes ?? —}}")
        .Footer(f => f.PageNumber()).Save(Path.Combine(dir, "invoice-template.docx"));
    Scribe.Word().Title(uk ? "СЕРТИФІКАТ ПРО ЗАВЕРШЕННЯ" : "CERTIFICATE OF COMPLETION")
        .Paragraph(uk ? "Цим підтверджується, що" : "This is to certify that")
        .Paragraph("{{Recipient}}")
        .Paragraph(uk ? "успішно завершив(ла) курс" : "has successfully completed the course")
        .Paragraph("{{Course}}")
        .Paragraph(uk ? "Дата видачі: {{Date:yyyy-MM-dd}} · ID: {{CertificateId}}" : "Issued: {{Date:yyyy-MM-dd}} · ID: {{CertificateId}}")
        .Paragraph(uk ? "Викладач: {{Instructor ?? —}}" : "Instructor: {{Instructor ?? —}}")
        .Save(Path.Combine(dir, "certificate-template.docx"));
    Scribe.Word().Title(uk ? "ЗВІТ ЗА МІСЯЦЬ" : "MONTHLY REPORT").Paragraph("{{Period}}")
        .Heading(uk ? "Ключові показники" : "Key metrics", 2)
        .Paragraph("{{Metric1Name}}: {{Metric1Value}}").Paragraph("{{Metric2Name}}: {{Metric2Value}}")
        .Heading(uk ? "Висновки" : "Summary", 2).Paragraph("{{Summary ?? —}}")
        .Save(Path.Combine(dir, "report-template.docx"));
    Scribe.Word().Title(uk ? "ПРОТОКОЛ ЗУСТРІЧІ" : "MEETING MINUTES").Paragraph(uk ? "Дата: {{Date:yyyy-MM-dd}} · Голова: {{Chair}}" : "Date: {{Date:yyyy-MM-dd}} · Chair: {{Chair}}")
        .Heading(uk ? "Порядок денний" : "Agenda", 2).Paragraph("{{Agenda ?? —}}")
        .Heading(uk ? "Рішення" : "Decisions", 2).Paragraph("{{Decisions ?? —}}")
        .Save(Path.Combine(dir, "meeting-minutes-template.docx"));
    Scribe.Word().Title(uk ? "ПЛАН УРОКУ" : "LESSON PLAN").Paragraph(uk ? "Тема: {{Topic}} · Викладач: {{Instructor}}" : "Topic: {{Topic}} · Instructor: {{Instructor}}")
        .Heading(uk ? "Цілі" : "Objectives", 2).Paragraph("{{Objectives ?? —}}")
        .Heading(uk ? "Матеріали" : "Materials", 2).Paragraph("{{Materials ?? —}}")
        .Save(Path.Combine(dir, "lesson-plan-template.docx"));
}

Console.WriteLine($"Gallery generated: {output}");
Console.WriteLine($"Templates generated: {templatesRoot}");

public sealed record Student(int Id, string Name, string Email, decimal Score, DateTime Enrolled);
