# Універсальна модель документа

`ScribeDocument` — незмінний запис: `Metadata`, `Theme`, `Page` (`ScribePageSettings`: розмір у пунктах, орієнтація, поля, фон), `Sections` із блоками й опційними колонтитулами, `Header`, `Footer`, явний `Watermark`.

Блоки: `ScribeHeading` (1–6), `ScribeParagraph` (`ScribeTextRun`: Bold, Italic, Underline, Strikethrough, inline-код, шрифт/розмір/колір, посилання, динамічні поля), `ScribeList` (марковані/нумеровані/чеклісти з рівнями), `ScribeBlockQuote`, `ScribeCodeBlock`, `ScribeImage`, `ScribeTable` (стовпці, рядки, стиль заголовка, чергування, межі, підпис, прапорці інтерактивності), `ScribeChartBlock`, `ScribeMetricCards`, `ScribeQrCode`, `ScribeBarcode`, `ScribeTableOfContents`, `ScribePageBreak`, `ScribeHorizontalRule`, `ScribeCustomBlock`.

`ScribeDocumentValidator.Validate(document)` кидає `ScribeValidationException` для некоректних рівнів заголовків, таблиць, порожніх/завеликих зображень, поганих серій діаграм, порожніх QR/штрихкодів, невідомих custom-блоків і перевищень `ScribeLimits`. Порожній документ повертає попередження. Рендерери додатково перевіряють власні обмеження.

```csharp
var doc = Scribe.Document()
    .Theme(ScribeTheme.Modern)
    .PageSize(PageSize.A4)
    .Margins(48)
    .Add(Scribe.Component().Heading("Reusable header").Paragraph("Component body").Build())
    .Build();
```

`TableBuilder<T>`: авто-виявлення скалярних публічних властивостей, явні вирази `.Column(x => x.Name, "Header")`, формати/вирівнювання/ваги ширини, чергування, межі, підписи, порожній текст, інтерактивність для HTML. Справжня інкапсуляція — `ScribeComponent`; додані блоки копіюються, тому подальша зміна будівельника не мутує вже зібраний документ.

Спеціалізовані моделі: `ScribeWorkbook` → `ScribeWorksheet` (розріджені клітинки за `ScribeCellAddress`, стиль, необов’язкові формула/гіперпосилання, об’єднання, розміри стовпців/рядків, закріплення, AutoFilter); `ScribePresentation` → `ScribeSlide` (вид макета, заголовок, підзаголовок, блоки main/left/center/right, нотатки-прапорець, розмір слайда).
