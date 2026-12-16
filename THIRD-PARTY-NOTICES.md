# Third-party notices

Sunmeat.Scribe is licensed under the MIT License. That license does not replace the licenses of its dependencies. The following table lists direct dependencies whose license metadata was checked on NuGet.org on 2026-12-16. Transitive packages from Microsoft and the .NET ecosystem (for example `System.*`, `Microsoft.Bcl.*`, `Microsoft.Extensions.*`) are distributed under the MIT License unless stated otherwise in their packages.

## Runtime and renderer dependencies

| Component | Version | License | Used by | Notes |
| --- | --- | --- | --- | --- |
| PDFsharp | 6.2.4 | MIT | Sunmeat.Scribe.Pdf | PDF creation. **Pinned deliberately.** PDFsharp 6.5.1 declares `AGPL-3.0-only` and depends on the commercial `empira.License` component; it is not used. |
| System.Security.Cryptography.Pkcs | 8.0.2 | MIT | Sunmeat.Scribe.Pdf (override) | Direct override of the vulnerable transitive `8.0.1` dependency of PDFsharp 6.2.4. |
| DocumentFormat.OpenXml | 3.5.1 | MIT | Word, Excel, PowerPoint | Open XML SDK for OOXML creation and reading. |
| DocumentFormat.OpenXml.Framework | 3.5.1 | MIT | Word, Excel, PowerPoint (transitive) | Shared Open XML SDK framework/runtime assembly. |
| Markdig | 1.6.0 | BSD-2-Clause | Sunmeat.Scribe.Markdown | CommonMark/GFM parsing for Markdown import. |
| SkiaSharp | 3.119.2 | MIT | Charts, Barcodes, renderers | PNG rasterization of charts and conversion of non-PDF image formats. Includes native Skia binaries; their bundled third-party licenses remain in force. |
| SkiaSharp.NativeAssets.Linux.NoDependencies | 3.119.2 | MIT | Sunmeat.Scribe.Charts (runtime asset) | Native Skia binary for Linux without a system fontconfig dependency. |
| SkiaSharp.NativeAssets.Win32 | 3.119.2 | MIT | Charts/Barcodes native assets (transitive) | Native Skia binary for Windows. |
| SkiaSharp.NativeAssets.macOS | 3.119.2 | MIT | Charts/Barcodes native assets (transitive) | Native Skia binary for macOS. |
| ZXing.Net | 0.16.11 | Apache-2.0 | Sunmeat.Scribe.Barcodes | QR code and linear barcode encoding. |

## Bundled assets

| Asset | License | Location | Notes |
| --- | --- | --- | --- |
| DejaVu Sans, DejaVu Sans Bold, Oblique, BoldOblique, Mono, DejaVu Serif, Serif Bold | Bitstream Vera Fonts License + Arev fonts license (permissive, GPL-compatible) | `assets/fonts/` and embedded resources of the `Sunmeat.Scribe.Pdf` module assembly | The original `LICENSE_DEJAVU` notice is kept in `assets/fonts/` and packed into the single `Sunmeat.Scribe` package under `licenses/LICENSE_DEJAVU`. Fonts were obtained from the DejaVu fonts distributed with Matplotlib. No proprietary fonts are embedded. |

## Test and build dependencies (not part of runtime packages)

| Component | Version | License |
| --- | --- | --- |
| PdfPig | 0.1.16 | Apache-2.0 |
| xUnit.net | 2.9.3 | Apache-2.0 |
| xunit.runner.visualstudio | 3.1.5 | Apache-2.0 |
| Microsoft.NET.Test.Sdk | 18.13.0 | MIT |
| coverlet.collector | 6.0.4 | MIT |
| Microsoft.SourceLink.GitHub | 10.0.405 | MIT |
| BenchmarkDotNet | 0.15.8 | MIT (benchmark project is optional/not part of the 1.0.0 release validation unless run) |

## Components not used in 1.0.0

The following were not adopted as dependencies of the 1.0.0 packages: QuestPDF, MigraDoc, iText, ClosedXML, EPPlus, NPOI, ImageSharp, Syncfusion document libraries, Aspose document libraries, LibreOffice adapters, Chromium adapters and Microsoft Office COM Interop. PDFsharp 6.5.x was inspected through its NuGet metadata and rejected because it declares `AGPL-3.0-only` and depends on `empira.License`; PDFsharp 6.2.4 is the pinned MIT release.

Any future evaluation of another library must be based on the license metadata and notices of the exact version considered; this document does not make claims about current terms of libraries that Scribe does not ship. LibreOffice and Chromium are not required or invoked by the core. Microsoft Office is not used or required.

## License texts

License texts for dependencies are available from their NuGet packages and project repositories:

- PDFsharp: https://github.com/empira/PDFsharp (release/6.2 branch, MIT)
- Open XML SDK: https://github.com/dotnet/Open-XML-SDK
- Markdig: https://github.com/xoofx/markdig
- SkiaSharp: https://github.com/mono/SkiaSharp
- ZXing.Net: https://github.com/micjahn/ZXing.Net
- PdfPig: https://github.com/UglyToad/PdfPig
- DejaVu fonts: https://dejavu-fonts.github.io/License.html
