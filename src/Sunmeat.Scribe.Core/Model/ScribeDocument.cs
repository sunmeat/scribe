using System.Globalization;
using System.Text;

namespace Sunmeat.Scribe;

/// <summary>Immutable, format-neutral document model.</summary>
public sealed record ScribeDocument
{
    public ScribeMetadata Metadata { get; init; } = ScribeMetadata.Empty;

    public ScribeTheme Theme { get; init; } = ScribeTheme.Default;

    public ScribePageSettings Page { get; init; } = new();

    public IReadOnlyList<ScribeSection> Sections { get; init; } = [];

    public ScribeHeaderFooter Header { get; init; } = ScribeHeaderFooter.Empty;

    public ScribeHeaderFooter Footer { get; init; } = ScribeHeaderFooter.Empty;

    public ScribeWatermark? Watermark { get; init; }

    /// <summary>All blocks of all sections in reading order.</summary>
    public IEnumerable<ScribeBlock> Blocks => Sections.SelectMany(section => section.Blocks);
}

/// <summary>A resolved heading entry used to build tables of contents and bookmarks.</summary>
public sealed record ScribeHeadingEntry(int Index, int Level, string Text, string Anchor, string WordBookmark);

/// <summary>Computes deterministic heading anchors for TOC, navigation and bookmarks.</summary>
public static class ScribeOutline
{
    /// <summary>Builds the heading list from all document blocks.</summary>
    public static IReadOnlyList<ScribeHeadingEntry> Build(ScribeDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var result = new List<ScribeHeadingEntry>();
        foreach (var heading in document.Blocks.OfType<ScribeHeading>())
        {
            var index = result.Count;
            result.Add(new ScribeHeadingEntry(
                index,
                heading.Level,
                heading.Text,
                $"heading-{index}-{Slugify(heading.Text)}",
                $"_scribe_heading_{index}"));
        }

        return result;
    }

    /// <summary>Converts heading text to a lowercase ASCII anchor fragment.</summary>
    public static string Slugify(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "section";
        }

        var normalized = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(text.Length);
        var lastDash = false;
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsAsciiLetterOrDigit(ch))
            {
                builder.Append(char.ToLowerInvariant(ch));
                lastDash = false;
            }
            else if (!lastDash && builder.Length > 0)
            {
                builder.Append('-');
                lastDash = true;
            }
        }

        var slug = builder.ToString().Trim('-');
        return slug.Length == 0 ? "section" : (slug.Length > 48 ? slug[..48].TrimEnd('-') : slug);
    }
}

/// <summary>Configuration limits applied by builders and importers.</summary>
public sealed record ScribeLimits
{
    public static ScribeLimits Default { get; } = new();

    public int MaxBlocks { get; init; } = 200_000;

    public int MaxTableRows { get; init; } = 200_000;

    public int MaxTableColumns { get; init; } = 256;

    public double MaxImageWidth { get; init; } = 8000;

    public double MaxImageHeight { get; init; } = 8000;

    public long MaxImageBytes { get; init; } = 32 * 1024 * 1024;

    public long MaxDecodedImagePixels { get; init; } = 40_000_000;
}

/// <summary>Validation of the format-neutral model before export.</summary>
public static class ScribeDocumentValidator
{
    /// <summary>Validates a document and returns non-fatal warnings; throws on structural errors.</summary>
    public static IReadOnlyList<ScribeWarning> Validate(ScribeDocument document, ScribeLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        limits ??= ScribeLimits.Default;
        document.Page.Validate();

        var warnings = new List<ScribeWarning>();
        if (document.Watermark is { } watermark)
        {
            if (watermark.Text is null && watermark.ImageData is null)
            {
                throw new ScribeValidationException("A watermark needs text or image data.");
            }

            if (watermark.Opacity is < 0 or > 1)
            {
                throw new ScribeValidationException("Watermark opacity must be between 0 and 1.");
            }
        }

        var total = 0;
        foreach (var section in document.Sections)
        {
            foreach (var block in section.Blocks)
            {
                total++;
                if (total > limits.MaxBlocks)
                {
                    throw new ScribeValidationException($"The document exceeds the limit of {limits.MaxBlocks} blocks.");
                }

                ValidateBlock(block, limits, warnings);
            }
        }

        if (total == 0)
        {
            warnings.Add(new ScribeWarning("SCRIBE-EMPTY-DOCUMENT", "The document contains no blocks."));
        }

        return warnings;
    }

    private static void ValidateBlock(ScribeBlock block, ScribeLimits limits, List<ScribeWarning> warnings)
    {
        switch (block)
        {
            case ScribeHeading heading:
                if (heading.Level is < 1 or > 6)
                {
                    throw new ScribeValidationException($"Heading level {heading.Level} is outside the supported range 1-6.");
                }

                if (!double.IsFinite(heading.Level))
                {
                    throw new ScribeValidationException("Heading text is invalid.");
                }

                break;
            case ScribeTable table:
                if (table.PageSize is < 1 or > 10_000)
                {
                    throw new ScribeValidationException("Table page size must be between 1 and 10000 rows.");
                }

                if (table.Rows.Count > limits.MaxTableRows)
                {
                    throw new ScribeValidationException($"A table exceeds the limit of {limits.MaxTableRows} rows.");
                }

                if (table.Columns.Count > limits.MaxTableColumns)
                {
                    throw new ScribeValidationException($"A table exceeds the limit of {limits.MaxTableColumns} columns.");
                }

                if (table.Columns.Count == 0 && table.Rows.Count > 0)
                {
                    throw new ScribeValidationException("A table with rows must declare at least one column.");
                }

                foreach (var row in table.Rows)
                {
                    if (row.Cells.Count > table.Columns.Count)
                    {
                        throw new ScribeValidationException("A table row contains more cells than the declared column count.");
                    }
                }

                break;
            case ScribeImage image:
                if (image.Data.Length == 0)
                {
                    throw new ScribeValidationException("An image block has no data.");
                }

                if (image.Width is <= 0 || image.Height is <= 0)
                {
                    throw new ScribeValidationException("Image dimensions must be positive when specified.");
                }

                if (image.Data.LongLength > limits.MaxImageBytes)
                {
                    throw new ScribeValidationException($"An embedded image exceeds the limit of {limits.MaxImageBytes} bytes.");
                }

                break;
            case ScribeChartBlock chartBlock:
                var chart = chartBlock.Chart;
                if (chart.Series.Count == 0)
                {
                    throw new ScribeValidationException("A chart needs at least one series.");
                }

                foreach (var series in chart.Series)
                {
                    if (series.Kind is ScribeChartKind.Scatter)
                    {
                        if (series.XValues.Count == 0 || series.XValues.Count != series.YValues.Count)
                        {
                            throw new ScribeValidationException("Scatter series must have equal non-empty X and Y values.");
                        }
                    }
                    else if (series.Categories.Count == 0 || series.Categories.Count != series.Values.Count)
                    {
                        throw new ScribeValidationException("Chart series categories and values must be non-empty and have equal length.");
                    }

                    var finite = series.Values.Concat(series.XValues).Concat(series.YValues)
                        .Where(value => value.HasValue).Select(value => value!.Value);
                    if (finite.Any(value => !double.IsFinite(value)))
                    {
                        throw new ScribeValidationException("Chart values must be finite; use null for missing values.");
                    }
                }

                break;
            case ScribeQrCode qr:
                if (string.IsNullOrEmpty(qr.Data))
                {
                    throw new ScribeValidationException("A QR code needs non-empty data.");
                }

                if (qr.Size is < 16 or > 2000)
                {
                    throw new ScribeValidationException("QR code size must be between 16 and 2000 points.");
                }

                break;
            case ScribeBarcode barcode:
                if (string.IsNullOrEmpty(barcode.Data))
                {
                    throw new ScribeValidationException("A barcode needs non-empty data.");
                }

                if (barcode.Width is < 16 or > 2000 || barcode.Height is < 8 or > 1000)
                {
                    throw new ScribeValidationException("Barcode dimensions are outside the supported range.");
                }

                break;
            case ScribeCustomBlock custom when string.IsNullOrWhiteSpace(custom.Name):
                throw new ScribeValidationException("A custom block needs a non-empty name.");
        }
    }
}
