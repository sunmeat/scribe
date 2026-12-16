# Початок роботи

```shell
dotnet add package Sunmeat.Scribe --version 1.0.0
```

До публікації зберіть пакет локально (`dotnet pack src/Sunmeat.Scribe/Sunmeat.Scribe.csproj -c Release --include-symbols -o artifacts`) і додайте теку `artifacts` як локальне джерело NuGet. Це створює лише `Sunmeat.Scribe.1.0.0.nupkg` і `Sunmeat.Scribe.1.0.0.snupkg`.

```csharp
using Sunmeat.Scribe;

Scribe.Document().Title("Hello, world!").Paragraph("My first document.").Save("hello.pdf");
Scribe.Word().Title("Welcome").Paragraph("A DOCX file.").Save("welcome.docx");
Scribe.Excel().Sheet("Users").Table(users).AutoFit().Save("users.xlsx");
Scribe.Presentation().Slide(slide => slide.Title("Introduction").Paragraph("Welcome.")).Save("intro.pptx");
```

Єдиний пакет `Sunmeat.Scribe` містить усі реалізовані рендерери, рушії діаграм і штрихкодів, шаблони та ядро моделі. Рендерери реєструються під час першого використання. Збірки модулів окремо не встановлюються.

## Вміст пакета

Додаткових пакетів Scribe **немає**. Одне посилання надає всі формати й хелпери:

| Потреба | Що надає |
| --- | --- |
| PDF, DOCX, XLSX, PPTX | збірки модулів усередині `Sunmeat.Scribe` |
| HTML, Markdown, CSV/TSV | збірки модулів усередині `Sunmeat.Scribe` |
| Діаграми, QR/штрихкоди, шаблони, сертифікати, рахунки, звіти | збірки модулів усередині `Sunmeat.Scribe` |

Модульні проєкти залишаються окремими у вихідному коді (`src/Sunmeat.Scribe.Core`, `src/Sunmeat.Scribe.Pdf` тощо), але **не** пакуються й не публікуються як NuGet-пакети. Вони є проектними залежностями єдиного пакета під час збірки.

## Політики експорту

`ScribeRenderOptions.Unsupported`:

- `BestEffort` (типово) — експортувати все, що можливо, й повернути попередження в `ScribeRenderResult.Warnings`;
- `Strict` — кинути `ScribeUnsupportedException`, якщо є непідтримуваний елемент або вимога (наприклад, підсвічування коду в PDF);
- `Fallback` — задокументована заміна (горизонтальна лінія замість розриву сторінки Markdown, PNG-діаграма в PPTX/MD, data-URI зображення).

Запис у файл атомарний: тимчасовий сусідній файл замінює ціль лише після успішного рендерингу.

## Дані

Таблиці й CSV автоматично виявляють публічні скалярні властивості; атрибути не обов’язкові. `[ScribeIgnore]` виключає властивість (наприклад пароль), `[ScribeColumn("Назва")]` змінює заголовок. Явні стовпці: `.Column(x => x.Score, "Score", "N2")`.

Див. також: [Сумісність](compatibility.md), [Архітектура](architecture.md), [Безпека](security.md).
