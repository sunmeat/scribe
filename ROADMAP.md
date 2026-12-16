# Roadmap

Sunmeat.Scribe **1.0.0 is implemented and stabilized**. Its scope is deliberately limited to the features described in [README.md](README.md) and [docs/compatibility.md](docs/compatibility.md), all delivered in the single `Sunmeat.Scribe` NuGet package. Everything below is a possible direction for **future versions**, not a promise or a missing requirement for 1.0.0. No dates, API shapes or release commitments are implied.

## Possible future work

- Additional document formats: OpenDocument (ODT/ODS/ODP), EPUB and RTF.
- PDF processing: reading, text/image extraction, merge, split, rotate, preview rendering and PDF/A or PDF/UA profiles.
- Optional external-engine adapters (for example LibreOffice for recalculation or rendering and headless Chromium for HTML rendering), with explicit configuration, isolation, timeouts and no network access by default.
- OCR integration for scanned documents and images.
- Native editable charts in Excel and PowerPoint, notes pages in PowerPoint, transitions and media support.
- Advanced typography for PDF: complex-script shaping (for example HarfBuzz-class shaping), bidirectional layout, broader CJK font fallback.
- Optional encryption, digital signatures, macro-free advanced OOXML features and document comparison/diff.
- Additional inspection and extraction APIs, streaming XLSX writing and large-document memory improvements.
- A command-line tool, dependency-injection helpers and ASP.NET Core conveniences as separate optional deliverables if they can be maintained without increasing the core package family.
- Adapters to other Sunmeat libraries and a published, reproducible benchmark suite with real measurements.
- Further localization of built-in templates and wording beyond English and Ukrainian.

Anything not listed in the 1.0.0 README is out of scope until shipped in a future release. Contributions discussed in [CONTRIBUTING.md](CONTRIBUTING.md) are welcome.
