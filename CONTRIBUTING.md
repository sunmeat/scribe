# Contributing to Sunmeat.Scribe

Thank you for considering a contribution.

## Ground rules

- Keep the public API simple and strongly typed. No mandatory attributes, DI, configuration files or Office installation.
- Do not add a dependency unless its license is compatible with free commercial and non-commercial use. Check transitive packages. Do not add AGPL, SSPL, commercial-license or source-available engines to the default install.
- Never claim compatibility, standards conformance or benchmark numbers without reproducible measurements.
- Do not put advertising, tracking, donation requests or hidden developer metadata into generated documents.
- Only edit the Scribe repository. Other Sunmeat repositories are independent.

## Workflow

1. Fork the repository and create a focused branch.
2. Restore and build: `dotnet restore`, `dotnet build -c Release`.
3. Add or update tests in `tests/Sunmeat.Scribe.Tests`. Validate generated OOXML with `OpenXmlValidator`; read generated PDFs with PdfPig; decode generated QR/barcodes with ZXing.
4. Run `dotnet test -c Release` and keep formatting consistent with the existing files. Note: in this environment an SDK 11 `dotnet format` pass over the multi-target solution produced malformed merge blocks in two files; review its diff carefully and prefer formatting only the files you changed.
5. Run README verification: `pwsh scripts/check-readme.ps1` (or `bash scripts/check-readme.sh` where Bash is available).
6. For packaging changes run `pwsh scripts/check-package.ps1 -ArtifactsDirectory artifacts` after `dotnet pack -c Release -o artifacts`.
7. Update the English and Ukrainian README together, keep examples compiling, and describe limitations honestly.

## Language

Code, XML docs, exception messages, tests, commit messages, workflows and release notes are in English. README and main technical documents are kept in both English and Ukrainian. Ukrainian templates are localized data, not documentation.

## License

By contributing you agree that your contributions are licensed under the MIT License. Do not submit code you cannot license under these terms.
