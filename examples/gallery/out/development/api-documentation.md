# Synthetic API Notes

## Renderers

| Package | Purpose |
| --- | --- |
| Sunmeat.Scribe.Pdf | Олена Коваленко |
| Sunmeat.Scribe.Word | Élodie Durand |
| Sunmeat.Scribe.Excel | Іван Петренко |

## Example

```csharp
var document = Scribe.Document().Title("Hello").Build();
byte[] pdf = document.ToPdf();
```

Synthetic documentation produced by Scribe's Markdown renderer.
