using System.IO.Compression;
using System.Text.Json;
using Sunmeat.Scribe;
using Xunit;

namespace Sunmeat.Scribe.Tests;

public sealed class FinalizationTests
{
    private static string TempFile(string extension)
    {
        var directory = Path.Combine(Path.GetTempPath(), "scribe-tests");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, Guid.NewGuid().ToString("N") + extension);
    }

    [Fact]
    public void FlatCollectionJsonExportIsSupportedWhileDocumentJsonIsNotRegistered()
    {
        var row = new { Name = "Олена", Score = 94.5m };
        var path = TempFile(".json");
        var result = Scribe.Export(new[] { row }, path);
        Assert.Equal(ScribeFormat.Json, result.Format);
        using var parsed = JsonDocument.Parse(File.ReadAllText(path));
        Assert.Equal("Олена", parsed.RootElement[0].GetProperty("Name").GetString());
        var document = Scribe.Document().Paragraph("Body").Build();
        Assert.Throws<ScribeUnsupportedException>(() => document.ToString(ScribeFormat.Json));
    }

    [Fact]
    public void BuilderSnapshotDoesNotChangeAfterTheBuilderIsMutated()
    {
        var builder = Scribe.Document().Metadata(m => m.Title("Before")).Title("Initial").Paragraph("Body");
        var snapshot = builder.Build();
        var blockCount = snapshot.Blocks.Count();
        var pageWidth = snapshot.Page.EffectiveWidth;

        builder.Title("Added after Build").Paragraph("Also after Build");
        builder.Metadata(m => m.Title("After"));
        builder.PageSize(PageSize.A3);

        Assert.Equal("Before", snapshot.Metadata.Title);
        Assert.Equal(blockCount, snapshot.Blocks.Count());
        Assert.Equal(pageWidth, snapshot.Page.EffectiveWidth);
        Assert.Contains("Initial", Assert.IsType<ScribeHeading>(snapshot.Blocks.First()).Text);
    }

    [Fact]
    public void FailedStrictSavePreservesExistingDestinationAndStreamsStayOpen()
    {
        var target = TempFile(".pdf");
        File.WriteAllText(target, "KEEP ME");
        var document = Scribe.Document().Paragraph("Body").CodeBlock("var x = 1;", "csharp").Build();
        Assert.Throws<ScribeUnsupportedException>(() => ScribeExporter.Save(
            document,
            target,
            format: ScribeFormat.Pdf,
            options: new ScribeRenderOptions { Unsupported = ScribeUnsupportedBehavior.Strict }));
        Assert.Equal("KEEP ME", File.ReadAllText(target));

        using var destination = new MemoryStream();
        var exported = ScribeExporter.Export(document, ScribeFormat.Pdf, destination);
        Assert.True(destination.CanWrite);
        Assert.True(destination.Length > 1000);
        Assert.Equal(destination.Length, exported.SizeBytes);
        destination.WriteByte(0x21);
    }

    [Fact]
    public void CorruptPackagesAndMacrosAreRejectedBeforeOfficeParsing()
    {
        var corrupt = TempFile(".docx");
        File.WriteAllText(corrupt, "this is not a ZIP archive");
        Assert.Throws<ScribeValidationException>(() => WordDocumentEditor.Open(corrupt));
        Assert.Throws<ScribeValidationException>(() => ExcelDocumentReader.Read(corrupt));

        var valid = TempFile(".docx");
        Scribe.Word().Title("Safe").Paragraph("Content").Save(valid);
        var seeded = TempFile(".docx");
        File.Copy(valid, seeded);
        using (var archive = ZipFile.Open(seeded, ZipArchiveMode.Update))
        {
            var entry = archive.CreateEntry("word/vbaProject.bin");
            using var stream = entry.Open();
            stream.WriteByte(0);
        }

        Assert.True(ScribePackageGuard.ContainsMacros(new MemoryStream(File.ReadAllBytes(seeded))));
        Assert.Throws<ScribeUnsupportedException>(() => WordDocumentEditor.Open(seeded));
    }
}
