using PdfSharp.Fonts;

namespace Sunmeat.Scribe;

/// <summary>Registers custom TrueType fonts for PDF embedding and maps theme families to bundled DejaVu fallbacks.</summary>
public static class ScribePdfFonts
{
    private static readonly object Gate = new();
    private static PdfFontResolver? _resolver;

    internal static void EnsureInitialized()
    {
        lock (Gate)
        {
            if (_resolver is not null)
            {
                return;
            }

            _resolver = new PdfFontResolver();
            GlobalFontSettings.FontResolver = _resolver;
        }
    }

    /// <summary>Registers a custom font family. Missing styles fall back to the regular face with simulated emphasis where supported.</summary>
    public static void Register(string family, byte[] regular, byte[]? bold = null, byte[]? italic = null, byte[]? boldItalic = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(family);
        ArgumentNullException.ThrowIfNull(regular);
        if (regular.Length == 0)
        {
            throw new ArgumentException("Font data cannot be empty.", nameof(regular));
        }

        ValidateTrueType(regular);
        foreach (var face in new[] { bold, italic, boldItalic })
        {
            if (face is not null)
            {
                ValidateTrueType(face);
            }
        }

        EnsureInitialized();
        _resolver!.RegisterCustom(family.Trim(), regular, bold ?? regular, italic ?? regular, boldItalic ?? bold ?? regular);
    }

    private static void ValidateTrueType(byte[] data)
    {
        if (data.Length > 40 * 1024 * 1024)
        {
            throw new ScribeValidationException("Custom font data exceeds the 40 MB safety limit.");
        }

        if (data.Length < 12 || !(data[0] == 0 && data[1] == 1 && data[2] == 0 && data[3] == 0) && !(data[0] == (byte)'t' && data[1] == (byte)'t' && data[2] == (byte)'c' && data[3] == (byte)'f') && !(data[0] == (byte)'O' && data[1] == (byte)'T' && data[2] == (byte)'T' && data[3] == (byte)'O'))
        {
            throw new ScribeValidationException("Only TrueType or OpenType font files are accepted.");
        }
    }

    /// <summary>Returns the bundled font family used as the default PDF fallback.</summary>
    public static string DefaultFamily => "DejaVu Sans";
}

internal sealed class PdfFontResolver : IFontResolver
{
    private readonly object _gate = new();
    private readonly Dictionary<string, byte[]> _faces = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string[]> _families = new(StringComparer.OrdinalIgnoreCase);
    private int _counter;

    internal PdfFontResolver()
    {
        Load("DejaVu Sans", "sans", "DejaVuSans.ttf", "DejaVuSans-Bold.ttf", "DejaVuSans-Oblique.ttf", "DejaVuSans-BoldOblique.ttf");
        Load("DejaVu Serif", "serif", "DejaVuSerif.ttf", "DejaVuSerif-Bold.ttf", "DejaVuSerif.ttf", "DejaVuSerif-Bold.ttf");
        Load("DejaVu Sans Mono", "mono", "DejaVuSansMono.ttf", "DejaVuSansMono.ttf", "DejaVuSansMono.ttf", "DejaVuSansMono.ttf");
        foreach (var alias in new[] { "Arial", "Helvetica", "Segoe UI", "Calibri", "Verdana", "Tahoma", "Roboto", "Noto Sans", "Inter", "Open Sans" })
        {
            _families[alias] = _families["DejaVu Sans"];
        }

        foreach (var alias in new[] { "Georgia", "Times New Roman", "Times", "Cambria", "Garamond", "Palatino Linotype", "Book Antiqua", "Serif" })
        {
            _families[alias] = _families["DejaVu Serif"];
        }

        foreach (var alias in new[] { "Consolas", "Courier New", "Courier", "Cascadia Mono", "Menlo", "Monaco", "Monospace" })
        {
            _families[alias] = _families["DejaVu Sans Mono"];
        }
    }

    private void Load(string family, string keyPrefix, string regular, string bold, string italic, string boldItalic)
    {
        var assembly = typeof(PdfFontResolver).Assembly;
        byte[] Read(string file)
        {
            using var stream = assembly.GetManifestResourceStream("Sunmeat.Scribe.Pdf.Fonts." + file)
                ?? throw new ScribeRenderException($"Bundled PDF font resource '{file}' is missing from the package.");
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }

        var faces = new[] { keyPrefix + "#regular", keyPrefix + "#bold", keyPrefix + "#italic", keyPrefix + "#bolditalic" };
        _faces[faces[0]] = Read(regular);
        _faces[faces[1]] = Read(bold);
        _faces[faces[2]] = Read(italic);
        _faces[faces[3]] = Read(boldItalic);
        _families[family] = faces;
    }

    internal void RegisterCustom(string family, byte[] regular, byte[] bold, byte[] italic, byte[] boldItalic)
    {
        lock (_gate)
        {
            var prefix = "custom" + Interlocked.Increment(ref _counter).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var faces = new[] { prefix + "#regular", prefix + "#bold", prefix + "#italic", prefix + "#bolditalic" };
            _faces[faces[0]] = regular;
            _faces[faces[1]] = bold;
            _faces[faces[2]] = italic;
            _faces[faces[3]] = boldItalic;
            _families[family] = faces;
        }
    }

    public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic)
    {
        string[] faces;
        lock (_gate)
        {
            if (!_families.TryGetValue(familyName.Trim(), out faces!))
            {
                var lower = familyName.ToLowerInvariant();
                faces = lower.Contains("mono", StringComparison.Ordinal) || lower.Contains("code", StringComparison.Ordinal) || lower.Contains("courier", StringComparison.Ordinal) || lower.Contains("consolas", StringComparison.Ordinal)
                    ? _families["DejaVu Sans Mono"]
                    : lower.Contains("serif", StringComparison.Ordinal) || lower.Contains("georgia", StringComparison.Ordinal) || lower.Contains("times", StringComparison.Ordinal) || lower.Contains("garamond", StringComparison.Ordinal) || lower.Contains("cambria", StringComparison.Ordinal)
                        ? _families["DejaVu Serif"]
                        : _families["DejaVu Sans"];
            }
        }

        var index = (bold, italic) switch
        {
            (true, true) => 3,
            (true, false) => 1,
            (false, true) => 2,
            _ => 0,
        };
        return new FontResolverInfo(faces[index]);
    }

    public byte[] GetFont(string faceName)
    {
        lock (_gate)
        {
            return _faces[faceName];
        }
    }
}
