# Презентації PowerPoint

Підтримку PPTX включено до єдиного пакета `Sunmeat.Scribe` (внутрішня збірка модуля `Sunmeat.Scribe.PowerPoint`). Вона генерує PPTX через Open XML SDK. Вміст лишається редагованим: текст у текстових полях, рідні таблиці DrawingML і фігури-зображення, а не знімки цілих слайдів.

```csharp
Scribe.Presentation()
    .Theme(ScribeTheme.Modern)
    .Slide(slide => slide.Layout(ScribeSlideLayout.Title).Title("AI & Digital Skills").Subtitle("Introduction"))
    .Slide(slide => slide.Title("Two columns").Left(left => left.Bullets("Simple", "Fast")).Right(right => right.Image("diagram.png")))
    .Save("lesson.pptx");
```

Підтримка: 16:9, 4:3 і власний розмір; заголовок/підзаголовок; Paragraph/Heading/Bullets/Numbered/Quote/Code/Image/Table/Metrics/QR/Barcode; дві/три колонки; кольорова верхня смуга, номер слайда; фон теми. QR/штрихкоди — як зображення; PNG/JPEG вбудовуються, інші растери → PNG.

Переповнення: оцінка висоти блоків, зменшення шрифту за потреби, PowerPoint normal autofit і попередження `SCRIBE-PPTX-OVERFLOW` із пропуском найменш придатних блоків замість розміщення поза межами слайда.

Види макетів у `ScribeSlideLayout`: Title, TitleAndContent, TwoColumns, ThreeColumns, ImageWithText, FullScreenImage, SectionDivider, Quote, Timeline, Comparison, Statistics, Chart, Table, CodeExample, Conclusion. Окреме позиціювання реалізовано для титульного/роздільника секції, двох/трьох колонок, Statistics і FullScreenImage; решта використовує стандартний canvas із потоковим вмістом. FullScreenImage потребує блоку зображення; інший вміст на такому слайді дає попередження. Усі макети безпечні щодо переповнення, але не кожен має унікальну композицію.

Не реалізовано (дає попередження): нотатки доповідача (`SCRIBE-PPTX-NOTES`), нативні діаграми (пропускаються; у `Fallback` — PNG), розриви сторінок (ігноруються), TOC (пропускається), анімації, переходи, аудіо/відео, редагування master/layout, вбудовування шрифтів. `Strict` завершується помилкою на будь-якому такому попередженні.

Файли проходять `OpenXmlValidator`; відкриття в Microsoft PowerPoint на цій машині не перевірялося. Перевіряйте важливі презентації перед розповсюдженням.
