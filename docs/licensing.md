# Licensing

Sunmeat.Scribe is distributed under the MIT License (see LICENSE). Copyright © 2026 Oleksandr Zahoruiko (sunmeat.dev).

## Runtime dependencies — checked in release preparation

| Dependency | Version | License | Notes |
| --- | --- | --- | --- |
| PDFsharp | 6.2.4 | MIT | **Not** 6.5.x, which declares AGPL-3.0-only and depends on `empira.License`. |
| System.Security.Cryptography.Pkcs | 8.0.2 | MIT | Direct patched override of PDFsharp's transitive 8.0.1. |
| DocumentFormat.OpenXml | 3.5.1 | MIT | Word/Excel/PowerPoint. |
| Markdig | 1.6.0 | BSD-2-Clause | Markdown import. |
| SkiaSharp / SkiaSharp.NativeAssets.Linux.NoDependencies / NativeAssets.Win32 / NativeAssets.macOS | 3.119.2 | MIT | PNG chart rasterization, image conversion. Linux, Windows and macOS native assets are resolved transitively by NuGet; native notices are bundled in those packages. |
| DocumentFormat.OpenXml.Framework | 3.5.1 | MIT | Transitive Open XML SDK framework assembly. |
| ZXing.Net | 0.16.11 | Apache-2.0 | QR/barcodes. |
| DejaVu fonts | bundled | Bitstream Vera + Arev permissive notices | `assets/fonts/LICENSE_DEJAVU`; packed under `licenses/LICENSE_DEJAVU` in the single `Sunmeat.Scribe` package. |

Test-only packages: PdfPig 0.1.16 (Apache-2.0), xunit 2.9.3 and xunit.runner.visualstudio 3.1.5 (Apache-2.0), Microsoft.NET.Test.Sdk 18.13.0 (MIT), coverlet.collector 6.0.4 (MIT), Microsoft.SourceLink.GitHub 10.0.405 (MIT), BenchmarkDotNet 0.15.8 (MIT, if benchmark runs are enabled).

No dependency on QuestPDF, MigraDoc, iText, ClosedXML, EPPlus, NPOI, ImageSharp, Syncfusion, Aspose, LibreOffice binaries or Chromium is present in the 1.0.0 packages. Future integrations must re-check exact-version license metadata. See [THIRD-PARTY-NOTICES.md](https://github.com/sunmeat/scribe/blob/main/THIRD-PARTY-NOTICES.md).

## What MIT means for this project

MIT permits commercial and non-commercial use, modification and redistribution provided copyright/license notices are preserved. Dependency licenses remain in force for their components. No paid feature gates, license keys or non-free engine are required for built-in functionality.

## Licenses of optional external engines

LibreOffice and Chromium are not bundled or invoked in 1.0.0. Their own licenses and distribution terms apply if you use them separately; no external engine adapter is shipped.
