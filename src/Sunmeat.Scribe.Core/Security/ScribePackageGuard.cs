using System.IO.Compression;

namespace Sunmeat.Scribe;

/// <summary>Resource limits for ZIP-based document packages (DOCX, XLSX, PPTX, ODF, EPUB).</summary>
public sealed record ScribePackageLimits
{
    public static ScribePackageLimits Default { get; } = new();

    public int MaxEntries { get; init; } = 4096;

    public long MaxTotalUncompressedBytes { get; init; } = 256L * 1024 * 1024;

    public long MaxEntryUncompressedBytes { get; init; } = 64L * 1024 * 1024;

    /// <summary>Maximum compressed-to-uncompressed ratio allowed for any entry larger than 1 MiB.</summary>
    public double MaxCompressionRatio { get; init; } = 200;
}

/// <summary>Validates the ZIP container before XML parsers touch untrusted documents.</summary>
public static class ScribePackageGuard
{
    /// <summary>
    /// Inspects the central directory without extracting files: rejects excessive entry counts, declared
    /// sizes, suspicious compression ratios and traversal paths. Leaves the stream position unchanged.
    /// </summary>
    public static void ValidateZip(Stream stream, ScribePackageLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanSeek)
        {
            throw new ScribeValidationException("Package validation requires a seekable stream.");
        }

        limits ??= ScribePackageLimits.Default;
        var origin = stream.Position;
        try
        {
            stream.Position = 0;
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            if (archive.Entries.Count > limits.MaxEntries)
            {
                throw new ScribeValidationException($"The package contains {archive.Entries.Count} entries, exceeding the limit of {limits.MaxEntries}.");
            }

            long total = 0;
            foreach (var entry in archive.Entries)
            {
                var name = entry.FullName;
                if (name.Contains("..", StringComparison.Ordinal) || name.StartsWith('/') || name.StartsWith('\\') || name.Contains(':', StringComparison.Ordinal) || name.Contains('\0'))
                {
                    throw new ScribeValidationException($"The package contains an unsafe entry path: '{name}'.");
                }

                if (entry.Length > limits.MaxEntryUncompressedBytes)
                {
                    throw new ScribeValidationException($"Package entry '{name}' declares {entry.Length} bytes, exceeding the per-entry limit.");
                }

                total += entry.Length;
                if (total > limits.MaxTotalUncompressedBytes)
                {
                    throw new ScribeValidationException($"The package declares more than {limits.MaxTotalUncompressedBytes} uncompressed bytes.");
                }

                if (entry.Length > 1024 * 1024 && entry.CompressedLength > 0)
                {
                    var ratio = (double)entry.Length / entry.CompressedLength;
                    if (ratio > limits.MaxCompressionRatio)
                    {
                        throw new ScribeValidationException($"Package entry '{name}' has a compression ratio of {ratio:0} which indicates a ZIP bomb.");
                    }
                }
            }
        }
        catch (InvalidDataException ex)
        {
            throw new ScribeValidationException($"The file is not a valid ZIP-based document package: {ex.Message}", ex);
        }
        finally
        {
            stream.Position = origin;
        }
    }

    /// <summary>Returns true when a package contains a VBA macro project.</summary>
    public static bool ContainsMacros(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var origin = stream.Position;
        try
        {
            stream.Position = 0;
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            return archive.Entries.Any(entry => entry.FullName.Contains("vbaProject.bin", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            stream.Position = origin;
        }
    }
}
