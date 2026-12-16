# Звіти

`ReportBuilder` (`Scribe.Report()`) складає універсальну модель для бізнесових, академічних та операційних звітів.

```csharp
Scribe.Report()
    .Title("Sales Overview")
    .Subtitle("November 2026")
    .Metric("Revenue", revenue, format: "N2")
    .Metric("Orders", orderCount)
    .Metric("Customers", customerCount)
    .Chart(chart)
    .Table(orders)
    .Summary(summary)
    .Theme(ScribeTheme.Modern)
    .Metadata(m => m.Title("Sales Overview").Author("Example Company"))
    .Save("sales-report.pdf");
```

Послідовні `Metric` групуються в один ряд карток; значення форматуються рядком .NET і культурою `ReportBuilder.Culture`; `hint` додає примітку. `SummaryCards(IEnumerable<ScribeMetric>)` додає картки напряму. `Metric` не вигадує статистику — лише передані вами числа.

Інші методи: `Heading`, `Paragraph`, `Bullets`, `SearchableTable<T>` (Searchable+Sortable+Filterable+Paginate для HTML), `Table`, `Image`, `Chart`, `CodeBlock`, `Summary`, `Notes`, `Theme`, `PageSize`, `Landscape`, `Margins`, `PageNumbers`, `Watermark`, `PageBreak`, `Metadata`. `Build()` → `ScribeDocument`; той самий звіт можна `.Save("report.pdf" | ".docx" | ".html" | ".md")` або `.ToPdf()`, `.ToHtml()`, `.ToMarkdown()`, `.ToBytes(format)`.

Тему й верстку визначає цільовий рендерер; інтерактивні таблиці HTML не відтворюються в PDF/DOCX/Markdown і повідомляються попередженнями там, де доречно. Таблиці: `TableBuilder<T>` (`.Column(x => x.Name, "Name")`, `.AlternatingRows()`, `.ShowBorders()`, `.Caption(...)`, `.EmptyText(...)`, `.Interactive()`).

Рахунки й сертифікати — спеціалізовані будівельники тієї самої моделі документа; див. [invoices-certificates.md](invoices-certificates.md).
