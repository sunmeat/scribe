using System.Globalization;
using SkiaSharp;

namespace Sunmeat.Scribe;

internal static class ChartPngRenderer
{
    internal static byte[] Render(ScribeChartDefinition chart, double scale)
    {
        if (!double.IsFinite(scale) || scale is < 0.5 or > 8)
        {
            throw new ScribeValidationException("Chart raster scale must be between 0.5 and 8.");
        }

        var scene = ChartGeometry.Build(chart);
        var pixelWidth = Math.Max(1, (int)Math.Ceiling(scene.Width * scale));
        var pixelHeight = Math.Max(1, (int)Math.Ceiling(scene.Height * scale));
        var info = new SKImageInfo(pixelWidth, pixelHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info) ?? throw new ScribeRenderException("Unable to allocate a Skia surface for chart rendering.");
        var canvas = surface.Canvas;
        canvas.Clear(Parse(chart.Theme.BackgroundColor.ToHex()));
        canvas.Scale((float)scale);
        using var fillPaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        using var strokePaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke };
        var regular = SKTypeface.FromFamilyName("Arial") ?? SKTypeface.Default;
        var bold = SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold) ?? regular;
        foreach (var primitive in scene.Primitives)
        {
            switch (primitive)
            {
                case ChartRect rect:
                    fillPaint.Color = Parse(rect.Fill);
                    var skRect = new SKRect((float)rect.X, (float)rect.Y, (float)(rect.X + rect.Width), (float)(rect.Y + rect.Height));
                    if (rect.Radius > 0)
                    {
                        canvas.DrawRoundRect(skRect, (float)rect.Radius, (float)rect.Radius, fillPaint);
                    }
                    else
                    {
                        canvas.DrawRect(skRect, fillPaint);
                    }

                    break;
                case ChartLine line:
                    strokePaint.Color = Parse(line.Stroke);
                    strokePaint.StrokeWidth = (float)line.Width;
                    canvas.DrawLine((float)line.X1, (float)line.Y1, (float)line.X2, (float)line.Y2, strokePaint);
                    break;
                case ChartPolyline polyline:
                    if (polyline.Points.Count < 2)
                    {
                        break;
                    }

                    using (var path = new SKPath())
                    {
                        path.MoveTo((float)polyline.Points[0].X, (float)polyline.Points[0].Y);
                        for (var i = 1; i < polyline.Points.Count; i++)
                        {
                            path.LineTo((float)polyline.Points[i].X, (float)polyline.Points[i].Y);
                        }

                        if (polyline.Closed)
                        {
                            path.Close();
                        }

                        if (!string.IsNullOrEmpty(polyline.Fill) && polyline.Fill != "none" && polyline.Fill != "transparent")
                        {
                            fillPaint.Color = Parse(polyline.Fill);
                            canvas.DrawPath(path, fillPaint);
                        }

                        if (polyline.Width > 0 && polyline.Stroke != "transparent" && !string.IsNullOrEmpty(polyline.Stroke))
                        {
                            strokePaint.Color = Parse(polyline.Stroke);
                            strokePaint.StrokeWidth = (float)polyline.Width;
                            strokePaint.StrokeJoin = SKStrokeJoin.Round;
                            strokePaint.StrokeCap = SKStrokeCap.Round;
                            canvas.DrawPath(path, strokePaint);
                        }
                    }

                    break;
                case ChartCircle circle:
                    fillPaint.Color = Parse(circle.Fill);
                    canvas.DrawCircle((float)circle.X, (float)circle.Y, (float)circle.Radius, fillPaint);
                    if (circle.Stroke is not null && circle.StrokeWidth > 0)
                    {
                        strokePaint.Color = Parse(circle.Stroke);
                        strokePaint.StrokeWidth = (float)circle.StrokeWidth;
                        canvas.DrawCircle((float)circle.X, (float)circle.Y, (float)circle.Radius, strokePaint);
                    }

                    break;
                case ChartText text:
                    using (var font = new SKFont(text.Bold ? bold : regular, (float)text.Size) { Edging = SKFontEdging.Antialias })
                    using (var paint = new SKPaint { Color = Parse(text.Fill), IsAntialias = true })
                    {
                        var x = (float)text.X;
                        if (text.Anchor != "start")
                        {
                            var measured = font.MeasureText(text.Value);
                            x -= text.Anchor == "middle" ? measured / 2 : measured;
                        }

                        canvas.DrawText(text.Value, x, (float)text.Y, font, paint);
                    }

                    break;
            }
        }

        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    private static SKColor Parse(string hex)
    {
        if (hex == "transparent")
        {
            return SKColors.Transparent;
        }

        if (hex.Length == 9 && hex[0] == '#')
        {
            var r = byte.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var g = byte.Parse(hex.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var b = byte.Parse(hex.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var a = byte.Parse(hex.AsSpan(7, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new SKColor(r, g, b, a);
        }

        return SKColor.Parse(hex);
    }
}
