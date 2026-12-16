using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Sunmeat.Scribe;

/// <summary>Result of importing Markdown, including skipped unsafe or unsupported constructs.</summary>
public sealed record MarkdownImportResult(ScribeDocument Document, IReadOnlyList<ScribeWarning> Warnings);

/// <summary>Imports CommonMark and selected GFM constructs into the format-neutral Scribe document model.</summary>
public static class ScribeMarkdown
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UsePipeTables().UseTaskLists().UseEmphasisExtras().Build();

    /// <summary>Parses Markdown into a Scribe document. Raw HTML is discarded and never passed through.</summary>
    public static ScribeDocument Import(string markdown) => ImportDetailed(markdown).Document;

    /// <summary>Parses Markdown and reports every skipped construct.</summary>
    public static MarkdownImportResult ImportDetailed(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        var warnings = new List<ScribeWarning>();
        var markdownDocument = Markdown.Parse(markdown, Pipeline);
        var blocks = new List<ScribeBlock>();
        foreach (var block in markdownDocument)
        {
            ConvertBlock(block, blocks, warnings);
        }

        var document = new ScribeDocument
        {
            Metadata = new ScribeMetadata { Language = "en" },
            Sections = [new ScribeSection { Blocks = blocks.ToArray() }],
        };
        ScribeDocumentValidator.Validate(document);
        return new MarkdownImportResult(document, warnings);
    }

    private static void ConvertBlock(Block block, List<ScribeBlock> output, List<ScribeWarning> warnings)
    {
        switch (block)
        {
            case HeadingBlock heading:
                output.Add(new ScribeHeading(InlineText(heading.Inline), Math.Clamp(heading.Level, 1, 6)));
                break;
            case ParagraphBlock paragraph:
                output.Add(new ScribeParagraph(CollectRuns(paragraph.Inline, new InlineStyle(), warnings)));
                break;
            case FencedCodeBlock fenced:
                output.Add(new ScribeCodeBlock(GetLines(fenced), fenced.Info));
                break;
            case CodeBlock code:
                output.Add(new ScribeCodeBlock(GetLines(code)));
                break;
            case ListBlock list:
                var items = new List<ScribeListItem>();
                var checklist = false;
                CollectListItems(list, 0, items, ref checklist, warnings);
                output.Add(new ScribeList { Ordered = list.IsOrdered, Checklist = checklist, Items = items });
                break;
            case QuoteBlock quote:
                var quoteRuns = new List<ScribeTextRun>();
                foreach (var child in quote)
                {
                    if (child is ParagraphBlock quoteParagraph)
                    {
                        if (quoteRuns.Count > 0)
                        {
                            quoteRuns.Add(new ScribeTextRun("\n"));
                        }

                        quoteRuns.AddRange(CollectRuns(quoteParagraph.Inline, new InlineStyle(), warnings));
                    }
                    else
                    {
                        warnings.Add(new ScribeWarning("SCRIBE-MD-IMPORT-QUOTE", $"Nested {child.GetType().Name} inside a block quote was not imported.", child.GetType().Name, "skipped"));
                    }
                }

                output.Add(new ScribeBlockQuote { Runs = quoteRuns });
                break;
            case ThematicBreakBlock:
                output.Add(new ScribeHorizontalRule());
                break;
            case Table table:
                ConvertTable(table, output, warnings);
                break;
            case HtmlBlock:
                warnings.Add(new ScribeWarning("SCRIBE-MD-IMPORT-HTML", "Raw HTML blocks are not imported for security; the block was skipped.", nameof(HtmlBlock), "skipped"));
                break;
            case LinkReferenceDefinitionGroup:
                break;
            default:
                warnings.Add(new ScribeWarning("SCRIBE-MD-IMPORT-UNKNOWN", $"Markdown block {block.GetType().Name} is not supported and was skipped.", block.GetType().Name, "skipped"));
                break;
        }
    }

    private static void CollectListItems(ListBlock list, int level, List<ScribeListItem> items, ref bool checklist, List<ScribeWarning> warnings)
    {
        foreach (var child in list)
        {
            if (child is not ListItemBlock item)
            {
                continue;
            }

            string? text = null;
            var isTask = false;
            var isChecked = false;
            var nestedLists = new List<ListBlock>();
            foreach (var itemBlock in item)
            {
                if (itemBlock is ParagraphBlock paragraph)
                {
                    var task = FindTaskList(paragraph.Inline);
                    if (task is not null)
                    {
                        isTask = true;
                        isChecked = task.Checked;
                        checklist = true;
                    }

                    var runs = CollectRuns(paragraph.Inline, new InlineStyle(), warnings);
                    var value = string.Concat(runs.Select(run => run.Text));
                    text = text is null ? value : text + "\n" + value;
                }
                else if (itemBlock is ListBlock nested)
                {
                    nestedLists.Add(nested);
                }
                else
                {
                    warnings.Add(new ScribeWarning("SCRIBE-MD-IMPORT-LIST", $"Only text and nested lists are imported inside list items; {itemBlock.GetType().Name} was skipped.", itemBlock.GetType().Name, "skipped"));
                }
            }

            if (text is not null)
            {
                items.Add(new ScribeListItem(text, level) { IsChecked = isChecked && isTask });
            }

            foreach (var nested in nestedLists)
            {
                CollectListItems(nested, level + 1, items, ref checklist, warnings);
            }
        }
    }

    private static TaskList? FindTaskList(ContainerInline? container)
    {
        for (var inline = container?.FirstChild; inline is not null; inline = inline.NextSibling)
        {
            if (inline is TaskList task)
            {
                return task;
            }
        }

        return null;
    }

    private static void ConvertTable(Table table, List<ScribeBlock> output, List<ScribeWarning> warnings)
    {
        var rows = table.OfType<TableRow>().ToArray();
        if (rows.Length == 0)
        {
            return;
        }

        var columns = new List<ScribeTableColumn>();
        var headerRow = rows[0];
        for (var i = 0; i < headerRow.Count; i++)
        {
            var alignment = ScribeTextAlignment.Left;
            if (i < table.ColumnDefinitions.Count)
            {
                alignment = table.ColumnDefinitions[i].Alignment switch
                {
                    TableColumnAlign.Center => ScribeTextAlignment.Center,
                    TableColumnAlign.Right => ScribeTextAlignment.Right,
                    _ => ScribeTextAlignment.Left,
                };
            }

            columns.Add(new ScribeTableColumn
            {
                Header = headerRow[i] is TableCell headerCell ? CellText(headerCell, warnings) : string.Empty,
                Alignment = alignment,
            });
        }

        var tableRows = new List<ScribeTableRow>();
        for (var rowIndex = 1; rowIndex < rows.Length; rowIndex++)
        {
            var row = rows[rowIndex];
            var cells = new List<ScribeTableCell>();
            for (var i = 0; i < columns.Count; i++)
            {
                cells.Add(i < row.Count && row[i] is TableCell cell
                    ? new ScribeTableCell(CellText(cell, warnings)) { Alignment = columns[i].Alignment }
                    : new ScribeTableCell(string.Empty));
            }

            tableRows.Add(new ScribeTableRow { Cells = cells });
        }

        output.Add(new ScribeTable { Columns = columns, Rows = tableRows });
    }

    private static string CellText(TableCell cell, List<ScribeWarning> warnings)
    {
        if (cell.Count == 0)
        {
            return string.Empty;
        }

        if (cell[0] is ParagraphBlock paragraph)
        {
            return string.Concat(CollectRuns(paragraph.Inline, new InlineStyle(), warnings).Select(run => run.Text));
        }

        return string.Empty;
    }

    private sealed record InlineStyle(bool Bold = false, bool Italic = false, bool Underline = false, bool Strikethrough = false, string? Link = null);

    private static List<ScribeTextRun> CollectRuns(ContainerInline? container, InlineStyle style, List<ScribeWarning> warnings)
    {
        var runs = new List<ScribeTextRun>();
        AppendInlines(container, style, runs, warnings);
        return runs;
    }

    private static void AppendInlines(ContainerInline? container, InlineStyle style, List<ScribeTextRun> runs, List<ScribeWarning> warnings)
    {
        if (container is null)
        {
            return;
        }

        for (var inline = container.FirstChild; inline is not null; inline = inline.NextSibling)
        {
            switch (inline)
            {
                case LiteralInline literal:
                    runs.Add(Run(literal.Content.ToString(), style));
                    break;
                case EmphasisInline emphasis:
                    var next = emphasis.DelimiterChar == '~' || emphasis.DelimiterCount >= 2
                        ? style with { Bold = emphasis.DelimiterChar != '~' || style.Bold, Strikethrough = style.Strikethrough || emphasis.DelimiterChar == '~' }
                        : style with { Italic = true };
                    AppendInlines(emphasis, next, runs, warnings);
                    break;
                case CodeInline code:
                    runs.Add(new ScribeTextRun(code.Content) { IsCode = true, Bold = style.Bold, Italic = style.Italic, Link = style.Link });
                    break;
                case LinkInline link:
                    if (link.IsImage)
                    {
                        warnings.Add(new ScribeWarning("SCRIBE-MD-IMPORT-IMAGE", "Markdown image links are not fetched or embedded during import; the image was skipped.", nameof(LinkInline), "skipped"));
                        break;
                    }

                    var url = SafeLink(link.Url, warnings);
                    AppendInlines(link, style with { Link = url }, runs, warnings);
                    if (link.FirstChild is null && url is not null)
                    {
                        runs.Add(Run(url, style with { Link = url }));
                    }

                    break;
                case AutolinkInline autolink:
                    var autoUrl = SafeLink(autolink.Url, warnings);
                    runs.Add(new ScribeTextRun(autolink.Url) { Link = autoUrl, Bold = style.Bold, Italic = style.Italic });
                    break;
                case LineBreakInline lineBreak:
                    runs.Add(new ScribeTextRun(lineBreak.IsHard ? "\n" : " ") { Bold = style.Bold, Italic = style.Italic });
                    break;
                case HtmlInline:
                    warnings.Add(new ScribeWarning("SCRIBE-MD-IMPORT-HTML", "Inline raw HTML is not imported for security; the tag was skipped.", nameof(HtmlInline), "skipped"));
                    break;
                case HtmlEntityInline entity:
                    runs.Add(Run(entity.Transcoded.ToString(), style));
                    break;
                case ContainerInline child:
                    AppendInlines(child, style, runs, warnings);
                    break;
                case TaskList:
                    break;
                default:
                    warnings.Add(new ScribeWarning("SCRIBE-MD-IMPORT-INLINE", $"Inline type {inline.GetType().Name} was skipped during Markdown import.", inline.GetType().Name, "skipped"));
                    break;
            }
        }
    }

    private static ScribeTextRun Run(string text, InlineStyle style) => new(text)
    {
        Bold = style.Bold,
        Italic = style.Italic,
        Strikethrough = style.Strikethrough,
        Underline = style.Underline,
        Link = style.Link,
    };

    private static string? SafeLink(string? url, List<ScribeWarning> warnings)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        try
        {
            ScribeLinkGuard.Validate(url);
            return url;
        }
        catch (ArgumentException)
        {
            warnings.Add(new ScribeWarning("SCRIBE-MD-IMPORT-LINK", $"Markdown link target '{url}' uses an unsupported scheme and was kept as plain text.", nameof(LinkInline), "plain-text"));
            return null;
        }
    }

    private static string InlineText(ContainerInline? inline)
    {
        var runs = CollectRuns(inline, new InlineStyle(), []);
        return string.Concat(runs.Select(run => run.Text));
    }

    private static string GetLines(LeafBlock block)
    {
        var builder = new System.Text.StringBuilder();
        var lines = block.Lines;
        for (var i = 0; i < lines.Count; i++)
        {
            if (i > 0)
            {
                builder.Append('\n');
            }

            builder.Append(lines.Lines[i].Slice.ToString());
        }

        return builder.ToString();
    }
}
