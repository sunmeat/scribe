using System.Globalization;
using System.Net;
using System.Text;

namespace Sunmeat.Scribe;

/// <summary>Vector SVG and raster PNG chart rendering.</summary>
public static class ScribeCharts
{
    /// <summary>Renders a chart as a standalone, self-contained SVG document.</summary>
    public static string RenderSvg(ScribeChartDefinition chart)
    {
        var scene = ChartGeometry.Build(chart);
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {F(scene.Width)} {F(scene.Height)}\" width=\"{F(scene.Width)}\" height=\"{F(scene.Height)}\" role=\"img\" aria-label=\"{(string.IsNullOrEmpty(chart.Title) ? "Chart" : E(chart.Title))}\">");
        builder.Append("<title>").Append(E(string.IsNullOrEmpty(chart.Title) ? "Chart" : chart.Title)).Append("</title>");
        if (!string.IsNullOrEmpty(chart.Subtitle))
        {
            builder.Append("<desc>").Append(E(chart.Subtitle)).Append("</desc>");
        }

        builder.Append("<g font-family=\"Arial, Helvetica, sans-serif\">");
        foreach (var primitive in scene.Primitives)
        {
            switch (primitive)
            {
                case ChartRect rect:
                    builder.Append(CultureInfo.InvariantCulture, $"<rect x=\"{F(rect.X)}\" y=\"{F(rect.Y)}\" width=\"{F(rect.Width)}\" height=\"{F(rect.Height)}\" rx=\"{F(rect.Radius)}\" fill=\"{rect.Fill}\">");
                    AppendTooltip(builder, rect.Tooltip);
                    builder.Append("</rect>");
                    break;
                case ChartLine line:
                    builder.Append(CultureInfo.InvariantCulture, $"<line x1=\"{F(line.X1)}\" y1=\"{F(line.Y1)}\" x2=\"{F(line.X2)}\" y2=\"{F(line.Y2)}\" stroke=\"{line.Stroke}\" stroke-width=\"{F(line.Width)}\"/>");
                    break;
                case ChartPolyline polyline:
                    builder.Append("<polyline points=\"");
                    foreach (var (x, y) in polyline.Points)
                    {
                        builder.Append(CultureInfo.InvariantCulture, $"{F(x)},{F(y)} ");
                    }

                    builder.Append(CultureInfo.InvariantCulture, $"\" fill=\"{polyline.Fill ?? "none"}\" stroke=\"{polyline.Stroke}\" stroke-width=\"{F(polyline.Width)}\" stroke-linejoin=\"round\" stroke-linecap=\"round\">");
                    AppendTooltip(builder, polyline.Tooltip);
                    builder.Append("</polyline>");
                    break;
                case ChartCircle circle:
                    builder.Append(CultureInfo.InvariantCulture, $"<circle cx=\"{F(circle.X)}\" cy=\"{F(circle.Y)}\" r=\"{F(circle.Radius)}\" fill=\"{circle.Fill}\"");
                    if (circle.Stroke is not null && circle.StrokeWidth > 0)
                    {
                        builder.Append(CultureInfo.InvariantCulture, $" stroke=\"{circle.Stroke}\" stroke-width=\"{F(circle.StrokeWidth)}\"");
                    }

                    builder.Append('>');
                    AppendTooltip(builder, circle.Tooltip);
                    builder.Append("</circle>");
                    break;
                case ChartText text:
                    builder.Append(CultureInfo.InvariantCulture, $"<text x=\"{F(text.X)}\" y=\"{F(text.Y)}\" font-size=\"{F(text.Size)}\" fill=\"{text.Fill}\"");
                    if (text.Anchor != "start")
                    {
                        builder.Append(CultureInfo.InvariantCulture, $" text-anchor=\"{text.Anchor}\"");
                    }

                    if (text.Bold)
                    {
                        builder.Append(" font-weight=\"700\"");
                    }

                    builder.Append('>').Append(E(text.Value)).Append("</text>");
                    break;
            }
        }

        builder.Append("</g></svg>");
        return builder.ToString();
    }

    /// <summary>Renders a chart as a standalone SVG string.</summary>
    public static string RenderSvg(ChartBuilder chart) => RenderSvg(chart.Build());

    /// <summary>Renders a chart as a PNG image. Scale 2.0 produces crisp output for print.</summary>
    public static byte[] RenderPng(ScribeChartDefinition chart, double scale = 2.0)
        => ChartPngRenderer.Render(chart, scale);

    /// <summary>Renders a chart builder as PNG.</summary>
    public static byte[] RenderPng(ChartBuilder chart, double scale = 2.0) => RenderPng(chart.Build(), scale);

    /// <summary>Writes a chart SVG to a file.</summary>
    public static void SaveSvg(ScribeChartDefinition chart, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        File.WriteAllText(path, RenderSvg(chart), new UTF8Encoding(false));
    }

    /// <summary>Writes a chart PNG to a file.</summary>
    public static void SavePng(ScribeChartDefinition chart, string path, double scale = 2.0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        File.WriteAllBytes(path, RenderPng(chart, scale));
    }

    private static string F(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string E(string value) => WebUtility.HtmlEncode(value);

    private static void AppendTooltip(StringBuilder builder, string? tooltip)
    {
        if (!string.IsNullOrEmpty(tooltip))
        {
            builder.Append("<title>").Append(E(tooltip)).Append("</title>");
        }
    }
}
