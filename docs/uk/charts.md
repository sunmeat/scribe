# Діаграми, штрихкоди й зображення

Підтримку діаграм включено до єдиного пакета `Sunmeat.Scribe` (внутрішня збірка модуля `Sunmeat.Scribe.Charts`). Вона надає `ScribeCharts.RenderSvg(chart)`, `RenderPng(chart, scale)`, `SaveSvg`, `SavePng` для `ScribeChartDefinition` із `ChartBuilder`.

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

Види: `Bar`/`Column` (вертикальні), `HorizontalBar`, груповані й стекові (`Stacked`) смуги/площини, `Line`, `Area`, `Pie`, `Doughnut`, `Scatter` (X/Y), комбінації кількох серій, пропуски `null`, від’ємні значення, nice-ticks осей, підписи значень, легенда, категорії, `<title>`-підказки. Pie/doughnut не приймають від’ємних значень; `NaN`/`Infinity` відхиляються; порожні/невідповідні серії → `ScribeValidationException`.

PDF, Word і PPTX рендерять діаграми як растровий PNG (PDF — масштаб 2.25×; PPTX Fallback — 2.0×). HTML вбудовує векторний SVG. Excel-діаграми не реалізовано: XLSX-рендерер повідомляє блок діаграми як непідтримуваний. Нативні редаговані діаграми Excel/PowerPoint не заявляються.

QR: `document.QrCode("https://example.test/verify/123", size: 96)`; `ScribeBarcodes.GenerateQr(data)` → `ScribeBarcodeImage.ToSvg()/ToPng(pixelsPerModule)`. ZXing.Net (Apache-2.0), UTF-8, рівень корекції M, стандартна quiet zone. Некоректні/завеликі дані → `ScribeValidationException`. QR містить надані дані буквально й не є доказом автентичності.

Лінійні штрихкоди: Code128, Code39, Ean13, Ean8, UpcA через `ScribeBarcode`; ZXing перевіряє контрольні цифри й правила (некоректний вхід → `ScribeValidationException`). SVG/PNG — crisp nearest-neighbour; документні штрихкоди — PNG із текстом, якщо `ShowText`. Тести незалежно декодують QR, Code128 та EAN-13 через ZXing.

Зображення: `ScribeImageLoader.FromFile/FromStream/FromBytes` розпізнає PNG/JPEG/GIF/BMP/extended WebP (VP8X) і застосовує `ScribeLimits` (байти, ширина, висота, decoded pixels). SVG відхиляється. Віддалені зображення не завантажуються; URL-перевантаження немає. PDF/Word/PowerPoint конвертують GIF/BMP/WebP у PNG через SkiaSharp (GIF — перший кадр); PNG/JPEG вбудовуються як є. Пропорції зберігаються при заданні одного виміру; `Fit` масштабує до області; переповнення PDF масштабує з попередженням. Markdown використовує data URI.
