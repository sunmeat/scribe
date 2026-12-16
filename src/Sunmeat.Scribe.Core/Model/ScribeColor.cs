using System.Globalization;

namespace Sunmeat.Scribe;

/// <summary>An immutable 32-bit sRGB color with straight alpha.</summary>
public readonly record struct ScribeColor(byte A, byte R, byte G, byte B)
{
    /// <summary>Creates an opaque color from red, green and blue components.</summary>
    public static ScribeColor FromRgb(byte r, byte g, byte b) => new(255, r, g, b);

    /// <summary>Creates a color from alpha, red, green and blue components.</summary>
    public static ScribeColor FromArgb(byte a, byte r, byte g, byte b) => new(a, r, g, b);

    /// <summary>Parses a hexadecimal color in #RGB, #RRGGBB or #AARRGGBB form.</summary>
    public static ScribeColor Parse(string value)
    {
        if (!TryParse(value, out var color))
        {
            throw new FormatException($"'{value}' is not a valid hexadecimal color. Use #RGB, #RRGGBB or #AARRGGBB.");
        }

        return color;
    }

    /// <summary>Attempts to parse a hexadecimal color.</summary>
    public static bool TryParse(string? value, out ScribeColor color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var hex = value.Trim();
        if (hex.StartsWith('#'))
        {
            hex = hex[1..];
        }

        if (hex.Length == 3 && IsHex(hex))
        {
            var r = (byte)(Convert.ToInt32($"{hex[0]}{hex[0]}", 16));
            var g = (byte)(Convert.ToInt32($"{hex[1]}{hex[1]}", 16));
            var b = (byte)(Convert.ToInt32($"{hex[2]}{hex[2]}", 16));
            color = new ScribeColor(255, r, g, b);
            return true;
        }

        if (hex.Length is 6 or 8 && IsHex(hex))
        {
            var number = uint.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            color = hex.Length == 6
                ? new ScribeColor(255, (byte)(number >> 16), (byte)(number >> 8), (byte)number)
                : new ScribeColor((byte)(number >> 24), (byte)(number >> 16), (byte)(number >> 8), (byte)number);
            return true;
        }

        return false;
    }

    /// <summary>Creates a copy of the color with a different alpha component.</summary>
    public ScribeColor WithAlpha(byte alpha) => this with { A = alpha };

    /// <summary>Creates an opaque copy.</summary>
    public ScribeColor Opaque() => WithAlpha(255);

    /// <summary>Returns an upper-case #RRGGBB value, or #AARRGGBB when alpha is not 255.</summary>
    public string ToHex() => A == 255
        ? $"#{R:X2}{G:X2}{B:X2}"
        : $"#{A:X2}{R:X2}{G:X2}{B:X2}";

    /// <summary>Returns a CSS color value.</summary>
    public string ToCss() => A == 255
        ? ToHex()
        : FormattableString.Invariant($"rgba({R}, {G}, {B}, {A / 255d:0.###})");

    /// <summary>Returns WCAG relative luminance for this color.</summary>
    public double GetRelativeLuminance()
    {
        static double Channel(byte value)
        {
            var s = value / 255d;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(R)) + (0.7152 * Channel(G)) + (0.0722 * Channel(B));
    }

    /// <summary>Returns the WCAG contrast ratio between two opaque colors.</summary>
    public static double GetContrastRatio(ScribeColor first, ScribeColor second)
    {
        var l1 = first.GetRelativeLuminance();
        var l2 = second.GetRelativeLuminance();
        var lighter = Math.Max(l1, l2);
        var darker = Math.Min(l1, l2);
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static bool IsHex(string value) => value.All(Uri.IsHexDigit);
}
