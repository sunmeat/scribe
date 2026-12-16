using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace Sunmeat.Scribe;

/// <summary>Result of importing an existing DOCX into the Scribe document model.</summary>
public sealed record WordImportResult(ScribeDocument Document, IReadOnlyList<ScribeWarning> Warnings);

/// <summary>Best-effort structural DOCX import. Formatting that cannot be represented is reported as warnings.</summary>
public static class WordDocumentReader
{
    /// <summary>Imports headings, paragraphs, emphasis runs, hyperlinks and simple tables from a DOCX file.</summary>
    public static WordImportResult Import(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Import(File.ReadAllBytes(path));
    }

    /// <summary>Imports a DOCX package from bytes.</summary>
    public static WordImportResult Import(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return Import(buffer.ToArray());
    }

    /// <summary>Imports a DOCX package from bytes.</summary>
    public static WordImportResult Import(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        using (var check = new MemoryStream(bytes, writable: false))
        {
            ScribePackageGuard.ValidateZip(check);
        }

        var warnings = new List<ScribeWarning>();
        using var memory = new MemoryStream(bytes, writable: false);
        using var package = WordprocessingDocument.Open(memory, false);
        var main = package.MainDocumentPart ?? throw new ScribeValidationException("The DOCX package has no main document part.");
        var body = main.Document?.Body ?? throw new ScribeValidationException("The DOCX package has no document body.");
        var blocks = new List<ScribeBlock>();
        foreach (var element in body.Elements())
        {
            if (element is W.Paragraph paragraph)
            {
                ConvertParagraph(paragraph, main, blocks, warnings);
            }
            else if (element is W.Table table)
            {
                ConvertTable(table, blocks, warnings);
            }
            else if (element is W.SdtBlock sdt)
            {
                foreach (var inner in sdt.Descendants<W.Paragraph>())
                {
                    ConvertParagraph(inner, main, blocks, warnings);
                }
            }
        }

        if (main.HeaderParts.Any(part => part.Header?.Descendants<W.Paragraph>().Any(p => p.Descendants<W.Text>().Any(t => !string.IsNullOrWhiteSpace(t.Text))) == true) ||
            main.FooterParts.Any(part => part.Footer?.Descendants<W.Paragraph>().Any(p => p.Descendants<W.Text>().Any(t => !string.IsNullOrWhiteSpace(t.Text))) == true))
        {
            warnings.Add(new ScribeWarning("SCRIBE-DOCX-IMPORT-HEADER-FOOTER", "DOCX headers and footers are not imported into the document model; they were skipped.", "Header/Footer", "skipped"));
        }

        if (ScribePackageGuard.ContainsMacros(new MemoryStream(bytes)))
        {
            warnings.Add(new ScribeWarning("SCRIBE-DOCX-IMPORT-MACROS", "The package contains macros; macros were not executed or imported.", "vbaProject", "ignored"));
        }

        var metadata = new ScribeMetadata
        {
            Title = NullIfEmpty(package.PackageProperties.Title),
            Author = NullIfEmpty(package.PackageProperties.Creator),
            Subject = NullIfEmpty(package.PackageProperties.Subject),
            Description = NullIfEmpty(package.PackageProperties.Description),
            Keywords = string.IsNullOrWhiteSpace(package.PackageProperties.Keywords) ? [] : package.PackageProperties.Keywords!.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries),
            Language = NullIfEmpty(package.PackageProperties.Language),
        };
        var document = new ScribeDocument
        {
            Metadata = metadata,
            Sections = [new ScribeSection { Blocks = blocks.ToArray() }],
        };
        ScribeDocumentValidator.Validate(document);
        return new WordImportResult(document, warnings);
    }

    private static void ConvertParagraph(W.Paragraph paragraph, MainDocumentPart main, List<ScribeBlock> blocks, List<ScribeWarning> warnings)
    {
        var text = string.Concat(paragraph.Descendants<W.Text>().Select(node => node.Text));
        if (paragraph.Descendants<W.FieldCode>().Any(code => (code.Text ?? string.Empty).TrimStart().StartsWith("TOC", StringComparison.OrdinalIgnoreCase)))
        {
            blocks.Add(new ScribeTableOfContents());
            return;
        }

        if (paragraph.Descendants<W.Drawing>().Any())
        {
            warnings.Add(new ScribeWarning("SCRIBE-DOCX-IMPORT-IMAGE", "Embedded Word images are not imported during structural DOCX conversion; images were skipped.", "Drawing", "skipped"));
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var styleId = paragraph.ParagraphProperties?.ParagraphStyleId?.Val?.Value;
        var level = HeadingLevel(styleId);
        if (level is not null)
        {
            blocks.Add(new ScribeHeading(text.Trim(), level.Value));
            return;
        }

        var runs = new List<ScribeTextRun>();
        foreach (var run in paragraph.Descendants<W.Run>())
        {
            var props = run.RunProperties;
            var builder = new System.Text.StringBuilder();
            foreach (var child in run.ChildElements)
            {
                if (child is W.Text textNode) { builder.Append(textNode.Text); }
                else if (child is W.Break or W.CarriageReturn) { builder.Append('\n'); }
                else if (child is W.TabChar) { builder.Append('\t'); }
            }

            if (builder.Length == 0)
            {
                continue;
            }

            string? link = null;
            var hyperlink = run.Ancestors<W.Hyperlink>().FirstOrDefault();
            if (hyperlink is not null)
            {
                if (hyperlink.Id?.Value is { } relId)
                {
                    var relationship = main.HyperlinkRelationships.FirstOrDefault(rel => rel.Id == relId);
                    if (relationship?.Uri is { } uri && uri.Scheme is "http" or "https" or "mailto" or "tel")
                    {
                        link = uri.AbsoluteUri;
                    }
                }
                else if (!string.IsNullOrEmpty(hyperlink.Anchor?.Value))
                {
                    link = "#" + hyperlink.Anchor!.Value;
                }
            }

            var color = props?.Color?.Val?.Value;
            runs.Add(new ScribeTextRun(builder.ToString())
            {
                Bold = props?.Bold is not null,
                Italic = props?.Italic is not null,
                Underline = props?.Underline is not null,
                Strikethrough = props?.Strike is not null,
                IsCode = props?.RunStyle?.Val?.Value == "Code",
                FontFamily = props?.RunFonts?.Ascii?.Value,
                FontSize = double.TryParse(props?.FontSize?.Val?.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var halfPoints) ? halfPoints / 2 : null,
                Color = ScribeColor.TryParse("#" + color, out var parsed) && color?.Length == 6 ? parsed : null,
                Link = link,
            });
        }

        var justification = paragraph.ParagraphProperties?.Justification?.Val?.Value;
        var alignment = justification == W.JustificationValues.Center ? ScribeTextAlignment.Center
            : justification == W.JustificationValues.Right ? ScribeTextAlignment.Right
            : justification == W.JustificationValues.Both ? ScribeTextAlignment.Justify
            : ScribeTextAlignment.Left;
        blocks.Add(new ScribeParagraph(runs) { Alignment = alignment });
    }

    private static int? HeadingLevel(string? styleId)
    {
        if (string.IsNullOrEmpty(styleId))
        {
            return null;
        }

        if (styleId.Equals("Title", StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        if (styleId.StartsWith("Heading", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(styleId["Heading".Length..], out var number) && number is >= 1 and <= 6)
        {
            return number;
        }

        return null;
    }

    private static void ConvertTable(W.Table table, List<ScribeBlock> blocks, List<ScribeWarning> warnings)
    {
        var rows = table.Elements<W.TableRow>().ToArray();
        if (rows.Length == 0)
        {
            return;
        }

        var cellRows = rows.Select(row => row.Elements<W.TableCell>().Select(cell => ConvertCell(cell, warnings)).ToArray()).ToArray();
        var maxColumns = cellRows.Max(cells => cells.Length);
        if (maxColumns == 0)
        {
            return;
        }

        var columns = new List<ScribeTableColumn>();
        for (var c = 0; c < maxColumns; c++)
        {
            (string Text, ScribeTextAlignment Alignment, bool? Bold)? cell = c < cellRows[0].Length ? cellRows[0][c] : null;
            columns.Add(new ScribeTableColumn { Header = cell?.Text ?? string.Empty, Alignment = cell?.Alignment ?? ScribeTextAlignment.Left });
        }

        var bodyRows = new List<ScribeTableRow>();
        for (var r = 1; r < cellRows.Length; r++)
        {
            var cells = new List<ScribeTableCell>();
            for (var c = 0; c < maxColumns; c++)
            {
                (string Text, ScribeTextAlignment Alignment, bool? Bold)? cell = c < cellRows[r].Length ? cellRows[r][c] : null;
                cells.Add(new ScribeTableCell(cell?.Text ?? string.Empty) { Alignment = cell?.Alignment ?? ScribeTextAlignment.Left, Bold = cell?.Bold });
            }

            bodyRows.Add(new ScribeTableRow { Cells = cells });
        }

        blocks.Add(new ScribeTable { Columns = columns, Rows = bodyRows });
    }

    private static (string Text, ScribeTextAlignment Alignment, bool? Bold) ConvertCell(W.TableCell cell, List<ScribeWarning> warnings)
    {
        if (cell.Elements<W.Table>().Any())
        {
            warnings.Add(new ScribeWarning("SCRIBE-DOCX-IMPORT-NESTED-TABLE", "Nested Word tables are not imported; the nested table was skipped.", nameof(ScribeTable), "skipped"));
        }

        var paragraphs = cell.Elements<W.Paragraph>().Select(paragraph => string.Concat(paragraph.Descendants<W.Text>().Select(node => node.Text))).ToArray();
        var alignment = cell.Elements<W.Paragraph>().Select(paragraph => paragraph.ParagraphProperties?.Justification?.Val?.Value).Where(value => value is not null).Select(value => value!.Value)
            .Select(value => value == W.JustificationValues.Center ? ScribeTextAlignment.Center : value == W.JustificationValues.Right ? ScribeTextAlignment.Right : ScribeTextAlignment.Left).FirstOrDefault();
        var bold = cell.Descendants<W.Bold>().Any();
        return (string.Join("\n", paragraphs).Trim(), alignment, bold);
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;
}
