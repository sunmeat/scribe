# Початок роботи

```shell
dotnet add package Sunmeat.Scribe --version 1.0.0
```

До публікації зберіть пакети локально (`dotnet pack -c Release -o artifacts`) і додайте теку `artifacts` як локальне джерело NuGet.

```csharp
using Sunmeat.Scribe;

Scribe.Document().Title("Hello, world!").Paragraph("My first document.").Save("hello.pdf");
Scribe.Word().Title("Welcome").Paragraph("A DOCX file.").Save("welcome.docx");
Scribe.Excel().Sheet("Users").Table(users).AutoFit().Save("users.xlsx");
Scribe.Presentation().Slide(slide => slide.Title("Introduction").Paragraph("Welcome.")).Save("intro.pptx");
```

Головний пакет `Sunmeat.Scribe` посилається на всі реалізовані рендерери й реєструє їх під час першого використання. Для мінімальної установки беріть `Sunmeat.Scribe.Core` і потрібний пакет формату: `.Pdf`, `.Word` (+`.Templates`), `.Excel`, `.PowerPoint`, `.Csv`, `.Charts`.

## Політики експорту

`ScribeRenderOptions.Unsupported`:

- `BestEffort` (типово) — експортувати все, що можливо, й повернути попередження в `ScribeRenderResult.Warnings`;
- `Strict` — кинути `ScribeUnsupportedException`, якщо є непідтримуваний елемент або вимога (наприклад, підсвічування коду в PDF);
- `Fallback` — задокументована заміна (горизонтальна лінія замість розриву сторінки Markdown, PNG-діаграма в PPTX/MD, data-URI зображення).

Запис у файл атомарний: тимчасовий сусідній файл замінює ціль лише після успішного рендерингу.

## Дані

Таблиці й CSV автоматично виявляють публічні скалярні властивості; атрибути не обов’язкові. `[ScribeIgnore]` виключає властивість (наприклад пароль), `[ScribeColumn("Назва")]` змінює заголовок. Явні стовпці: `.Column(x => x.Score, "Score", "N2")`.

Див. також: [Сумісність](compatibility.md), [Архітектура](architecture.md), [Безпека](security.md).
