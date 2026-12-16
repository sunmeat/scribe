# PowerPoint presentations

PPTX support is included in the single `Sunmeat.Scribe` package (internal module assembly `Sunmeat.Scribe.PowerPoint`). It generates PPTX with Open XML SDK. Presentation content remains editable: text boxes, native DrawingML tables and picture shapes are written, not whole-slide images.

```csharp
Scribe.Presentation()
    .Theme(ScribeTheme.Modern)
    .Slide(slide => slide.Layout(ScribeSlideLayout.Title).Title("AI & Digital Skills").Subtitle("Introduction"))
    .Slide(slide => slide.Title("Two columns").Left(left => left.Bullets("Simple", "Fast")).Right(right => right.Image("diagram.png")))
    .Save("lesson.pptx");
```

## Features

- Widescreen 16:9, standard 4:3 and custom slide size (points, 72–4032).
- Per-slide title, subtitle, Paragraph/Heading/Bullets/Numbered/Quote/Code/Image/Table/Metrics/QR/Barcode blocks; two/three-column regions.
- Title, colored top accent bar, slide number text and optional per-slide backgrounds from theme.
- `QrCode`/`Barcode` render as image shapes; PNG/JPEG images are embedded, other raster formats converted to PNG.
- Overflow protection: block heights are estimated, fonts are reduced when needed, PPTX text boxes use normal autofit, and least-fitting blocks are omitted with a `SCRIBE-PPTX-OVERFLOW` warning rather than being placed outside slide bounds.

## Layout kinds

The enum `ScribeSlideLayout` includes Title, TitleAndContent, TwoColumns, ThreeColumns, ImageWithText, FullScreenImage, SectionDivider, Quote, Timeline, Comparison, Statistics, Chart, Table, CodeExample and Conclusion. Dedicated positioning is implemented for cover/title and section-divider slides, two-column, three-column, statistics and full-screen-image slides; the others use the standard title-plus-flowing-content canvas. Full-screen-image requires an image block; other content on that slide produces a warning. All layouts are flow-safe, but not every layout has a bespoke visual composition in 1.0.0.

## Not implemented / warnings

- Speaker notes: warning `SCRIBE-PPTX-NOTES`; not written.
- Native PowerPoint charts: without fallback the chart is omitted with warning `SCRIBE-PPTX-CHART`; with `Fallback` mode it is embedded as raster PNG.
- Page breaks inside slides ignored with warning; TOC block omitted with warning.
- Animations, transitions, audio/video, morph, master/layout editing and font embedding are not implemented.
- Strict mode fails on any of these warnings.

Compatibility: generated files pass OpenXmlValidator; they were not opened in Microsoft PowerPoint on this machine. Verify valuable decks in PowerPoint or a compatible viewer before distribution.
