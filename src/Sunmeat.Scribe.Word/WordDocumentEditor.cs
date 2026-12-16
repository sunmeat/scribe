using System.Globalization;
using System.Text;
using System.Xml;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace Sunmeat.Scribe;

/// <summary>Safe, formatting-preserving editor for DOCX templates. Placeholders broken across XML runs are replaced as a single logical text.</summary>
public sealed class WordDocumentEditor : IDisposable
{
    private readonly WordprocessingDocument _document;
    private readonly MemoryStream _stream;
    private readonly string? _sourcePath;
    private bool _disposed;

    private WordDocumentEditor(byte[] bytes, string? sourcePath)
    {
        _stream = new MemoryStream();
        _stream.Write(bytes, 0, bytes.Length);
        _stream.Position = 0;
        _document = WordprocessingDocument.Open(_stream, true);
        _sourcePath = sourcePath;
    }

    /// <summary>Opens a DOCX file for editing. Macro-enabled packages are rejected.</summary>
    public static WordDocumentEditor Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var bytes = File.ReadAllBytes(path);
        using (var check = new MemoryStream(bytes, writable: false))
        {
            ScribePackageGuard.ValidateZip(check);
            if (ScribePackageGuard.ContainsMacros(check))
            {
                throw new ScribeUnsupportedException("Macro-enabled Word packages are not opened for editing.");
            }
        }

        return new WordDocumentEditor(bytes, Path.GetFullPath(path));
    }

    /// <summary>Opens a DOCX package from a seekable stream.</summary>
    public static WordDocumentEditor Open(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        var bytes = buffer.ToArray();
        using (var check = new MemoryStream(bytes, writable: false))
        {
            ScribePackageGuard.ValidateZip(check);
            if (ScribePackageGuard.ContainsMacros(check))
            {
                throw new ScribeUnsupportedException("Macro-enabled Word packages are not opened for editing.");
            }
        }

        return new WordDocumentEditor(bytes, null);
    }

    /// <summary>Number of placeholder occurrences replaced by the most recent Replace call.</summary>
    public int ReplacementCount { get; private set; }

    /// <summary>Replaces every literal placeholder occurrence across body paragraphs, headers and footers, preserving surrounding formatting.</summary>
    public WordDocumentEditor Replace(string placeholder, string? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(placeholder);
        ObjectDisposedException.ThrowIf(_disposed, this);
        ReplacementCount = 0;
        var allParagraphs = EnumerateParagraphs().ToList();
        foreach (var paragraph in allParagraphs)
        {
            ReplacementCount += ReplaceInParagraph(paragraph, placeholder, value ?? string.Empty);
        }

        return this;
    }

    /// <summary>Replaces a formatted value placeholder (IFormattable format strings supported).</summary>
    public WordDocumentEditor Replace(string placeholder, object? value, string? format, IFormatProvider? provider = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(placeholder);
        ObjectDisposedException.ThrowIf(_disposed, this);
        var culture = provider ?? CultureInfo.InvariantCulture;
        var text = value switch
        {
            null => string.Empty,
            IFormattable formattable => formattable.ToString(format, culture),
            _ => value.ToString() ?? string.Empty,
        };
        return Replace(placeholder, text);
    }

    /// <summary>Populates a content control identified by its alias or tag.</summary>
    public WordDocumentEditor PopulateContentControl(string aliasOrTag, string? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(aliasOrTag);
        ObjectDisposedException.ThrowIf(_disposed, this);
        foreach (var sdt in EnumerateSdts())
        {
            var properties = sdt.SdtProperties;
            var alias = properties?.Elements<W.SdtAlias>().FirstOrDefault()?.Val?.Value;
            var tag = properties?.Elements<W.Tag>().FirstOrDefault()?.Val?.Value;
            if (!string.Equals(alias, aliasOrTag, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(tag, aliasOrTag, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var content = sdt.Elements<W.SdtContentBlock>().FirstOrDefault() as OpenXmlCompositeElement
                          ?? sdt.Elements<W.SdtContentRun>().FirstOrDefault() as OpenXmlCompositeElement
                          ?? sdt.Elements<W.SdtContentCell>().FirstOrDefault() as OpenXmlCompositeElement;
            var paragraphs = content?.Descendants<W.Paragraph>().ToList() ?? [];
            var firstParagraph = paragraphs.FirstOrDefault();
            if (firstParagraph is null)
            {
                continue;
            }

            var texts = firstParagraph.Descendants<W.Text>().ToList();
            if (texts.Count == 0)
            {
                firstParagraph.AppendChild(new W.Run(new W.Text(value ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve }));
            }
            else
            {
                texts[0].Text = value ?? string.Empty;
                texts[0].Space = SpaceProcessingModeValues.Preserve;
                foreach (var extra in texts.Skip(1))
                {
                    extra.Text = string.Empty;
                }
            }
        }

        return this;
    }

    /// <summary>Appends a paragraph at the end of the document body.</summary>
    public WordDocumentEditor AppendParagraph(string text, int? headingLevel = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ObjectDisposedException.ThrowIf(_disposed, this);
        var body = Body;
        var paragraph = new W.Paragraph();
        if (headingLevel is >= 1 and <= 6)
        {
            paragraph.AppendChild(new W.ParagraphProperties(new W.ParagraphStyleId { Val = "Heading" + headingLevel.Value }));
            paragraph.AppendChild(new W.Run(new W.Text(text) { Space = SpaceProcessingModeValues.Preserve }));
        }
        else
        {
            paragraph.AppendChild(new W.Run(new W.Text(text) { Space = SpaceProcessingModeValues.Preserve }));
        }

        InsertBeforeSection(body, paragraph);
        return this;
    }

    /// <summary>Appends a simple bordered table at the end of the document body.</summary>
    public WordDocumentEditor AppendTable(ScribeTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        ObjectDisposedException.ThrowIf(_disposed, this);
        var body = Body;
        var wordTable = new W.Table();
        var borders = new W.TableBorders();
        foreach (var color in new[] { "D8DCE8" })
        {
            borders.AppendChild(new W.TopBorder { Val = W.BorderValues.Single, Size = 4U, Color = color });
            borders.AppendChild(new W.LeftBorder { Val = W.BorderValues.Single, Size = 4U, Color = color });
            borders.AppendChild(new W.BottomBorder { Val = W.BorderValues.Single, Size = 4U, Color = color });
            borders.AppendChild(new W.RightBorder { Val = W.BorderValues.Single, Size = 4U, Color = color });
            borders.AppendChild(new W.InsideHorizontalBorder { Val = W.BorderValues.Single, Size = 4U, Color = color });
            borders.AppendChild(new W.InsideVerticalBorder { Val = W.BorderValues.Single, Size = 4U, Color = color });
        }

        wordTable.AppendChild(new W.TableProperties(new W.TableWidth { Width = "5000", Type = W.TableWidthUnitValues.Pct }, borders));
        if (table.Columns.Count > 0)
        {
            var header = new W.TableRow(new W.TableRowProperties(new W.TableHeader()));
            foreach (var column in table.Columns)
            {
                header.AppendChild(CreateCell(column.Header, true));
            }

            wordTable.AppendChild(header);
        }

        foreach (var row in table.Rows)
        {
            var wordRow = new W.TableRow();
            for (var c = 0; c < table.Columns.Count; c++)
            {
                wordRow.AppendChild(CreateCell(c < row.Cells.Count ? row.Cells[c].Text : string.Empty, row.IsTotal));
            }

            wordTable.AppendChild(wordRow);
        }

        InsertBeforeSection(body, wordTable);
        InsertBeforeSection(body, new W.Paragraph());
        return this;
    }

    /// <summary>Replaces a DOCX header or footer placeholder (same as Replace; provided for discoverability).</summary>
    public WordDocumentEditor ReplaceHeader(string placeholder, string? value) => Replace(placeholder, value);

    /// <summary>Edits core document properties while keeping unspecified existing values.</summary>
    public WordDocumentEditor SetMetadata(Action<MetadataBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        ObjectDisposedException.ThrowIf(_disposed, this);
        var current = new ScribeMetadata
        {
            Title = NullIfEmpty(_document.PackageProperties.Title),
            Author = NullIfEmpty(_document.PackageProperties.Creator),
            Subject = NullIfEmpty(_document.PackageProperties.Subject),
            Description = NullIfEmpty(_document.PackageProperties.Description),
            Language = NullIfEmpty(_document.PackageProperties.Language),
            Keywords = string.IsNullOrWhiteSpace(_document.PackageProperties.Keywords) ? [] : _document.PackageProperties.Keywords!.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries),
            CreatedAt = _document.PackageProperties.Created is { } created ? new DateTimeOffset(DateTime.SpecifyKind(created, DateTimeKind.Local)) : null,
            ModifiedAt = _document.PackageProperties.Modified is { } modified ? new DateTimeOffset(DateTime.SpecifyKind(modified, DateTimeKind.Local)) : null,
        };
        var builder = new MetadataBuilder(current);
        configure(builder);
        var updated = builder.Build();
        WriteCoreProperties(updated);
        return this;
    }

    private void WriteCoreProperties(ScribeMetadata metadata)
    {
        var part = _document.CoreFilePropertiesPart;
        if (part is null)
        {
            part = _document.AddCoreFilePropertiesPart();
        }

        using var stream = part.GetStream(FileMode.Create, FileAccess.Write);
        using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false });
        writer.WriteStartDocument();
        writer.WriteStartElement("cp", "coreProperties", "http://schemas.openxmlformats.org/package/2006/metadata/core-properties");
        writer.WriteAttributeString("xmlns", "dc", null, "http://purl.org/dc/elements/1.1/");
        writer.WriteAttributeString("xmlns", "dcterms", null, "http://purl.org/dc/terms/");
        writer.WriteAttributeString("xmlns", "dcmitype", null, "http://purl.org/dc/dcmitype/");
        writer.WriteAttributeString("xmlns", "xsi", null, "http://www.w3.org/2001/XMLSchema-instance");
        if (!string.IsNullOrEmpty(metadata.Title)) { writer.WriteElementString("dc", "title", null, metadata.Title); }
        if (!string.IsNullOrEmpty(metadata.Subject)) { writer.WriteElementString("dc", "subject", null, metadata.Subject); }
        if (!string.IsNullOrEmpty(metadata.Author)) { writer.WriteElementString("dc", "creator", null, metadata.Author); }
        if (metadata.Keywords.Count > 0) { writer.WriteElementString("cp", "keywords", null, string.Join("; ", metadata.Keywords)); }
        if (!string.IsNullOrEmpty(metadata.Description)) { writer.WriteElementString("dc", "description", null, metadata.Description); }
        if (!string.IsNullOrEmpty(metadata.Author)) { writer.WriteElementString("cp", "lastModifiedBy", null, metadata.Author); }
        if (metadata.CreatedAt.HasValue)
        {
            writer.WriteStartElement("dcterms", "created", null);
            writer.WriteAttributeString("xsi", "type", "http://www.w3.org/2001/XMLSchema-instance", "dcterms:W3CDTF");
            writer.WriteString(metadata.CreatedAt.Value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
            writer.WriteEndElement();
        }

        if (metadata.ModifiedAt.HasValue)
        {
            writer.WriteStartElement("dcterms", "modified", null);
            writer.WriteAttributeString("xsi", "type", "http://www.w3.org/2001/XMLSchema-instance", "dcterms:W3CDTF");
            writer.WriteString(metadata.ModifiedAt.Value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
            writer.WriteEndElement();
        }

        if (!string.IsNullOrEmpty(metadata.Language)) { writer.WriteElementString("dc", "language", null, metadata.Language); }
        writer.WriteEndElement();
        writer.WriteEndDocument();
        writer.Flush();
    }

    /// <summary>Writes the edited document atomically to a new path (or explicitly overwrites an existing output).</summary>
    public async Task SaveAsAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ObjectDisposedException.ThrowIf(_disposed, this);
        var bytes = ToBytes();
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var temp = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllBytesAsync(temp, bytes, cancellationToken).ConfigureAwait(false);
            File.Move(temp, fullPath, overwrite: true);
        }
        catch
        {
            try
            {
                if (File.Exists(temp)) { File.Delete(temp); }
            }
            catch (IOException)
            {
            }

            throw;
        }
    }

    /// <summary>Writes the edited document atomically to a file path.</summary>
    public void SaveAs(string path) => SaveAsAsync(path).GetAwaiter().GetResult();

    /// <summary>Alias of SaveAs.</summary>
    public void Save(string path) => SaveAs(path);

    /// <summary>Returns the current DOCX package bytes.</summary>
    public byte[] ToBytes()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _document.MainDocumentPart?.Document?.Save();
        _document.Save();
        using var copy = new MemoryStream();
        _document.Clone(copy);
        return copy.ToArray();
    }

    /// <summary>Source path when opened from a file; SaveAs never modifies it implicitly.</summary>
    public string? SourcePath => _sourcePath;

    /// <summary>Returns the logical text of every paragraph in the body, headers and footers (formatted placeholders may span several XML runs).</summary>
    public IReadOnlyList<string> GetParagraphTexts()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return EnumerateParagraphs().Select(paragraph => string.Concat(paragraph.Descendants<W.Text>().Select(text => text.Text))).ToArray();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _document.Dispose();
        _stream.Dispose();
    }

    private W.Body Body => _document.MainDocumentPart?.Document?.Body ?? throw new ScribeValidationException("The DOCX package has no document body.");

    private IEnumerable<W.Paragraph> EnumerateParagraphs()
    {
        var main = _document.MainDocumentPart;
        if (main?.Document?.Body is null)
        {
            yield break;
        }

        foreach (var paragraph in main.Document.Body.Descendants<W.Paragraph>())
        {
            yield return paragraph;
        }

        foreach (var headerPart in main.HeaderParts)
        {
            if (headerPart.Header is null) { continue; }
            foreach (var paragraph in headerPart.Header.Descendants<W.Paragraph>()) { yield return paragraph; }
        }

        foreach (var footerPart in main.FooterParts)
        {
            if (footerPart.Footer is null) { continue; }
            foreach (var paragraph in footerPart.Footer.Descendants<W.Paragraph>()) { yield return paragraph; }
        }
    }

    private IEnumerable<W.SdtElement> EnumerateSdts()
    {
        var main = _document.MainDocumentPart;
        if (main?.Document?.Body is not null)
        {
            foreach (var sdt in main.Document.Body.Descendants<W.SdtElement>()) { yield return sdt; }
        }

        foreach (var headerPart in main?.HeaderParts ?? [])
        {
            if (headerPart.Header is null) { continue; }
            foreach (var sdt in headerPart.Header.Descendants<W.SdtElement>()) { yield return sdt; }
        }

        foreach (var footerPart in main?.FooterParts ?? [])
        {
            if (footerPart.Footer is null) { continue; }
            foreach (var sdt in footerPart.Footer.Descendants<W.SdtElement>()) { yield return sdt; }
        }
    }

    private static int ReplaceInParagraph(W.Paragraph paragraph, string placeholder, string replacement)
    {
        var texts = paragraph.Descendants<W.Text>().ToList();
        if (texts.Count == 0)
        {
            return 0;
        }

        var count = 0;
        var iterations = 0;
        while (iterations++ < 100_000)
        {
            var starts = new List<int>(texts.Count);
            var full = new StringBuilder();
            foreach (var text in texts)
            {
                starts.Add(full.Length);
                full.Append(text.Text ?? string.Empty);
            }

            var textValue = full.ToString();
            var index = textValue.IndexOf(placeholder, StringComparison.Ordinal);
            if (index < 0)
            {
                break;
            }

            var end = index + placeholder.Length;
            var first = -1;
            var last = -1;
            for (var i = 0; i < texts.Count; i++)
            {
                var nodeStart = starts[i];
                var nodeText = texts[i].Text ?? string.Empty;
                var nodeEnd = nodeStart + nodeText.Length;
                if (first < 0 && index >= nodeStart && index < nodeEnd)
                {
                    first = i;
                }

                if (end - 1 >= nodeStart && end - 1 < nodeEnd)
                {
                    last = i;
                    break;
                }
            }

            if (first < 0 || last < 0)
            {
                break;
            }

            var firstText = texts[first].Text ?? string.Empty;
            var lastText = texts[last].Text ?? string.Empty;
            var prefix = firstText[..(index - starts[first])];
            var suffix = lastText[(end - starts[last])..];
            if (first == last)
            {
                texts[first].Text = prefix + replacement + suffix;
            }
            else
            {
                texts[first].Text = prefix + replacement;
                for (var i = first + 1; i < last; i++)
                {
                    texts[i].Text = string.Empty;
                }

                texts[last].Text = suffix;
            }

            for (var i = first; i <= last; i++)
            {
                texts[i].Space = SpaceProcessingModeValues.Preserve;
            }

            count++;
        }

        if (iterations >= 100_000)
        {
            throw new ScribeValidationException("Placeholder replacement exceeded the safety limit of 100000 iterations in a paragraph.");
        }

        return count;
    }

    private static W.TableCell CreateCell(string text, bool bold)
    {
        var cell = new W.TableCell();
        cell.AppendChild(new W.TableCellProperties(new W.TableCellWidth { Type = W.TableWidthUnitValues.Auto }));
        var p = new W.Paragraph();
        var run = new W.Run();
        if (bold)
        {
            run.AppendChild(new W.RunProperties(new W.Bold()));
        }

        var parts = (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        for (var i = 0; i < parts.Length; i++)
        {
            if (i > 0) { run.AppendChild(new W.Break()); }
            run.AppendChild(new W.Text(parts[i]) { Space = SpaceProcessingModeValues.Preserve });
        }

        p.AppendChild(run);
        cell.AppendChild(p);
        return cell;
    }

    private static void InsertBeforeSection(W.Body body, OpenXmlElement element)
    {
        var section = body.Elements<W.SectionProperties>().LastOrDefault();
        if (section is not null)
        {
            body.InsertBefore(element, section);
        }
        else
        {
            body.AppendChild(element);
        }
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;
}

/// <summary>Passive text extraction for DOCX packages. Macros and active content are never executed.</summary>
public static class WordTextExtractor
{
    /// <summary>Extracts paragraph text from main document, headers and footers.</summary>
    public static string ExtractText(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var stream = File.OpenRead(path);
        return ExtractText(stream);
    }

    /// <summary>Extracts paragraph text from a DOCX stream.</summary>
    public static string ExtractText(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        var bytes = buffer.ToArray();
        using var check = new MemoryStream(bytes, writable: false);
        ScribePackageGuard.ValidateZip(check);
        using var package = WordprocessingDocument.Open(new MemoryStream(bytes), false);
        var builder = new StringBuilder();
        var main = package.MainDocumentPart;
        if (main?.Document?.Body is not null)
        {
            foreach (var element in main.Document.Body.Elements())
            {
                if (element is W.Paragraph paragraph)
                {
                    builder.Append(string.Concat(paragraph.Descendants<W.Text>().Select(text => text.Text))).Append('\n');
                }
                else if (element is W.Table table)
                {
                    foreach (var row in table.Elements<W.TableRow>())
                    {
                        builder.Append(string.Join("\t", row.Elements<W.TableCell>().Select(cell => string.Concat(cell.Descendants<W.Text>().Select(text => text.Text))))).Append('\n');
                    }
                }
                else if (element is W.SdtBlock sdtBlock)
                {
                    foreach (var sdtParagraph in sdtBlock.Descendants<W.Paragraph>())
                    {
                        builder.Append(string.Concat(sdtParagraph.Descendants<W.Text>().Select(text => text.Text))).Append('\n');
                    }
                }
            }
        }

        return builder.ToString().TrimEnd('\n');
    }
}
