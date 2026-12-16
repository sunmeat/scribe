using System.Buffers.Binary;

namespace Sunmeat.Scribe;

/// <summary>Loads local raster images with byte and pixel limits. Never downloads remote resources.</summary>
public static class ScribeImageLoader
{
    /// <summary>Reads an image file from disk after checking its size against limits.</summary>
    public static ScribeImage FromFile(string path, ScribeLimits? limits = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        limits ??= ScribeLimits.Default;
        var info = new FileInfo(path);
        if (!info.Exists)
        {
            throw new FileNotFoundException($"Image file was not found: {path}", path);
        }

        if (info.Length > limits.MaxImageBytes)
        {
            throw new ScribeValidationException($"The image file exceeds the limit of {limits.MaxImageBytes} bytes.");
        }

        var data = File.ReadAllBytes(path);
        return FromBytes(data, limits);
    }

    /// <summary>Reads a bounded local image stream.</summary>
    public static ScribeImage FromStream(Stream stream, ScribeLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        limits ??= ScribeLimits.Default;
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
        {
            if (buffer.Length + read > limits.MaxImageBytes)
            {
                throw new ScribeValidationException($"The image stream exceeds the limit of {limits.MaxImageBytes} bytes.");
            }

            buffer.Write(chunk, 0, read);
        }

        return FromBytes(buffer.ToArray(), limits);
    }

    /// <summary>Wraps already loaded bytes after sniffing the media type and inspecting dimensions.</summary>
    public static ScribeImage FromBytes(byte[] data, ScribeLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        limits ??= ScribeLimits.Default;
        if (data.Length == 0)
        {
            throw new ScribeValidationException("Image data is empty.");
        }

        if (data.Length > limits.MaxImageBytes)
        {
            throw new ScribeValidationException($"Image data exceeds the limit of {limits.MaxImageBytes} bytes.");
        }

        var (mediaType, width, height) = Sniff(data);
        if ((double)width * height > limits.MaxDecodedImagePixels ||
            width > limits.MaxImageWidth || height > limits.MaxImageHeight)
        {
            throw new ScribeValidationException(
                $"Image dimensions {width}×{height} exceed the configured limits.");
        }

        return new ScribeImage(data, mediaType);
    }

    /// <summary>Returns the detected raster media type and intrinsic pixel size.</summary>
    public static (string MediaType, int Width, int Height) Sniff(ReadOnlySpan<byte> data)
    {
        if (data.Length >= 24 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
        {
            return ("image/png", BinaryPrimitives.ReadInt32BigEndian(data[16..20]), BinaryPrimitives.ReadInt32BigEndian(data[20..24]));
        }

        if (data.Length >= 10 && data[0] == 'G' && data[1] == 'I' && data[2] == 'F')
        {
            return ("image/gif", BinaryPrimitives.ReadUInt16LittleEndian(data[6..8]), BinaryPrimitives.ReadUInt16LittleEndian(data[8..10]));
        }

        if (data.Length >= 26 && data[0] == (byte)'B' && data[1] == (byte)'M')
        {
            var width = Math.Abs(BinaryPrimitives.ReadInt32LittleEndian(data[18..22]));
            var height = Math.Abs(BinaryPrimitives.ReadInt32LittleEndian(data[22..26]));
            return ("image/bmp", width, height);
        }

        if (data.Length >= 4 && data[0] == 0xFF && data[1] == 0xD8)
        {
            var offset = 2;
            while (offset + 9 <= data.Length)
            {
                if (data[offset] != 0xFF)
                {
                    break;
                }

                var marker = data[offset + 1];
                if (marker is 0xD8 or 0x01 || marker is >= 0xD0 and <= 0xD7)
                {
                    offset += 2;
                    continue;
                }

                if (offset + 4 > data.Length)
                {
                    break;
                }

                var length = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 2)..(offset + 4)]);
                if (length < 2)
                {
                    break;
                }

                var isStartOfFrame = marker is 0xC0 or 0xC1 or 0xC2 or 0xC3 or 0xC5 or 0xC6 or 0xC7 or 0xC9 or 0xCA or 0xCB or 0xCD or 0xCE or 0xCF;
                if (isStartOfFrame && offset + 8 < data.Length)
                {
                    var height = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 5)..(offset + 7)]);
                    var width = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 7)..(offset + 9)]);
                    return ("image/jpeg", width, height);
                }

                offset += 2 + length;
            }

            throw new ScribeValidationException("The JPEG image has no readable frame header.");
        }

        if (data.Length >= 12 && data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F' &&
            data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P')
        {
            if (data.Length >= 30 && data[12] == 'V' && data[13] == 'P' && data[14] == '8' && data[15] == 'X')
            {
                var width = 1 + (data[24] | (data[25] << 8) | (data[26] << 16));
                var height = 1 + (data[27] | (data[28] << 8) | (data[29] << 16));
                return ("image/webp", width, height);
            }

            throw new ScribeValidationException("Only extended WebP images (VP8X) are accepted for dimension checks.");
        }

        if ((data.Length >= 5 && data[..5].SequenceEqual("<?xml"u8)) ||
            (data.Length >= 4 && data[..4].SequenceEqual("<svg"u8)) ||
            (data.Length >= 5 && data[..5].SequenceEqual("<svg "u8)))
        {
            throw new ScribeValidationException("SVG images are not supported as embedded image blocks in this release.");
        }

        throw new ScribeValidationException("Unsupported or unrecognized image format. Supported raster formats: PNG, JPEG, GIF (first frame), BMP, and extended WebP for inspection.");
    }
}
