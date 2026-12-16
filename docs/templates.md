# Templates and mail merge

Template support is included in the single `Sunmeat.Scribe` package (internal module assembly `Sunmeat.Scribe.Templates`). It renders DOCX templates with safe placeholders and bounded batch generation.

```csharp
Scribe.Template("invoice.docx")
    .Set("CustomerName", customer.Name)
    .Set("InvoiceNumber", invoice.Number)
    .Set("Total", invoice.Total, "N2")
    .Save("invoice-generated.docx");

Scribe.Template("invoice.docx")
    .WithModel(invoice)
    .Save("invoice-generated.docx");
```

## Placeholder language

| Syntax | Meaning |
| --- | --- |
| `{{Customer.Name}}` | Scalar public property path up to four nested levels; case-insensitive key lookup. |
| `{{Date:yyyy-MM-dd}}` | .NET format string applied to an `IFormattable` value, using the configured template culture (invariant by default). |
| `{{Total:N2}}`, `{{Amount:C}}` | Numeric/currency formatting via .NET format strings/culture. |
| `{{Nickname ?? Valued student}}` | Default text when the value is missing, null or empty string. |
| `Format("Total", value => ...)` | Custom formatter for that key. |

No arithmetic, method calls, reflection invocation, C#, JavaScript or shell is accepted. A regex restricts paths to simple identifiers with dots. Missing values default to `ScribeTemplateException` naming the path; use `.OnMissingValue(MissingValueBehavior.Empty)` or `KeepPlaceholder`. UICulture is not changed. Values are replaced in two phases using unique private-use sentinel strings, so user data that contains `{{Other}}` is never re-expanded as a template expression (this is covered by a test).

Templates may span multiple Word XML runs; replacement relies on `WordDocumentEditor.Replace` logical paragraph text mapping.

## Output and mail merge

`Save(path)` writes `.docx` directly or converts to `.pdf`, `.html` or `.md` via a fresh structural DOCX import followed by the selected renderer. Structural conversion warnings are merged into the returned `ScribeRenderResult.Warnings`. Some formatting may be lost in non-DOCX output; images are skipped by DOCX import in 1.0.0.

```csharp
await Scribe.Template("certificate.docx")
    .GenerateManyAsync(students, "./certificates");

await Scribe.Template("certificate.docx")
    .GenerateManyAsync(students, options =>
    {
        options.OutputDirectory = "./certificates";
        options.FileName = student => $"certificate-{student.Id}.pdf";
        options.MaxConcurrency = 4;
        options.Progress = progress;
    });
```

`BatchOptions<T>`: `OutputDirectory`, `FileName`, `MaxConcurrency` (clamped 1–32), `Progress` (`IProgress<BatchProgress>`). `BatchResult<T>` contains per-item `Success`, `OutputPath`, `Error`, `Model`, `Index`, counts and `Cancelled`. Each item opens a fresh editor from the cached template bytes; no per-recipient state is shared. Failures do not stop other items (partial results). Cancellation stops starting new work and marks already cancelled items. Output names must be plain file names with an extension; directory separators, `..`, `:`, NUL and rooted paths are rejected and verified with `Path.GetFullPath` containment.

Limitations: DOCX only; no conditional sections, loops/repeated table rows, image placeholder replacement or template caching across process restarts (in-memory template bytes are cached per `ScribeTemplate`). Batch documents use the model's public properties, no attribute needed.
