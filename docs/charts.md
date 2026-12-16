# Charts, barcodes and images

## Charts

Chart support is included in the single `Sunmeat.Scribe` package (internal module assembly `Sunmeat.Scribe.Charts`). It provides `ScribeCharts.RenderSvg(chart)`, `RenderPng(chart, scale)`, `SaveSvg` and `SavePng`, using a neutral `ScribeChartDefinition` built by `ChartBuilder`.

```csharp
var chart = Scribe.Chart()
    .Title("Monthly Revenue")
    .Bar(months, revenue)
    .Line(months, forecast)
    .ShowLegend()
    .ShowValues()
    .Theme(ChartTheme.Modern)
    .Build();
string svg = ScribeCharts.RenderSvg(chart);
byte[] png = ScribeCharts.RenderPng(chart, 2.0);
```

Implemented kinds: `Bar`/`Column` (vertical), `HorizontalBar`, grouped bars, stacked bars/areas via `.Stacked()`, `Line`, `Area`, `Pie`, `Doughnut`, `Scatter` (X/Y arrays), multiple series combination (bar/line/area/scatter), null gaps, negative values, nice-axis ticks, value labels, legend, category labels and `<title>` tooltips. Pie/doughnut values must be non-negative. `NaN`/`Infinity` are rejected. Empty charts or mismatched series lengths throw `ScribeValidationException`.

PDF, Word and PPTX render charts as raster PNG (PDF uses 2.25x scale; PowerPoint `Fallback` mode uses 2.0x). HTML embeds vector SVG directly. Excel charts are not implemented; XLSX renderer reports a chart block as unsupported/warning. Native editable charts in Excel/PowerPoint are not claimed. `Scribe.Charts` exports only SVG/PNG, not `.xlsx`/`.pptx` chart parts.

## QR codes

```csharp
document.QrCode("https://example.test/verify/123", size: 96);
var qr = ScribeBarcodes.GenerateQr("hello");   // ScribeBarcodeImage
string svg = qr.ToSvg();
byte[] png = qr.ToPng(4);                       // pixels per module
```

Generation uses ZXing.Net (Apache-2.0), UTF-8 character set, error correction level M and standard quiet zone. Invalid/oversized data throws `ScribeValidationException`. QR encodes supplied data verbatim; it is not an authenticity proof.

## Linear barcodes

```csharp
document.Barcode("INV-2026-001", ScribeBarcodeFormat.Code128);
document.Barcode("4006381333931", ScribeBarcodeFormat.Ean13);
```

Supported: Code128, Code39, Ean13, Ean8, UpcA. ZXing validates check digits and symbology rules (invalid input throws `ScribeValidationException`). Images render crisp nearest-neighbour SVG/PNG paths; the document barcodes use pixel-per-module PNG. Text label is drawn by the document renderer when `ShowText` is true. Tests decode QR, Code128 and EAN-13 via ZXing independently.

## Images

```csharp
document.Image("photo.png", image => image
    .Width(200)
    .Fit()
    .AlignCenter()
    .AltText("Application screenshot")
    .Caption("Figure 1"));
```

`ScribeImageLoader.FromFile/FromStream/FromBytes` sniffs PNG, JPEG, GIF, BMP and extended WebP (VP8X) headers and enforces `ScribeLimits` (bytes, width, height, decoded-pixel limit). SVG content is rejected. Remote images are never fetched; there is no URL overload. PDF/Word/PowerPoint convert GIF/BMP/WebP through SkiaSharp to PNG (GIF first frame); PDF also handles PNG/JPEG directly. PNG and JPEG are embedded as-is in DOCX/PPTX. Aspect ratio is preserved when one dimension is given; `Fit` lets the renderer scale to fit. Overflowing images are scaled down with PDF warnings. PDF images are centered/aligned; MD images use data URIs.
