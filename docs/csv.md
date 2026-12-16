# CSV and TSV

CSV/TSV support is included in the single `Sunmeat.Scribe` package (internal module assembly `Sunmeat.Scribe.Csv`). It implements typed and document table export plus streaming parsing with no third-party CSV dependency.

```csharp
Scribe.Export(users, "users.csv");
Scribe.Export(users, "users.tsv");

Scribe.Csv()
    .Delimiter(';')
    .IncludeHeader()
    .Encoding(Encoding.UTF8)
    .EmitBom(true)
    .Culture("de-DE")
    .ProtectFormulas()
    .Write(users, "users.csv");
```

## Writer options

- `Delimiter(char)` (default `,`; TSV renderer uses `\t`; quote/newline delimiters rejected).
- `IncludeHeader(bool)` default true.
- `Encoding(Encoding)` default UTF-8 without BOM; `Encoding.UTF8` uses its BOM-preamble semantics; `EmitBom(bool)` overrides for UTF-8.
- `Culture(string)` used for numeric/date formatting (invariant by default).
- `ProtectFormulas(bool)` / `SafeSpreadsheetMode()` prefixes string fields beginning with `=`, `+`, `-`, `@`, TAB or CR with an apostrophe. Numeric negative values are not changed; original objects are untouched. This is an explicit, opt-in text mutation.

Fields are quoted when they contain delimiter, quote, CR/LF or leading/trailing whitespace; quotes are doubled; line endings are CRLF. Header names come from `[ScribeColumn]`, `[DisplayName]`, or humanized property names; `[ScribeIgnore]` and `[NotMapped]` properties are excluded from automatic discovery. Numeric typed values are formatted as numbers and never formula-prefixed.

`Write`/`WriteAsync` stream one row at a time and replace the destination atomically after success. `WriteAsync(IAsyncEnumerable<T>, path, ct)` is truly asynchronous row streaming; `WriteAsync(IEnumerable<T>, path, ct)` wraps synchronous enumeration in a cancellable task. `ToCsv` returns a string; writing to a `Stream` is supported.

## Reading

`CsvReader.ReadRows(TextReader|path, delimiter)` returns `IEnumerable<IReadOnlyList<string>>` lazily; it handles RFC 4180 quoted fields, doubled quotes and embedded newlines. An unterminated quote raises `ScribeValidationException`. `ScribeCsvBuilder.Read<T>(TextReader|path)` converts rows to typed records using the same header-to-property mapping and structured `ImportError` list as Excel import.

Formula injection note: CSV is text; any spreadsheet application may interpret a leading `=`, `+`, `-`, `@` when opened. Use `ProtectFormulas()` when producing CSV for spreadsheet users, and remember that a leading apostrophe becomes part of the text in plain CSV consumers.

Limits: typed import loads rows in memory for conversion; raw row iteration is streaming. No XLS or arbitrary dialect autodetection; RFC 4180 dialect with configurable delimiter.
