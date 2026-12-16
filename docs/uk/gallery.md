# Галерея згенерованих документів

Усі зразки створюються кодом [examples/GalleryGenerator](../../examples/GalleryGenerator) на синтетичних даних і справжніх рендерерах Scribe.

```shell
dotnet run --project examples/GalleryGenerator -c Release -- ./examples/gallery/out
```

## Бізнес

- [Рахунок PDF](../../examples/gallery/out/business/invoice.pdf) — `Scribe.Invoice()` із локалізованими підписами, позиціями, підсумками й QR.
- [Річний звіт PDF](../../examples/gallery/out/business/annual-report.pdf) — report builder із KPI-картками, діаграмою, таблицею.
- [Комерційна пропозиція DOCX](../../examples/gallery/out/business/commercial-proposal.docx).
- [Каталог продуктів PDF](../../examples/gallery/out/business/product-catalog.pdf) — табличний звіт.

## Освіта

- [Сертифікат PDF](../../examples/gallery/out/education/certificate.pdf) — `Scribe.Certificate()`, тема Elegant.
- [Диплом PDF](../../examples/gallery/out/education/diploma.pdf) — український builder сертифіката.
- [Студенти XLSX](../../examples/gallery/out/education/students.xlsx) — закріплений заголовок, автоширина, типізована таблиця.
- [Відомість оцінок PDF](../../examples/gallery/out/education/grade-report.pdf) — метрики + таблиця.
- [Урок PPTX](../../examples/gallery/out/education/lesson.pptx) — слайди уроку.

## Розробка

- [Архітектура PDF](../../examples/gallery/out/development/architecture.pdf)
- [Звіт бенчмарків HTML](../../examples/gallery/out/development/benchmark-report.html) — інтерактивна таблиця.
- [Документація API MD](../../examples/gallery/out/development/api-documentation.md)
- [Результати тестів XLSX](../../examples/gallery/out/development/test-results.xlsx)

## Особисте

- [Резюме PDF](../../examples/gallery/out/personal/resume.pdf)
- [Бюджет XLSX](../../examples/gallery/out/personal/budget.xlsx)
- [Планер PDF](../../examples/gallery/out/personal/planner.pdf)

Готові документи галереї закомічено в `examples/gallery/out` для зручності; їх можна перегенерувати будь-коли. Зображення нижче зроблено з фактично згенерованих результатів. Для офісних форматів, які не вдалося відкрити в Microsoft Office чи LibreOffice на машині релізу, заявляється лише перевірка схемою/парсерами:

![Попередній перегляд PDF-звіту](../screenshots/pdf-report.png)

![Попередній перегляд сертифіката](../screenshots/certificate.png)

![Інтерактивний HTML-звіт](../screenshots/html-report.png)

![Галерея діаграм](../screenshots/chart-gallery.png)
