using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Sunmeat.Scribe;

// Run explicitly: dotnet run -c Release --project benchmarks/Sunmeat.Scribe.Benchmarks
// No measured results are published in the repository until a real run is recorded.
BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);

[MemoryDiagnoser]
[SimpleJob(warmupCount: 2, iterationCount: 3, id: "short")]
public class ScribeBenchmarks
{
    private ScribeDocument _report = null!;
    private Row[] _rows = null!;

    public sealed record Row(int Id, string Name, string Email, decimal Score, DateTime Enrolled);

    [GlobalSetup]
    public void Setup()
    {
        _rows = Enumerable.Range(1, 10_000).Select(i => new Row(i, $"Учасник {i}", $"user{i}@example.test", i % 100, new DateTime(2026, 1, 1).AddDays(i % 365))).ToArray();
        _report = Scribe.Report().Theme(ScribeTheme.Modern).Title("Synthetic monthly report").Subtitle("Benchmark input")
            .Paragraph("This is a fixed synthetic document used to compare exporter allocation and duration.")
            .Metric("Revenue", 123456m, format: "N2").Metric("Orders", 2410).Metric("Customers", 1180)
            .Heading("Details", 2)
            .Table(_rows.Take(120), t => t.Column(x => x.Name, "Name").Column(x => x.Email, "Email").Column(x => x.Score, "Score", "N2").Column(x => x.Enrolled, "Enrolled").AlternatingRows())
            .Bullets("First point", "Second point", "Third point")
            .Build();
    }

    [Benchmark(Baseline = true)]
    public byte[] PdfOnePage() => Scribe.Document().Title("Invoice").Paragraph("Benchmark invoice body").Bullets("One", "Two", "Three").ToPdf();

    [Benchmark]
    public byte[] PdfReport() => _report.ToPdf();

    [Benchmark]
    public byte[] DocxReport() => _report.ToBytes(ScribeFormat.Docx);

    [Benchmark]
    public byte[] HtmlReport() => _report.ToBytes(ScribeFormat.Html);

    [Benchmark]
    public string Csv10000Rows() => new ScribeCsvBuilder().ToCsv(_rows);
}
