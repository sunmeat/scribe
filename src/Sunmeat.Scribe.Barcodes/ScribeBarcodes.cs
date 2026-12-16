using System.Text;
using SkiaSharp;
using ZXing;
using ZXing.Common;
using ZXing.QrCode.Internal;

namespace Sunmeat.Scribe;

/// <summary>Encoded matrix with crisp SVG and PNG rendering.</summary>
public sealed class ScribeBarcodeImage
{
    internal ScribeBarcodeImage(BitMatrix matrix, ScribeColor foreground, ScribeColor background)
    {
        Matrix = matrix;
        Foreground = foreground;
        Background = background;
    }

    internal BitMatrix Matrix { get; }

    public int WidthModules => Matrix.Width;

    public int HeightModules => Matrix.Height;

    public ScribeColor Foreground { get; }

    public ScribeColor Background { get; }

    /// <summary>Renders a standalone SVG document with one crisp path per dark module.</summary>
    public string ToSvg()
    {
        var builder = new StringBuilder();
        builder.Append(CultureInfoInvariant(), $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {Matrix.Width} {Matrix.Height}\" width=\"{Matrix.Width}\" height=\"{Matrix.Height}\" shape-rendering=\"crispEdges\" role=\"img\" aria-label=\"Barcode\">");
        builder.Append(CultureInfoInvariant(), $"<rect width=\"{Matrix.Width}\" height=\"{Matrix.Height}\" fill=\"{Background.ToHex()}\"/>");
        builder.Append(CultureInfoInvariant(), $"<path fill=\"{Foreground.ToHex()}\" d=\"");
        for (var y = 0; y < Matrix.Height; y++)
        {
            var x = 0;
            while (x < Matrix.Width)
            {
                if (!Matrix[x, y])
                {
                    x++;
                    continue;
                }

                var run = 1;
                while (x + run < Matrix.Width && Matrix[x + run, y])
                {
                    run++;
                }

                builder.Append(CultureInfoInvariant(), $"M{x} {y}h{run}v1h-{run}z");
                x += run;
            }
        }

        builder.Append("\"/></svg>");
        return builder.ToString();
    }

    /// <summary>Renders a nearest-neighbour PNG so barcode edges stay crisp.</summary>
    public byte[] ToPng(int pixelsPerModule = 4)
    {
        if (pixelsPerModule is < 1 or > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(pixelsPerModule), "Pixels per module must be between 1 and 64.");
        }

        var width = checked(Matrix.Width * pixelsPerModule);
        var height = checked(Matrix.Height * pixelsPerModule);
        if (width > 20000 || height > 20000)
        {
            throw new ScribeValidationException("Barcode pixel dimensions exceed the 20000 px safety limit.");
        }

        using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        var foreground = new SKColor(Foreground.R, Foreground.G, Foreground.B, 255);
        var background = new SKColor(Background.R, Background.G, Background.B, 255);
        for (var y = 0; y < Matrix.Height; y++)
        {
            for (var x = 0; x < Matrix.Width; x++)
            {
                var color = Matrix[x, y] ? foreground : background;
                for (var dy = 0; dy < pixelsPerModule; dy++)
                {
                    for (var dx = 0; dx < pixelsPerModule; dx++)
                    {
                        bitmap.SetPixel((x * pixelsPerModule) + dx, (y * pixelsPerModule) + dy, color);
                    }
                }
            }
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    private static System.Globalization.CultureInfo CultureInfoInvariant() => System.Globalization.CultureInfo.InvariantCulture;
}

/// <summary>Generates QR codes and linear barcodes. Does not execute or validate external URLs.</summary>
public static class ScribeBarcodes
{
    /// <summary>Encodes QR data with error correction level M and the standard four-module quiet zone.</summary>
    public static ScribeBarcodeImage GenerateQr(string data, ScribeColor? foreground = null, ScribeColor? background = null)
    {
        if (string.IsNullOrEmpty(data))
        {
            throw new ScribeValidationException("QR code data cannot be empty.");
        }

        if (Encoding.UTF8.GetByteCount(data) > 2953)
        {
            throw new ScribeValidationException("QR code data exceeds the maximum capacity supported by this generator.");
        }

        var hints = new Dictionary<EncodeHintType, object>
        {
            [EncodeHintType.CHARACTER_SET] = "UTF-8",
            [EncodeHintType.ERROR_CORRECTION] = ErrorCorrectionLevel.M,
            [EncodeHintType.MARGIN] = 4,
        };
        var matrix = Encode(data, BarcodeFormat.QR_CODE, 0, 0, hints);
        return new ScribeBarcodeImage(matrix, foreground ?? ScribeColor.FromRgb(0, 0, 0), background ?? ScribeColor.FromRgb(255, 255, 255));
    }

    /// <summary>Creates an image block containing a QR code PNG sized to the requested point size.</summary>
    public static ScribeImage CreateQrImage(ScribeQrCode qr)
    {
        ArgumentNullException.ThrowIfNull(qr);
        var image = GenerateQr(qr.Data, qr.Color, qr.BackgroundColor);
        var pixelsPerModule = Math.Max(1, (int)Math.Ceiling((qr.Size / image.WidthModules) * 2));
        return new ScribeImage(image.ToPng(pixelsPerModule), "image/png") { Width = qr.Size, Height = qr.Size, AltText = "QR code" };
    }

    /// <summary>Encodes supported linear barcode data with validation including check digits where ZXing requires them.</summary>
    public static ScribeBarcodeImage GenerateBarcode(ScribeBarcode barcode)
    {
        ArgumentNullException.ThrowIfNull(barcode);
        var data = barcode.Data;
        var format = barcode.Format switch
        {
            ScribeBarcodeFormat.Code128 => BarcodeFormat.CODE_128,
            ScribeBarcodeFormat.Code39 => BarcodeFormat.CODE_39,
            ScribeBarcodeFormat.Ean13 => BarcodeFormat.EAN_13,
            ScribeBarcodeFormat.Ean8 => BarcodeFormat.EAN_8,
            ScribeBarcodeFormat.UpcA => BarcodeFormat.UPC_A,
            _ => throw new ScribeValidationException($"Unsupported barcode format {barcode.Format}."),
        };
        if (barcode.Format == ScribeBarcodeFormat.Code128 && data.Any(ch => ch is < ' ' or > '~'))
        {
            throw new ScribeValidationException("Code 128 data must contain printable ASCII characters only.");
        }

        if (barcode.Format is ScribeBarcodeFormat.Ean13 or ScribeBarcodeFormat.Ean8 or ScribeBarcodeFormat.UpcA &&
            data.Length > 0 && !data.All(char.IsAsciiDigit))
        {
            throw new ScribeValidationException($"{barcode.Format} data must contain digits only.");
        }

        var hints = new Dictionary<EncodeHintType, object>
        {
            [EncodeHintType.CHARACTER_SET] = "UTF-8",
            [EncodeHintType.MARGIN] = 4,
        };
        var matrix = Encode(data, format, 0, 64, hints);
        return new ScribeBarcodeImage(matrix, ScribeColor.FromRgb(0, 0, 0), ScribeColor.FromRgb(255, 255, 255));
    }

    private static BitMatrix Encode(string data, BarcodeFormat format, int width, int height, Dictionary<EncodeHintType, object> hints)
    {
        try
        {
            var writer = new MultiFormatWriter();
            var matrix = writer.encode(data, format, width, height, hints);
            return matrix ?? throw new ScribeValidationException($"The supplied value is not valid for {format}.");
        }
        catch (WriterException ex)
        {
            throw new ScribeValidationException($"Barcode value is invalid for {format}: {ex.Message}", ex);
        }
    }
}
