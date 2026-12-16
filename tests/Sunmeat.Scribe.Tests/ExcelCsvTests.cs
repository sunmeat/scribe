using System.Globalization;
using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Xunit;
using S = DocumentFormat.OpenXml.Spreadsheet;

namespace Sunmeat.Scribe.Tests;

public sealed class ExcelCsvTests
{
    public sealed class Learner
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal Score { get; set; }
        public DateTime Enrolled { get; set; }
        public bool Active { get; set; }
    }

    public sealed class ImportRow
    {
        public string Name { get; set; } = string.Empty;
        public decimal Score { get; set; }
        public string? Optional { get; set; }
    }

    private static string TempFile(string extension)
    {
        var directory = Path.Combine(Path.GetTempPath(), "scribe-tests");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, Guid.NewGuid().ToString("N") + extension);
    }

    [Fact]
    public void ExcelCellsStylesFormulasAndReadBackAreValid()
    {
        var path = TempFile(".xlsx");
        var workbook = Scribe.Excel();
        var sheet = workbook.Sheet("Sales");
        sheet.Cell("A1").SetValue("Product");
        sheet.Cell("B1").SetValue("Price");
        sheet.Cell("C1").SetValue("Quantity");
        sheet.Cell("D1").SetValue("Total");
        sheet.Cell("A2").SetValue("Widget");
        sheet.Cell("B2").SetValue(12.5m);
        sheet.Cell("C2").SetValue(4);
        sheet.Cell("D2").SetFormula("B2*C2");
        sheet.Cell("D3").SetFormula("=SUM(B2:B2)");
        sheet.Range("A1:D1").Bold().Background("#4338CA").TextColor("#FFFFFF");
        sheet.Cell("B4").SetValue(new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Unspecified));
        sheet.Cell("B5").SetValue(true);
        sheet.Cell("B6").SetValue("Олена");
        sheet.Cell("A4").SetValue("=not a formula");
        sheet.Cell("A5").SetValue("+123 text");
        sheet.Cell("A6").SetValue("-5 text");
        sheet.Cell("A7").SetValue("@mention");
        sheet.Range("A8:B8").Merge();
        sheet.Cell("A8").SetValue("Merged heading");
        sheet.ColumnWidth(1, 28).RowHeight(1, 24);
        sheet.Freeze(1, 0);
        sheet.AutoFilter("A1:D2");
        workbook.Save(path);

        using (var package = SpreadsheetDocument.Open(path, false))
        {
            var errors = new OpenXmlValidator().Validate(package).ToList();
            Assert.True(errors.Count == 0, string.Join("\n", errors.Take(10).Select(e => e.Description + " @ " + e.Path?.XPath)));
            var worksheet = package.WorkbookPart!.WorksheetParts.First().Worksheet!;
            var cells = worksheet.Descendants<S.Cell>().ToDictionary(c => c.CellReference!.Value!, c => c);
            Assert.Equal("B2*C2", cells["D2"].CellFormula!.Text);
            Assert.Equal("SUM(B2:B2)", cells["D3"].CellFormula!.Text);
            Assert.Null(cells["D2"].CellValue);
            foreach (var reference in new[] { "A4", "A5", "A6", "A7" })
            {
                Assert.Equal(S.CellValues.InlineString, cells[reference].DataType!.Value);
                Assert.Null(cells[reference].CellFormula);
            }
            Assert.Equal("=not a formula", cells["A4"].InlineString!.Text!.Text);
            Assert.NotNull(worksheet.Descendants<S.MergeCells>().FirstOrDefault());
            Assert.NotNull(worksheet.Descendants<S.AutoFilter>().FirstOrDefault());
            Assert.NotNull(worksheet.Descendants<S.Pane>().FirstOrDefault());
            var style = package.WorkbookPart.WorkbookStylesPart!.Stylesheet!;
            Assert.True(style.Fonts!.Elements<S.Font>().Count() >= 3);
        }

        var reopened = ExcelDocumentReader.Read(path);
        var readSheet = reopened.Sheets.Single();
        Assert.Equal("Sales", readSheet.Name);
        Assert.Equal("Widget", readSheet.Cells[ScribeCellAddress.Parse("A2")].Value);
        Assert.Equal(12.5m, readSheet.Cells[ScribeCellAddress.Parse("B2")].Value);
        Assert.Equal("B2*C2", readSheet.Cells[ScribeCellAddress.Parse("D2")].Formula);
        Assert.Null(readSheet.Cells[ScribeCellAddress.Parse("D2")].Value);
        Assert.Equal(new DateTime(2026, 1, 2), readSheet.Cells[ScribeCellAddress.Parse("B4")].Value);
        Assert.Equal(true, readSheet.Cells[ScribeCellAddress.Parse("B5")].Value);
        Assert.Equal(1, readSheet.FrozenRows);
        Assert.Equal("A1:D2", readSheet.AutoFilter.ToString());
        Assert.Contains("A8:B8", readSheet.MergedRanges);
        Assert.Equal(28, readSheet.ColumnWidths[1]);
        Assert.Equal("Олена", readSheet.Cells[ScribeCellAddress.Parse("B6")].Value);
    }

    [Fact]
    public void ExcelTableTypedImportErrorsAndCustomConverter()
    {
        var students = new[]
        {
            new Learner { Name = "Олена Коваленко", Email = "olena@example.test", Score = 94.5m, Enrolled = new DateTime(2026, 9, 1), Active = true },
            new Learner { Name = "Élodie Durand", Email = "elodie@example.test", Score = 88.25m, Enrolled = new DateTime(2026, 9, 2), Active = false },
        };
        var path = TempFile(".xlsx");
        var workbook = Scribe.Excel();
        workbook.Sheet("Students")
            .Table(students, table => table.Column(x => x.Name, "Name").Column(x => x.Email, "Email").Column(x => x.Score, "Score").Column(x => x.Enrolled, "Enrolled").Column(x => x.Active, "Active"))
            .FreezeHeader()
            .AutoFit();
        workbook.Save(path);
        var result = Scribe.Excel().Open(path).Sheet("Students").Import<Learner>();
        Assert.Empty(result.Errors);
        Assert.Equal(2, result.Rows.Count);
        Assert.Equal("Олена Коваленко", result.Rows[0].Name);
        Assert.Equal(94.5m, result.Rows[0].Score);
        Assert.Equal(new DateTime(2026, 9, 1), result.Rows[0].Enrolled);
        Assert.True(result.Rows[0].Active);
        Assert.False(result.Rows[1].Active);
        // Header row is frozen and has the theme header style.
        var firstSheet = ExcelDocumentReader.Read(path).Sheets[0];
        Assert.Equal(1, firstSheet.FrozenRows);
        Assert.True(firstSheet.Cells[ScribeCellAddress.Parse("A1")].Style.Bold);
    }

    [Fact]
    public void ExcelImportReportsStructuredErrorsMissingColumnsAndMissingCachedFormula()
    {
        var path = TempFile(".xlsx");
        var workbook = Scribe.Excel();
        var sheet = workbook.Sheet("Rows");
        sheet.Cell("A1").SetValue("Name");
        sheet.Cell("B1").SetValue("Score");
        sheet.Cell("A2").SetValue("Valid");
        sheet.Cell("B2").SetValue(10.5m);
        sheet.Cell("A3").SetValue("Broken");
        sheet.Cell("B3").SetValue("not-a-number");
        sheet.Cell("A4").SetValue("Formula");
        sheet.Cell("B4").SetFormula("1+2");
        workbook.Save(path);
        var opened = Scribe.Excel().Open(path).Sheet("Rows");
        var result = opened.Import<ImportRow>(options => options.IgnoreMissingColumns = true);
        Assert.Contains(result.Errors, e => e.Row == 3 && e.Column == 2 && e.Message.Contains("could not be converted", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => e.Row == 4 && e.Column == 2 && e.Message.Contains("without a cached value", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Errors, e => e.Row == 1 && e.Column == 0);
        Assert.Equal("Valid", result.Rows[0].Name);
        Assert.Equal(10.5m, result.Rows[0].Score);

        var withMissing = opened.Read<Learner>();
        Assert.Contains(withMissing.Errors, e => e.Row == 1 && e.Column == 0);
        Assert.Contains(withMissing.Errors, e => e.Message.Contains("Email", StringComparison.Ordinal));

        var custom = Scribe.Excel().Open(path).Sheet("Rows").Read<ImportRow>(options =>
        {
            options.IgnoreMissingColumns = true;
            options.AddConverter<decimal>(text => decimal.Parse(text.Replace("not-a-number", "7", StringComparison.Ordinal), CultureInfo.InvariantCulture));
        });
        Assert.DoesNotContain(custom.Errors, e => e.Row == 3 && e.Column == 2);
        Assert.Equal(7m, custom.Rows[1].Score);
    }

    [Fact]
    public void ExcelValidationGuardsNamesLimitsAndFormulas()
    {
        var workbook = Scribe.Excel();
        Assert.Throws<ScribeValidationException>(() => workbook.Sheet(new string('S', 32)));
        Assert.Throws<ScribeValidationException>(() => workbook.Sheet("bad/name"));
        Assert.Throws<ScribeValidationException>(() => workbook.Sheet(""));
        var sheet = workbook.Sheet("Data");
        Assert.Throws<ScribeValidationException>(() => sheet.Cell("A1").SetValue(new string('x', 32768)));
        Assert.Throws<ScribeValidationException>(() => sheet.Cell("A1").SetValue(double.NaN));
        Assert.Throws<ScribeValidationException>(() => sheet.Cell("A1").SetFormula("WEBSERVICE(\"https://example.test\")"));
        Assert.Throws<ScribeValidationException>(() => sheet.Cell("A1").SetFormula("[External.xlsx]Sheet1!A1"));
        Assert.False(ScribeCellAddress.TryParse("A0", out _));
        Assert.False(ScribeCellAddress.TryParse("XFE1", out _));
        Assert.Equal("XFD", ScribeCellAddress.ColumnName(16384));
        Assert.Equal("AA", ScribeCellAddress.ColumnName(27));
        Assert.Equal("B12", ScribeCellAddress.Parse("$B$12").ToString());
        ScribeFormulaGuard.Validate("SUM(A1:A10)");
        // Strings beginning with formula characters remain inline strings in the workbook.
        sheet.Cell("A1").SetValue("=CMD|' /C calc'!A0");
        sheet.Cell("A2").SetValue("+1+1");
        sheet.Cell("A3").SetValue("-2");
        sheet.Cell("A4").SetValue("@SUM(A1)");
        var path = TempFile(".xlsx");
        workbook.Save(path);
        using var package = SpreadsheetDocument.Open(path, false);
        Assert.All(package.WorkbookPart!.WorksheetParts.First().Worksheet!.Descendants<S.Cell>(), c => Assert.Null(c.CellFormula));
    }

    [Fact]
    public void CsvQuotesMultilineUnicodeCultureAndFormulaProtection()
    {
        var rows = new[]
        {
            new Learner { Name = "Олена, \"Коваленко\"", Email = "line1\nline2@example.test", Score = 94.5m, Enrolled = new DateTime(2026, 9, 1), Active = true },
            new Learner { Name = "=SUM(A1:A2)", Email = "+cmd", Score = 1.25m, Enrolled = new DateTime(2026, 9, 2), Active = false },
            new Learner { Name = "Élodie", Email = "elodie@example.test", Score = 0m, Enrolled = new DateTime(2026, 9, 3), Active = true },
        };
        var csv = new ScribeCsvBuilder().Delimiter(';').Culture("de-DE").ProtectFormulas().ToCsv(rows);
        Assert.Contains("'=SUM(A1:A2)", csv);
        Assert.Contains("'+cmd", csv);
        Assert.Contains("\"line1", csv);
        Assert.Contains("\"Олена, \"\"Коваленко\"\"\"", csv);
        Assert.Contains("94,5", csv);
        var parsed = CsvReader.ReadRows(new StringReader(csv), ';').ToList();
        Assert.Equal(4, parsed.Count);
        Assert.Equal(5, parsed[0].Count);
        Assert.Equal("Олена, \"Коваленко\"", parsed[1][0]);
        Assert.Equal("line1\nline2@example.test", parsed[1][1]);
        Assert.Equal("'=SUM(A1:A2)", parsed[2][0]);
        var unprotected = new ScribeCsvBuilder().Delimiter(';').Culture("de-DE").ToCsv(rows.Take(1));
        Assert.DoesNotContain("'=SUM", unprotected);
        Assert.Contains("=SUM(A1:A2)", new ScribeCsvBuilder().Delimiter(';').ToCsv(rows.Skip(1)));
        var imported = new ScribeCsvBuilder().Delimiter(';').Culture("de-DE").Read<Learner>(new StringReader(new ScribeCsvBuilder().Delimiter(';').Culture("de-DE").ToCsv(rows.Take(1))));
        Assert.Empty(imported.Errors);
        Assert.Equal("Олена, \"Коваленко\"", imported.Rows[0].Name);
        Assert.Equal(94.5m, imported.Rows[0].Score);
    }

    [Fact]
    public async Task CsvStreamingExportEncodingBomAndCancellation()
    {
        static async IAsyncEnumerable<Learner> Produce()
        {
            for (var i = 0; i < 120; i++)
            {
                yield return new Learner { Name = $"Учень {i}", Email = $"user{i}@example.test", Score = i + 0.5m, Enrolled = new DateTime(2026, 1, 1), Active = i % 2 == 0 };
                await Task.Yield();
            }
        }

        var path = TempFile(".csv");
        var result = await new ScribeCsvBuilder().Encoding(Encoding.UTF8).EmitBom(true).WriteAsync(Produce(), path);
        Assert.True(File.Exists(path));
        var bytes = await File.ReadAllBytesAsync(path);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
        var lines = await File.ReadAllLinesAsync(path);
        Assert.Equal(121, lines.Length);
        Assert.StartsWith("Name,Email,Score,Enrolled,Active", lines[0]);
        using var stream = new MemoryStream();
        new ScribeCsvBuilder().Delimiter('\t').Write(new[] { new Learner { Name = "Tab\tvalue", Score = 2m } }, stream);
        var text = Encoding.UTF8.GetString(stream.ToArray());
        Assert.Contains("\"Tab\tvalue\"", text);
        var cancelled = TempFile(".csv");
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new ScribeCsvBuilder().WriteAsync(Produce(), cancelled, cts.Token));
        Assert.False(File.Exists(cancelled));
        Assert.NotEmpty(new ScribeCsvBuilder().ToCsv(new[] { new Learner { Name = "A" } }));
        // Malformed quote is reported, never silently accepted.
        Assert.Throws<ScribeValidationException>(() => CsvReader.ReadRows(new StringReader("a,\"unterminated\n")).ToList());
    }

    [Fact]
    public void ExportCollectionsHonorsExtension()
    {
        var data = new[] { new Learner { Name = "Олена", Email = "olena@example.test", Score = 94.5m, Enrolled = new DateTime(2026, 9, 1), Active = true } };
        var xlsx = TempFile(".xlsx");
        var csv = TempFile(".csv");
        var tsv = TempFile(".tsv");
        var html = TempFile(".html");
        var md = TempFile(".md");
        var json = TempFile(".json");
        Assert.Equal(ScribeFormat.Xlsx, Scribe.Export(data, xlsx).Format);
        Assert.Equal(ScribeFormat.Csv, Scribe.Export(data, csv).Format);
        Assert.Equal(ScribeFormat.Tsv, Scribe.Export(data, tsv).Format);
        Assert.Equal(ScribeFormat.Html, Scribe.Export(data, html).Format);
        Assert.Equal(ScribeFormat.Markdown, Scribe.Export(data, md).Format);
        Assert.Equal(ScribeFormat.Json, Scribe.Export(data, json).Format);
        Assert.Contains("Олена", File.ReadAllText(md));
        Assert.Contains("<table", File.ReadAllText(html));
        Assert.Contains("\"Name\"", File.ReadAllText(json));
        Assert.Contains("\t", File.ReadAllText(tsv));
        Assert.Contains("Олена", ExcelDocumentReader.Read(xlsx).Sheets[0].Cells[ScribeCellAddress.Parse("A2")].Value?.ToString());
        Assert.Throws<ScribeUnsupportedException>(() => Scribe.Export(data, TempFile(".epub")));
    }
}
