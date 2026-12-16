# Sunmeat.Scribe 1.0.0 — Release readiness

Status: **ready for publication; not published to NuGet.org**. Publication requires explicit maintainer approval.

## Verified commit and CI

- **Release source commit (tested and packaged by CI):** `6ed4b9601e10751bc263452c30e08bd9b9a6906b`
- **Successful CI run:** [CI run 49813892654](https://github.com/sunmeat/scribe/actions/runs/49813892654) — conclusion **success** for all jobs:
  - Build and test — Ubuntu, Windows, macOS: success.
  - Pack and inspect packages: success.
  - Isolated NuGet consumer — Ubuntu, Windows, macOS: success.
- The follow-up commit(s) add this report and documentation only; source code and the NuGet payload are unchanged. The exact final commit SHA is the `main` HEAD at hand-off.
- Previous run `49792563939` failed only in the Bash package check because it assumed the nuspec XML namespace from 2010 while SDK 11 emits the 2013 namespace. Both `check-package.sh` and `check-package.ps1` now use namespace-independent local-name parsing.

## Test results

| Environment | Runtimes executed | Result |
| --- | --- | --- |
| Local Windows 11 x64, SDK 11.0.101 | .NET 8.0.34, 9.0.11, 10.0.16, 11.0.1 | 34 / 34 passed on each runtime (136 / 136) |
| CI Ubuntu, Windows, macOS | .NET 8, 9, 10, 11 installed by `setup-dotnet` 8.0.x–11.0.x | 34 tests × 4 TFMs = 136 passed per OS, 0 failed; 408 executions across the matrix |

The test project multi-targets `net8.0;net9.0;net10.0;net11.0`. Locally, .NET 8 was present only in a user-local runtime/SDK, so the net8 test assembly was run with that SDK while net9–11 used the global SDK; CI ran all four through the standard SDK setup. Test categories include Open XML validation, PDF text extraction with PdfPig, ZXing decoding of QR/Code128/EAN-13, CSV/XLSX round trips, HTML escaping and interactive markup, templates and batch generation, converters, invoice rounding, immutable builder snapshots, cancellation, path traversal, ZIP-bomb/traversal rejection, macro rejection, corrupt package rejection, strict export, atomic destination preservation and flat JSON export.

## Isolated consumer verification

The committed but un-solutioned project `consumer/Sunmeat.Scribe.Consumer` was copied outside the solution. A local feed containing **only** `Sunmeat.Scribe.1.0.0.nupkg` was created, a fresh isolated `NUGET_PACKAGES` folder was used, and the package was added with `dotnet add package Sunmeat.Scribe --version 1.0.0` (`--source` local feed, no restore; external dependencies from NuGet.org). There is no `ProjectReference` and no direct DLL reference.

- Result: **55 checks passed on each of .NET 8, 9, 10 and 11**, 26 output files per runtime, on local Windows and on CI Ubuntu, Windows and macOS.
- Covered: PDF (including Ukrainian text); DOCX generation, `WordDocumentReader.Import`, `WordDocumentEditor` replacement and append; XLSX generation, read and typed import; PPTX; HTML; Markdown export/import; CSV and TSV export/import; SVG/PNG charts; QR and Code 128; certificate and invoice PDFs plus exact decimal invoice total 184.76; Word template substitution with model/format strings; batch generation (`MaxConcurrency=2`, progress callback, file naming); flat JSON export; Markdown→PDF, CSV→XLSX, XLSX→CSV and DOCX→PDF conversion; an unsupported PDF→DOCX conversion returning a failed result.
- Any `FileNotFoundException`, `TypeLoadException`, native library loading failure or failed check would terminate the consumer with a non-zero exit code.
- Scripts: `scripts/test-consumer.ps1` and `scripts/test-consumer.sh`.

## Final NuGet package contents

CI artifact (`nuget-packages`, produced by run 49813892654 and validated by `scripts/check-package.sh`):

| File | Size | SHA-256 |
| --- | ---: | --- |
| `Sunmeat.Scribe.1.0.0.nupkg` | 9,673,325 bytes | `A275A4F51394016A0068E5EF174196F80B8075D354F5D770A2496760E936355A` |
| `Sunmeat.Scribe.1.0.0.snupkg` | 655,895 bytes | `E282CD0B670E46DFDF8803C37F2441290D2411D4D67A316C147CA5D0DA5DB1DF` |

The package is the **only** Scribe NuGet package (package count: 1 plus 1 symbol package):

- Package ID `Sunmeat.Scribe`, version `1.0.0`, license expression `MIT`, readme `README.md`, icon `scribe.png`.
- For each of `net8.0`, `net9.0`, `net10.0`, `net11.0`: **12 DLLs** (`Sunmeat.Scribe`, `Core`, `Pdf`, `Word`, `Excel`, `PowerPoint`, `Html`, `Markdown`, `Csv`, `Charts`, `Barcodes`, `Templates`) and **12 XML documentation files** — 48 DLLs and 48 XML files total.
- Root files: `README.md`, `README.uk.md`, `CHANGELOG.md`, `LICENSE`, `THIRD-PARTY-NOTICES.md`, `scribe.png`; embedded font notice at `licenses/LICENSE_DEJAVU`.
- Dependencies in every TFM group are external only: `DocumentFormat.OpenXml` 3.5.1, `Markdig` 1.6.0, `PDFsharp` 6.2.4, `SkiaSharp` 3.119.2, `SkiaSharp.NativeAssets.Linux.NoDependencies` 3.119.2, `System.Security.Cryptography.Pkcs` 8.0.2, `ZXing.Net` 0.16.11. There are **no** `Sunmeat.Scribe.*` package dependencies.
- `Sunmeat.Scribe.1.0.0.snupkg` contains 48 PDBs (12 per TFM), all carrying SourceLink repository URL data for `https://github.com/sunmeat/scribe`.
- Embedded PDF fonts verified in the PDF module assembly: DejaVuSans, Bold, Oblique, BoldOblique, Mono, Serif, Serif-Bold.
- NuGet audit: `dotnet list src/Sunmeat.Scribe/Sunmeat.Scribe.csproj package --vulnerable --include-transitive` reported **no vulnerable packages** from the configured sources on 2026-12-16.

## Local reproduction

```powershell
dotnet restore Sunmeat.Scribe.sln -p:NuGetAudit=true -p:NuGetAuditMode=all
dotnet build Sunmeat.Scribe.sln -c Release --no-restore
dotnet test tests/Sunmeat.Scribe.Tests/Sunmeat.Scribe.Tests.csproj -c Release --no-build
dotnet pack src/Sunmeat.Scribe/Sunmeat.Scribe.csproj -c Release --no-build --include-symbols -o artifacts
pwsh scripts/check-readme.ps1
pwsh scripts/check-package.ps1 -ArtifactsDirectory artifacts
pwsh scripts/test-consumer.ps1 -ArtifactsDirectory artifacts
```

Local `artifacts/Sunmeat.Scribe.1.0.0.nupkg` and `artifacts/Sunmeat.Scribe.1.0.0.snupkg` are ignored build outputs, not committed.

## Known non-critical limitations

- Microsoft Office was not installed; no Microsoft Office GUI opening was performed. A LibreOffice installer attempt on the release machine did not complete, so Office files were verified by Open XML schema validation and independent parsers (python-docx, openpyxl, python-pptx), not by an office-suite screenshot. The optional LibreOffice interoperability workflow is provided for a runner with LibreOffice.
- CI build/test and consumer jobs passed on Ubuntu, Windows and macOS; the optional `rendering-tests.yml` and `interoperability.yml` workflows are not triggered by a main push and were not executed in this run. The benchmark project exists but was not executed; no performance numbers are claimed.
- HTML interactive JavaScript was covered by markup/escaping tests but not by an automated real-browser interaction test.
- Out-of-scope 1.0.0 features are listed as future plans in [ROADMAP.md](ROADMAP.md): ODF/EPUB/RTF, OCR, PDF reading/manipulation/encryption/signatures, tagged PDF/PDF-A/PDF-UA, native Office charts, speaker notes/animations/media, complex-script shaping and bidi, DI/ASP.NET Core helpers and CLI. These are not required for this release and no such packages or endpoints are advertised.
- Charts in PDF/DOCX/PPTX are rasterized; Excel charts are not generated. DOCX fields (TOC, page numbers) rely on the viewer to update.
- JSON export is intentionally limited to flat tabular collections (`Scribe.Export`) and invoice data (`InvoiceBuilder.ToJson`); generic `ScribeDocument` JSON is not registered and throws `ScribeUnsupportedException`. README documents this explicitly.
- .NET 8 local test execution required the user-local SDK/runtime; CI uses standard `setup-dotnet` and passes on all four runtimes on every OS.

## Artifacts and publication

- CI artifact: the `nuget-packages` artifact on [CI run 49813892654](https://github.com/sunmeat/scribe/actions/runs/49813892654).
- Local artifacts: `artifacts/Sunmeat.Scribe.1.0.0.nupkg` and `artifacts/Sunmeat.Scribe.1.0.0.snupkg`.

Publishing is **manual only** via [Publish Sunmeat.Scribe 1.0.0 (manual approval required)](https://github.com/sunmeat/scribe/actions/workflows/publish.yml):

1. A maintainer configures the protected GitHub environment `nuget` (required reviewers) and the environment secret `NUGET_API_KEY`.
2. The maintainer runs the workflow on `main` and types `1.0.0` as confirmation.
3. The workflow restores, builds, tests all four TFMs, packs the single package directly from `src/Sunmeat.Scribe/Sunmeat.Scribe.csproj`, validates package/README/consumer, and pushes exactly `Sunmeat.Scribe.1.0.0.nupkg` and `Sunmeat.Scribe.1.0.0.snupkg`.

See [docs/publishing.md](docs/publishing.md) for the full manual and manual-push equivalent. **This release has not been pushed to NuGet.org.**
