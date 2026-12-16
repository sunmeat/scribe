using System.Globalization;

namespace Sunmeat.Scribe;

internal abstract record ChartPrimitive;

internal sealed record ChartRect(double X, double Y, double Width, double Height, string Fill, double Radius = 0, string? Tooltip = null) : ChartPrimitive;

internal sealed record ChartLine(double X1, double Y1, double X2, double Y2, string Stroke, double Width = 1) : ChartPrimitive;

internal sealed record ChartPolyline(IReadOnlyList<(double X, double Y)> Points, string? Fill, string Stroke, double Width, bool Closed, string? Tooltip = null) : ChartPrimitive;

internal sealed record ChartCircle(double X, double Y, double Radius, string Fill, string? Stroke = null, double StrokeWidth = 0, string? Tooltip = null) : ChartPrimitive;

internal sealed record ChartText(double X, double Y, string Value, double Size, string Fill, string Anchor = "start", bool Bold = false) : ChartPrimitive;

internal sealed record ChartScene(double Width, double Height, IReadOnlyList<ChartPrimitive> Primitives);

internal static class ChartGeometry
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    internal static ChartScene Build(ScribeChartDefinition chart)
    {
        ArgumentNullException.ThrowIfNull(chart);
        var primitives = new List<ChartPrimitive>();
        var theme = chart.Theme;
        primitives.Add(new ChartRect(0, 0, chart.Width, chart.Height, theme.BackgroundColor.ToHex()));
        var top = 10.0;
        if (!string.IsNullOrEmpty(chart.Title))
        {
            primitives.Add(new ChartText(14, 22, chart.Title, 14, theme.TextColor.ToHex(), Bold: true));
            top = 32;
        }

        if (!string.IsNullOrWhiteSpace(chart.Subtitle))
        {
            primitives.Add(new ChartText(14, top + 10, chart.Subtitle!, 10, theme.AxisColor.ToHex()));
            top += 16;
        }

        var firstKind = chart.Series[0].Kind;
        if (firstKind is ScribeChartKind.Pie or ScribeChartKind.Doughnut)
        {
            BuildPie(chart, primitives, top);
        }
        else if (chart.Horizontal && firstKind == ScribeChartKind.Bar)
        {
            BuildHorizontalBars(chart, primitives, top);
        }
        else if (firstKind == ScribeChartKind.Scatter)
        {
            BuildScatter(chart, primitives, top);
        }
        else
        {
            BuildCartesian(chart, primitives, top);
        }

        return new ChartScene(chart.Width, chart.Height, primitives);
    }

    private static void BuildPie(ScribeChartDefinition chart, List<ChartPrimitive> primitives, double top)
    {
        var theme = chart.Theme;
        var series = chart.Series[0];
        var sum = series.Values.Where(value => value.HasValue && value.Value > 0).Sum(value => value!.Value);
        if (sum <= 0)
        {
            AddNoData(chart, primitives, top);
            return;
        }

        var legendWidth = Math.Min(190, chart.Width * 0.4);
        var areaLeft = 16.0;
        var areaRight = chart.Width - legendWidth - 4;
        var areaTop = top + 6;
        var areaBottom = chart.Height - 14;
        var cx = (areaLeft + areaRight) / 2;
        var cy = (areaTop + areaBottom) / 2;
        var radius = Math.Max(20, Math.Min(areaRight - areaLeft, areaBottom - areaTop) / 2 - 6);
        var inner = series.Kind == ScribeChartKind.Doughnut ? radius * 0.56 : 0;
        var angle = -90.0;
        var count = series.Categories.Count;
        for (var i = 0; i < count; i++)
        {
            var value = series.Values[i];
            if (!value.HasValue || value.Value <= 0)
            {
                continue;
            }

            var sweep = value.Value / sum * 360;
            var color = theme.Palette[i % theme.Palette.Count].ToHex();
            var steps = Math.Max(2, (int)Math.Ceiling(sweep / 3));
            var points = new List<(double X, double Y)>();
            for (var step = 0; step <= steps; step++)
            {
                var a = (angle + sweep * step / steps) * Math.PI / 180;
                points.Add((cx + radius * Math.Cos(a), cy + radius * Math.Sin(a)));
            }

            if (inner > 0)
            {
                for (var step = steps; step >= 0; step--)
                {
                    var a = (angle + sweep * step / steps) * Math.PI / 180;
                    points.Add((cx + inner * Math.Cos(a), cy + inner * Math.Sin(a)));
                }
            }
            else
            {
                points.Add((cx, cy));
            }

            var percentage = value.Value / sum * 100;
            var tooltip = $"{series.Categories[i]}: {value.Value.ToString("0.##", Inv)} ({percentage.ToString("0.#", Inv)}%)";
            primitives.Add(new ChartPolyline(points, color, color, 0.8, true, tooltip));

            if (sweep >= 18 && radius >= 42)
            {
                var mid = (angle + sweep / 2) * Math.PI / 180;
                var labelRadius = inner > 0 ? (radius + inner) / 2 : radius * 0.64;
                var textColor = ScribeColor.Parse(color).GetRelativeLuminance() < 0.48 ? "#FFFFFF" : "#111827";
                var label = chart.ShowValues ? $"{percentage.ToString("0.#", Inv)}%" : $"{percentage.ToString("0", Inv)}%";
                primitives.Add(new ChartText(cx + labelRadius * Math.Cos(mid), cy + labelRadius * Math.Sin(mid) + 3.5, label, 9.5, textColor, "middle", true));
            }

            angle += sweep;
        }

        DrawPieLegend(chart, series, sum, primitives, chart.Width - legendWidth + 4, top + 12, legendWidth);
    }

    private static void DrawPieLegend(ScribeChartDefinition chart, ScribeChartSeries series, double sum, List<ChartPrimitive> primitives, double x, double y, double width)
    {
        var theme = chart.Theme;
        for (var i = 0; i < series.Categories.Count && y < chart.Height - 10; i++)
        {
            var value = series.Values[i] ?? 0;
            primitives.Add(new ChartRect(x, y - 8, 9, 9, theme.Palette[i % theme.Palette.Count].ToHex(), 2));
            var label = series.Categories[i];
            var percentage = sum > 0 ? value / sum * 100 : 0;
            var text = chart.ShowValues ? $"{label}  {value.ToString("0.##", Inv)} ({percentage.ToString("0.#", Inv)}%)" : $"{label}  {percentage.ToString("0.#", Inv)}%";
            if (text.Length > 34)
            {
                text = text[..33] + "…";
            }

            primitives.Add(new ChartText(x + 14, y, text, 9, theme.TextColor.ToHex()));
            y += 16;
        }
    }

    private static void BuildCartesian(ScribeChartDefinition chart, List<ChartPrimitive> primitives, double top)
    {
        var theme = chart.Theme;
        var categories = chart.Series[0].Categories;
        var count = categories.Count;
        var allValues = chart.Series.SelectMany(series => series.Values).Where(value => value.HasValue).Select(value => value!.Value).ToArray();
        if (count == 0 || allValues.Length == 0)
        {
            AddNoData(chart, primitives, top);
            return;
        }

        var legend = chart.ShowLegend || chart.Series.Count > 1;
        var plotLeft = 48.0;
        var plotRight = chart.Width - 14;
        var plotTop = top + 6;
        var plotBottom = chart.Height - (legend ? 26 : 8) - 22;
        var plotWidth = plotRight - plotLeft;
        var plotHeight = plotBottom - plotTop;
        if (plotWidth < 60 || plotHeight < 40)
        {
            AddNoData(chart, primitives, top);
            return;
        }

        var rawMin = Math.Min(0, allValues.Min());
        var rawMax = Math.Max(0, allValues.Max());
        if (rawMax == rawMin)
        {
            rawMax = rawMin + 1;
        }

        var (min, max, step) = NiceRange(rawMin, rawMax);
        double Y(double value) => plotBottom - (value - min) / (max - min) * plotHeight;
        double X(int index) => plotLeft + ((index + 0.5) / count) * plotWidth;

        for (var tick = min; tick <= max + step * 0.001; tick += step)
        {
            var y = Y(tick);
            primitives.Add(new ChartLine(plotLeft, y, plotRight, y, theme.GridColor.ToHex(), 0.8));
            primitives.Add(new ChartText(plotLeft - 6, y + 3.2, FormatTick(tick, step), 9, theme.AxisColor.ToHex(), "end"));
        }

        var zeroInRange = min <= 0 && max >= 0;
        var baseline = zeroInRange ? Y(0) : (rawMin >= 0 ? Y(min) : Y(max));
        primitives.Add(new ChartLine(plotLeft, baseline, plotRight, baseline, theme.AxisColor.ToHex(), 1));

        var labelStep = Math.Max(1, (int)Math.Ceiling(count / Math.Max(1, plotWidth / 52)));
        for (var i = 0; i < count; i += labelStep)
        {
            var label = categories[i];
            if (label.Length > 14)
            {
                label = label[..13] + "…";
            }

            primitives.Add(new ChartText(X(i), plotBottom + 14, label, 9, theme.AxisColor.ToHex(), "middle"));
        }

        var barSeries = chart.Series.Select((series, index) => (series, index)).Where(item => item.series.Kind == ScribeChartKind.Bar).ToArray();
        var band = plotWidth / count;
        var groupWidth = band * 0.76;
        var barWidth = barSeries.Length == 0 ? 0 : groupWidth / barSeries.Length;
        if (barSeries.Length > 0)
        {
            var cumulativePositive = new double[count];
            var cumulativeNegative = new double[count];
            foreach (var (series, seriesIndex) in barSeries)
            {
                var color = theme.Palette[seriesIndex % theme.Palette.Count].ToHex();
                var position = Array.IndexOf(barSeries, (series, seriesIndex));
                for (var i = 0; i < count && i < series.Values.Count; i++)
                {
                    var value = series.Values[i];
                    if (!value.HasValue)
                    {
                        continue;
                    }

                    double from;
                    double to;
                    if (chart.Stacked)
                    {
                        if (value.Value >= 0)
                        {
                            from = cumulativePositive[i];
                            to = from + value.Value;
                            cumulativePositive[i] = to;
                        }
                        else
                        {
                            from = cumulativeNegative[i];
                            to = from + value.Value;
                            cumulativeNegative[i] = to;
                        }
                    }
                    else
                    {
                        from = 0;
                        to = value.Value;
                    }

                    var x = plotLeft + i * band + (band - groupWidth) / 2 + (chart.Stacked ? 0 : position * barWidth) + (chart.Stacked ? 0 : 0);
                    var width = chart.Stacked ? groupWidth : barWidth;
                    var yTop = Y(Math.Max(from, to));
                    var yBottom = Y(Math.Min(from, to));
                    var tooltip = $"{(string.IsNullOrEmpty(series.Name) ? $"Series {seriesIndex + 1}" : series.Name)} · {categories[i]}: {value.Value.ToString("0.##", Inv)}";
                    primitives.Add(new ChartRect(x, yTop, Math.Max(1, width - 1.5), Math.Max(0.5, yBottom - yTop), color, 1.5, tooltip));
                    if (chart.ShowValues)
                    {
                        primitives.Add(new ChartText(x + (width - 1.5) / 2, yTop - 3, value.Value.ToString("0.##", Inv), 8, theme.TextColor.ToHex(), "middle"));
                    }
                }
            }
        }

        foreach (var (series, seriesIndex) in chart.Series.Select((series, index) => (series, index)))
        {
            if (series.Kind == ScribeChartKind.Scatter || series.Kind == ScribeChartKind.Pie || series.Kind == ScribeChartKind.Doughnut)
            {
                continue;
            }

            var color = theme.Palette[seriesIndex % theme.Palette.Count].ToHex();
            var points = new List<(double X, double Y)>();
            var tooltips = new List<string>();
            var cumulative = new double[count];

            void Flush()
            {
                if (points.Count == 0)
                {
                    return;
                }

                if (series.Kind == ScribeChartKind.Area)
                {
                    var polygon = new List<(double X, double Y)>(points);
                    var lastIndex = tooltips.Count - 1;
                    polygon.Add((points[^1].X, Y(0)));
                    polygon.Add((points[0].X, Y(0)));
                    primitives.Add(new ChartPolyline(polygon, color + "55", "transparent", 0, true));
                }

                if (series.Kind == ScribeChartKind.Line)
                {
                    primitives.Add(new ChartPolyline(points.ToList(), null, color, 2.1, false));
                }

                for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
                {
                    if (series.Kind == ScribeChartKind.Line || series.Kind == ScribeChartKind.Area)
                    {
                        primitives.Add(new ChartCircle(points[pointIndex].X, points[pointIndex].Y, 2.4, color, Tooltip: tooltips[pointIndex]));
                    }
                }

                points.Clear();
                tooltips.Clear();
            }

            for (var i = 0; i < count && i < series.Values.Count; i++)
            {
                var value = series.Values[i];
                if (!value.HasValue)
                {
                    Flush();
                    continue;
                }

                var actual = series.Kind == ScribeChartKind.Area && chart.Stacked ? cumulative[i] + value.Value : value.Value;
                if (series.Kind == ScribeChartKind.Area && chart.Stacked)
                {
                    var from = Y(cumulative[i]);
                    cumulative[i] = actual;
                    var x = X(i);
                    var topY = Y(actual);
                    var bottomY = Math.Min(from, Y(0));
                    if (i > 0)
                    {
                        // Individual stacked segments are drawn as rectangles to keep the geometry simple and accurate.
                    }

                    primitives.Add(new ChartRect(x - band * 0.36, topY, band * 0.72, Math.Max(0.5, from - topY), color, 0, $"{series.Name} · {categories[i]}: {value.Value.ToString("0.##", Inv)}"));
                }

                if (!(series.Kind == ScribeChartKind.Area && chart.Stacked))
                {
                    points.Add((X(i), Y(actual)));
                    tooltips.Add($"{series.Name} · {categories[i]}: {value.Value.ToString("0.##", Inv)}");
                }

                if (chart.ShowValues && (series.Kind == ScribeChartKind.Line || series.Kind == ScribeChartKind.Area) && !chart.Stacked)
                {
                    primitives.Add(new ChartText(X(i), Y(actual) - 5, value.Value.ToString("0.##", Inv), 8, theme.TextColor.ToHex(), "middle"));
                }
            }

            Flush();
        }

        if (legend)
        {
            DrawSeriesLegend(chart, primitives, 16, chart.Height - 9, chart.Width - 28);
        }
    }

    private static void BuildHorizontalBars(ScribeChartDefinition chart, List<ChartPrimitive> primitives, double top)
    {
        var theme = chart.Theme;
        var categories = chart.Series[0].Categories;
        var count = categories.Count;
        var allValues = chart.Series.SelectMany(series => series.Values).Where(value => value.HasValue).Select(value => value!.Value).ToArray();
        if (count == 0 || allValues.Length == 0)
        {
            AddNoData(chart, primitives, top);
            return;
        }

        var legend = chart.ShowLegend || chart.Series.Count > 1;
        var plotLeft = Math.Min(130.0, Math.Max(74.0, chart.Width * 0.26));
        var plotRight = chart.Width - 18;
        var plotTop = top + 6;
        var plotBottom = chart.Height - (legend ? 26 : 10) - 18;
        var plotWidth = plotRight - plotLeft;
        var plotHeight = plotBottom - plotTop;
        if (plotWidth < 40 || plotHeight < 40)
        {
            AddNoData(chart, primitives, top);
            return;
        }

        var rawMin = Math.Min(0, allValues.Min());
        var rawMax = Math.Max(0, allValues.Max());
        if (rawMax == rawMin)
        {
            rawMax = rawMin + 1;
        }

        var (min, max, step) = NiceRange(rawMin, rawMax);
        double X(double value) => plotLeft + (value - min) / (max - min) * plotWidth;
        double Y(int index) => plotTop + ((index + 0.5) / count) * plotHeight;
        for (var tick = min; tick <= max + step * 0.001; tick += step)
        {
            var x = X(tick);
            primitives.Add(new ChartLine(x, plotTop, x, plotBottom, theme.GridColor.ToHex(), 0.8));
            primitives.Add(new ChartText(x, plotBottom + 14, FormatTick(tick, step), 9, theme.AxisColor.ToHex(), "middle"));
        }

        var band = plotHeight / count;
        var groupHeight = band * 0.76;
        var barHeight = groupHeight / chart.Series.Count;
        for (var i = 0; i < count; i++)
        {
            var label = categories[i];
            if (label.Length > 16)
            {
                label = label[..15] + "…";
            }

            primitives.Add(new ChartText(plotLeft - 7, Y(i) + 3, label, 9, theme.AxisColor.ToHex(), "end"));
        }

        for (var s = 0; s < chart.Series.Count; s++)
        {
            var series = chart.Series[s];
            var color = theme.Palette[s % theme.Palette.Count].ToHex();
            for (var i = 0; i < count && i < series.Values.Count; i++)
            {
                var value = series.Values[i];
                if (!value.HasValue)
                {
                    continue;
                }

                var x0 = X(Math.Min(0, value.Value));
                var x1 = X(Math.Max(0, value.Value));
                var y = plotTop + i * band + (band - groupHeight) / 2 + s * barHeight;
                primitives.Add(new ChartRect(x0, y, Math.Max(1, x1 - x0), Math.Max(1, barHeight - 1.8), color, 1.5, $"{series.Name} · {categories[i]}: {value.Value.ToString("0.##", Inv)}"));
                if (chart.ShowValues)
                {
                    primitives.Add(new ChartText(x1 + 4, y + barHeight / 2 + 3, value.Value.ToString("0.##", Inv), 8, theme.TextColor.ToHex()));
                }
            }
        }

        primitives.Add(new ChartLine(X(0), plotTop, X(0), plotBottom, theme.AxisColor.ToHex(), 1));
        if (legend)
        {
            DrawSeriesLegend(chart, primitives, 16, chart.Height - 9, chart.Width - 28);
        }
    }

    private static void BuildScatter(ScribeChartDefinition chart, List<ChartPrimitive> primitives, double top)
    {
        var theme = chart.Theme;
        var xs = chart.Series.SelectMany(series => series.XValues).Where(value => value.HasValue).Select(value => value!.Value).ToArray();
        var ys = chart.Series.SelectMany(series => series.YValues).Where(value => value.HasValue).Select(value => value!.Value).ToArray();
        if (xs.Length == 0 || ys.Length == 0)
        {
            AddNoData(chart, primitives, top);
            return;
        }

        var legend = chart.ShowLegend || chart.Series.Count > 1;
        var plotLeft = 50.0;
        var plotRight = chart.Width - 16;
        var plotTop = top + 6;
        var plotBottom = chart.Height - (legend ? 26 : 10) - 22;
        var plotWidth = plotRight - plotLeft;
        var plotHeight = plotBottom - plotTop;
        if (plotWidth < 40 || plotHeight < 40)
        {
            AddNoData(chart, primitives, top);
            return;
        }

        var (xMin, xMax, xStep) = NiceRange(xs.Min(), xs.Max() == xs.Min() ? xs.Min() + 1 : xs.Max(), includeZero: false);
        var (yMin, yMax, yStep) = NiceRange(ys.Min(), ys.Max() == ys.Min() ? ys.Min() + 1 : ys.Max(), includeZero: false);
        double X(double value) => plotLeft + (value - xMin) / (xMax - xMin) * plotWidth;
        double Y(double value) => plotBottom - (value - yMin) / (yMax - yMin) * plotHeight;
        for (var tick = yMin; tick <= yMax + yStep * 0.001; tick += yStep)
        {
            var y = Y(tick);
            primitives.Add(new ChartLine(plotLeft, y, plotRight, y, theme.GridColor.ToHex(), 0.8));
            primitives.Add(new ChartText(plotLeft - 6, y + 3, FormatTick(tick, yStep), 9, theme.AxisColor.ToHex(), "end"));
        }

        for (var tick = xMin; tick <= xMax + xStep * 0.001; tick += xStep)
        {
            var x = X(tick);
            primitives.Add(new ChartLine(x, plotTop, x, plotBottom, theme.GridColor.ToHex(), 0.8));
            primitives.Add(new ChartText(x, plotBottom + 14, FormatTick(tick, xStep), 9, theme.AxisColor.ToHex(), "middle"));
        }

        for (var s = 0; s < chart.Series.Count; s++)
        {
            var series = chart.Series[s];
            var color = theme.Palette[s % theme.Palette.Count].ToHex();
            var count = Math.Min(series.XValues.Count, series.YValues.Count);
            for (var i = 0; i < count; i++)
            {
                var xv = series.XValues[i];
                var yv = series.YValues[i];
                if (!xv.HasValue || !yv.HasValue)
                {
                    continue;
                }

                var cx = X(xv.Value);
                var cy = Y(yv.Value);
                primitives.Add(new ChartCircle(cx, cy, 3.4, color, theme.BackgroundColor.ToHex(), 0.8, $"{(string.IsNullOrEmpty(series.Name) ? $"Series {s + 1}" : series.Name)} · ({xv.Value.ToString("0.##", Inv)}, {yv.Value.ToString("0.##", Inv)})"));
            }
        }

        if (legend)
        {
            DrawSeriesLegend(chart, primitives, 16, chart.Height - 9, chart.Width - 28);
        }
    }

    private static void DrawSeriesLegend(ScribeChartDefinition chart, List<ChartPrimitive> primitives, double x, double y, double maxWidth)
    {
        var theme = chart.Theme;
        var cursorX = x;
        for (var i = 0; i < chart.Series.Count; i++)
        {
            var name = string.IsNullOrWhiteSpace(chart.Series[i].Name) ? $"Series {i + 1}" : chart.Series[i].Name;
            var width = 16 + name.Length * 5.6 + 14;
            if (cursorX + width > x + maxWidth)
            {
                break;
            }

            primitives.Add(new ChartRect(cursorX, y - 8, 9, 9, theme.Palette[i % theme.Palette.Count].ToHex(), 2));
            primitives.Add(new ChartText(cursorX + 13, y, name.Length > 28 ? name[..27] + "…" : name, 9, theme.TextColor.ToHex()));
            cursorX += width;
        }
    }

    private static void AddNoData(ScribeChartDefinition chart, List<ChartPrimitive> primitives, double top)
    {
        primitives.Add(new ChartText(chart.Width / 2, (chart.Height + top) / 2, "No data available", 11, chart.Theme.AxisColor.ToHex(), "middle"));
    }

    private static (double Min, double Max, double Step) NiceRange(double rawMin, double rawMax, bool includeZero = true)
    {
        if (includeZero)
        {
            rawMin = Math.Min(0, rawMin);
            rawMax = Math.Max(0, rawMax);
        }

        if (rawMax <= rawMin)
        {
            rawMax = rawMin + 1;
        }

        var range = rawMax - rawMin;
        var rough = range / 5.0;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        var residual = rough / magnitude;
        var nice = residual <= 1 ? 1 : residual <= 2 ? 2 : residual <= 2.5 ? 2.5 : residual <= 5 ? 5 : 10;
        var step = nice * magnitude;
        var min = Math.Floor(rawMin / step) * step;
        var max = Math.Ceiling(rawMax / step) * step;
        if (max <= min)
        {
            max = min + step;
        }

        return (min, max, step);
    }

    private static string FormatTick(double value, double step)
    {
        if (Math.Abs(value) < step * 0.0001)
        {
            value = 0;
        }

        var abs = Math.Abs(value);
        if (abs >= 1_000_000)
        {
            return (value / 1_000_000).ToString("0.##", Inv) + "M";
        }

        if (abs >= 10_000)
        {
            return (value / 1_000).ToString("0.##", Inv) + "k";
        }

        return step < 1 ? value.ToString("0.###", Inv) : value.ToString("0.##", Inv);
    }
}
