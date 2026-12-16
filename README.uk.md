![Логотип Sunmeat.Scribe](https://raw.githubusercontent.com/sunmeat/scribe/main/docs/scribe.png)

# Sunmeat.Scribe

**Ваші дані. Красиві документи.**

Scribe – сучасна, інтуїтивна та розширювана
бібліотека створення й обробки документів для .NET.

Створюйте красиві PDF-документи, файли Word,
електронні таблиці Excel, презентації PowerPoint,
HTML-звіти, сертифікати, рахунки та інші підтримувані
документи за допомогою зручного API.

Створюйте один раз. Публікуйте будь-де.

Без обов'язкових атрибутів і зайвої складності.
Без необхідності встановлювати Microsoft Office
для основних можливостей бібліотеки.

[![NuGet](https://img.shields.io/nuget/v/Sunmeat.Scribe?label=NuGet)](https://www.nuget.org/packages/Sunmeat.Scribe)
[![CI](https://github.com/sunmeat/scribe/actions/workflows/ci.yml/badge.svg)](https://github.com/sunmeat/scribe/actions/workflows/ci.yml)
[![MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/sunmeat/scribe/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010%20%7C%2011-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Підтримати розробку](https://img.shields.io/badge/Support_development-EA4AAA?logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)

[English](https://github.com/sunmeat/scribe/blob/main/README.md)

> Статус релізу: **1.0.0 підготовлена у вихідному коді та як локальні NuGet-артефакти**. Жоден пакет ще не опубліковано на NuGet. Бейджі вище набудуть сенсу після публікації. Проєкт використовує ліцензію MIT і не має платних обмежень функціональності.

## Встановлення

Поточна версія: **1.0.0**, підготовлена до випуску.

Встановіть Sunmeat.Scribe з NuGet після публікації:

```shell
dotnet add package Sunmeat.Scribe --version 1.0.0
```

Або встановіть останню доступну версію:

```shell
dotnet add package Sunmeat.Scribe
```

Scribe підтримує .NET **8, 9, 10 та 11**.

Існує рівно один пакет для встановлення — **Sunmeat.Scribe 1.0.0**. Він містить PDF, Word, Excel, PowerPoint, HTML, Markdown, CSV/TSV, діаграми, штрихкоди, шаблони, сертифікати, рахунки та звіти. Додаткові пакети форматів чи інші посилання не потрібні.

[Сумісність](https://github.com/sunmeat/scribe/blob/main/docs/uk/compatibility.md) · [Початок роботи](https://github.com/sunmeat/scribe/blob/main/docs/uk/getting-started.md) · [Збірка, встановлення й публікація](https://github.com/sunmeat/scribe/blob/main/docs/uk/publishing.md) · [Готовність релізу](https://github.com/sunmeat/scribe/blob/main/RELEASE_READINESS.md)

## Швидкий старт

```csharp
using Sunmeat.Scribe;

Scribe.Document()
    .Title("Hello, world!")
    .Paragraph("My first document.")
    .Save("hello.pdf");
```

## Експорт об'єктів

```csharp
Scribe.Export(students, "students.xlsx");
Scribe.Export(students, "students.csv");
Scribe.Export(students, "students.html");
```

`Scribe.Export` також підтримує `.tsv`, `.md`, `.json`, `.pdf` та `.docx` для пласких колекцій. Стовпці визначаються з доступних для читання публічних скалярних властивостей; `[ScribeIgnore]` виключає властивість, а атрибути не є обов'язковими.

## Створення красивих звітів

```csharp
Scribe.Report()
    .Title("Monthly Report")
    .Table(statistics)
    .Save("report.pdf");
```

## Генерація презентації

```csharp
Scribe.Presentation()
    .Slide(slide => slide
        .Title("Introduction")
        .Paragraph("Welcome to the presentation."))
    .Save("presentation.pptx");
```

## Підтримувані формати

Доступними перелічено лише можливості, які реалізовано й перевірено тестами цього репозиторію.

| Формат | Генерація | Читання | Редагування | Статус і примітки |
| --- | --- | --- | --- | --- |
| PDF | Так | Ні у 1.0.0 | Ні | Рідний рушій PDFsharp, вбудовані шрифти DejaVu, текст із пошуком, пагінація, таблиці, діаграми, QR/штрихкоди, закладки, посилання, колонтитули, явні водяні знаки. Без заяв про tagged PDF/UA або PDF/A. |
| DOCX | Так | Так, структурно | Так | Стилі, фрагменти тексту, таблиці, зображення, колонтитули, поле TOC, закладки. TOC потребує оновлення полів. |
| XLSX | Так | Так | Так, через модель | Типізовані клітинки, стилі, формули, об'єднані клітинки, закріплені панелі, AutoFilter, оцінка AutoFit, типізований імпорт. Без XLS і нативних діаграм. |
| PPTX | Так | Ні | Ні | Редаговані заголовки, текст, списки, таблиці, зображення, фігури, QR/штрихкоди, метрики. Без анімації, переходів, аудіо/відео, нотаток і нативних діаграм. |
| HTML | Так | Ні | Через модель | Семантична, адаптивна, автономна розмітка з CSS/JS і SVG-діаграмами; інтерактивні таблиці; перемикання світлої/темної теми. |
| Markdown | Так | Так | Через модель | Експорт CommonMark/GFM і імпорт Markdig. Raw HTML під час імпорту не пропускається. |
| CSV / TSV | Так | Так | Через модель | Потоковий експорт і парсер, лапки за RFC 4180, культурне форматування, опційний захист від формул. |
| JSON | Так, пласкі колекції та дані рахунків | Ні | Ні | `Scribe.Export(objects, path)` записує пласкі табличні колекції в JSON; `InvoiceBuilder.ToJson()` записує дані рахунку. Загальний JSON-рендерер `ScribeDocument` не зареєстровано (`document.ToString(ScribeFormat.Json)` кидає `ScribeUnsupportedException`). |

OpenDocument (ODT/ODS/ODP), EPUB, RTF, OCR, PDF merge/split, рендеринг попереднього перегляду та зовнішні рушії LibreOffice/Chromium **не реалізовано у 1.0.0** і вони не доступні як пакети. Див. [дорожню карту](https://github.com/sunmeat/scribe/blob/main/docs/uk/architecture.md#roadmap).

## Генерація документів

Scribe складає незмінний, формат-нейтральний `ScribeDocument` із секцій і типізованих блоків: заголовків, абзаців зі стилізованими фрагментами, списків, чеклістів, цитат, блоків коду, таблиць, зображень, діаграм, QR-кодів, штрихкодів, метрик, TOC і розривів сторінок.

```csharp
var document = Scribe.Document()
    .Theme(ScribeTheme.Academic)
    .Title("Monthly Report")
    .Heading("November")
    .Paragraph("Summary")
    .Table(statistics)
    .Build();

document.Save("report.pdf");
document.Save("report.docx");
document.Save("report.html");
document.Save("report.md");

byte[] pdf = document.ToPdf();
string html = document.ToHtml();
string markdown = document.ToMarkdown();
```

```csharp
await using var stream = File.Create("report.pdf");
var result = await document.ExportAsync(ScribeFormat.Pdf, stream, cancellationToken);
foreach (var warning in result.Warnings)
{
    Console.WriteLine($"{warning.Code}: {warning.Message}");
}
```

Кожен експорт повертає або надає структуровані діагностичні `ScribeWarning`. `ScribeRenderOptions.Unsupported` вибирає `Strict` (помилка на непідтримуваному вмісті), `BestEffort` (типово, зберегти представлюване й попередити) або `Fallback` (використати задокументовану заміну, як-от горизонтальну лінію чи растрову діаграму). PDF, Word і Markdown повідомляють про непідтримувані конструкції; HTML повідомляє про пропущені колонтитули та власні блоки. Записувачі файлів пишуть у тимчасовий сусідній файл і замінюють призначення лише після успіху.

[Модель документа й будівельники](https://github.com/sunmeat/scribe/blob/main/docs/uk/document-model.md) · [Власні рендерери](https://github.com/sunmeat/scribe/blob/main/docs/uk/custom-renderers.md)

## PDF

```csharp
Scribe.Pdf()
    .PageSize(PageSize.A4)
    .Margins(24)
    .Title("Annual Report")
    .Heading("Overview")
    .Paragraph("The reporting period has ended.")
    .PageNumbers()
    .Save("report.pdf");
```

PDF підтримує A4, A3, A5, Letter, Legal і власні розміри, книжкову/альбомну орієнтацію, колонтитули, номери сторінок, TOC із посиланнями, вкладені закладки, гіперпосилання, зображення, пропорційні таблиці з повторенням заголовків і розбиттям рядків між сторінками, блоки коду, діаграми, QR-коди, штрихкоди, картки метрик і явно запитані текстові водяні знаки. Текст є справжнім текстом і може бути вилучений; тести читають створені PDF через PdfPig.

PDF-рендерер вбудовує упаковані шрифти DejaVu Sans/Serif/Mono та використовує їх для невідомих сімейств теми. Він не виконує складної форми скриптів чи переупорядкування bidi, не містить CJK-глифів, шифрування, цифрових підписів або tagged PDF/PDF/UA. Підсвічування синтаксису візуальне лише в HTML; код у PDF – нейтральний моноширинний текст. Діаграми в PDF растеризуються у високій роздільності, а не перетворюються на текст.

[Посібник PDF](https://github.com/sunmeat/scribe/blob/main/docs/uk/pdf.md)

## Word

```csharp
Scribe.Word()
    .Title("Employment Agreement")
    .Heading("General Information")
    .Paragraph("Agreement content.")
    .Heading("Responsibilities")
    .Bullets("Responsibility A", "Responsibility B")
    .Save("agreement.docx");
```

Генерація DOCX використовує Open XML SDK і не потребує встановленого Office. Вона створює справжні абзаци, стилі, нумеровані/марковані списки, гіперпосилання, таблиці з повторюваним заголовком, зображення, діаграми як зображення, QR/штрихкоди, колонтитули з полями `PAGE`/`NUMPAGES`, закладки, поле TOC Word і основні метадані. Поля змісту та обчислювані поля оновлює Word або LibreOffice; Scribe записує інструкцію TOC і текст-заповнювач.

```csharp
using var document = Scribe.Word().Open("template.docx");

document.Replace("{{Name}}", studentName);
document.Replace("{{Course}}", courseName);
document.PopulateContentControl("student", "CT-2026-001");
document.SaveAs("certificate.docx");
```

`WordDocumentEditor` замінює заповнювачі, розірвані між довільними XML-фрагментами, зберігаючи форматування сусідніх фрагментів, редагує колонтитули/тіло, заповнює елементи керування вмістом, додає абзаци й таблиці, редагує основні метадані та атомарно записує файл. Пакети з макросами відхиляються для редагування. `WordDocumentReader.Import` і `WordTextExtractor.ExtractText` забезпечують пасивне структурне читання й вилучення тексту. Непідтримуваний вміст (наприклад, вбудовані зображення під час імпорту) повідомляється попередженнями.

[Посібник Word](https://github.com/sunmeat/scribe/blob/main/docs/uk/word.md)

## Excel

```csharp
Scribe.Excel()
    .Sheet("Students")
    .Table(students)
    .FreezeHeader()
    .AutoFit()
    .ApplyTheme(ScribeTheme.Modern)
    .Save("students.xlsx");
```

```csharp
var workbook = Scribe.Excel();
var sheet = workbook.Sheet("Sales");

sheet.Cell("A1").SetValue("Product");
sheet.Cell("B1").SetValue("Price");
sheet.Cell("C1").SetValue("Quantity");
sheet.Cell("D2").SetFormula("B2*C2");

sheet.Range("A1:D1")
    .Bold()
    .Background("#4338CA")
    .TextColor("#FFFFFF");

sheet.FreezeHeader().AutoFit();
workbook.Save("sales.xlsx");
```

Рендерер і читач XLSX охоплюють кілька аркушів, типізовані значення, форматування діапазонів, числові/валютні/датові формати, межі, заливку, об'єднані клітинки, ширину/висоту, оцінку AutoFit, закріплені панелі, AutoFilter, гіперпосилання й метадані. Назви аркушів і обмеження клітинок перевіряються. Рядки, що починаються з `=`, `+`, `-` або `@`, лишаються inline-рядками; лише `SetFormula` зберігає формулу. Формули записуються для перерахунку Excel/LibreOffice; Scribe не реалізує рушій формул Excel і навмисно не записує кешований результат. Захист формул відхиляє зовнішні посилання на книги, WEBSERVICE, RTD і DDE-подібні конструкції.

```csharp
var students = Scribe.Excel()
    .Open("students.xlsx")
    .Sheet("Students")
    .Read<Student>();

foreach (var error in students.Errors)
{
    Console.WriteLine($"{error.Row}:{error.Column} {error.Message}");
}
```

Типізований імпорт зіставляє заголовки з назвами властивостей (або `[ScribeColumn]`), підтримує nullable-значення, переліки, дати й власні конвертери та повідомляє про відсутні стовпці, недійсні значення й формули без кешованого результату як структуровані `ImportError`, а не нульові значення. Відсутні стовпці можна явно ігнорувати через `ExcelImportOptions.IgnoreMissingColumns`.

[Посібник Excel](https://github.com/sunmeat/scribe/blob/main/docs/uk/excel.md)

## PowerPoint

```csharp
Scribe.Presentation()
    .Theme(ScribeTheme.Modern)
    .Slide(slide => slide
        .Title("AI & Digital Skills")
        .Subtitle("Introduction"))
    .Slide(slide => slide
        .Title("What is Artificial Intelligence?")
        .Bullets(
            "Machine learning",
            "Natural language processing",
            "Computer vision"))
    .Save("lesson.pptx");
```

Слайди містять редаговані фігури PowerPoint, текстові поля й рідні таблиці, а не повноекранні зображення. Вбудовані види макетів: титульний, заголовок із вмістом, дві колонки, три колонки, зображення з текстом, повноекранне зображення, роздільник секції, цитата, хронологія, порівняння, статистика, діаграма, таблиця, приклад коду й висновок; реалізоване полотно має окреме позиціювання для колонок і повноекранних зображень, інші види потоково розміщують вміст із попередженнями про переповнення. Підтримуються кольорові акцентні смуги, номери слайдів, таблиці, зображення, QR-коди, метрики й блоки коду. Нотатки доповідача, нативні діаграми, анімація, переходи й аудіо/відео не реалізовано і вони дають попередження (діаграми можна вбудувати як растровий PNG у режимі Fallback).

[Посібник PowerPoint](https://github.com/sunmeat/scribe/blob/main/docs/uk/powerpoint.md)

## HTML

```csharp
Scribe.Html()
    .Title("Application Report")
    .Heading("Statistics")
    .Table(data)
    .Chart(chartData)
    .Save("report.html");
```

HTML-рендерер видає семантичну розмітку, адаптивний CSS, вбудовані base64-зображення, вбудовані SVG-діаграми, блоки коду з локальним токенізатором, навігацію TOC, друкарські стилі й колірну схему з урахуванням теми. Жодного CDN, аналітики чи мережевого запиту не додається. Увесь текст користувача й атрибути HTML-кодуються; raw HTML ніколи не приймається з недовіреного вмісту.

```csharp
Scribe.Report()
    .Title("Application Statistics")
    .SummaryCards(metrics)
    .Chart(chartData)
    .SearchableTable(records)
    .Theme(ScribeTheme.Modern)
    .Save("report.html");
```

Інтерактивні таблиці звітів забезпечують локальний пошук, сортування за стовпцями, фільтри значень (для стовпців до 40 унікальних значень), пагінацію, лічильник рядків, доступні стани сортування й експорт відфільтрованих рядків у CSV. Перемикання теми відбувається локально в браузері; сторінка працює з локального файлу без сервера. Колонтитули сторінки належать до фіксованої верстки, тому HTML повідомляє про них попередженнями (або один раз виводить зверху/знизу в режимі Fallback).

[Посібник HTML](https://github.com/sunmeat/scribe/blob/main/docs/uk/html.md)

## Markdown

```csharp
Scribe.Markdown()
    .Title("Project Documentation")
    .Heading("Installation")
    .Code("dotnet add package Example", "shell")
    .Table(data)
    .Save("README.md");
```

Експорт Markdown підтримує заголовки, абзаци, напівжирний, курсив, закреслення, посилання, марковані й нумеровані списки, чеклісти, цитати, блоки коду з мовною інформацією, таблиці, горизонтальні лінії, зображення (data URI) та посилання TOC. `new ScribeRenderOptions { NuGetCompatibleMarkdown = true }` уникає raw `<u>` HTML, відкидаючи підкреслення з попередженням. Імпорт Markdown використовує Markdig (CommonMark + pipe tables + task lists + emphasis extras), вилучає raw HTML із попередженнями, відхиляє небезпечні схеми посилань і перетворює результат на `ScribeDocument` для будь-якого рендерера.

[Посібник Markdown](https://github.com/sunmeat/scribe/blob/main/docs/uk/markdown.md)

## CSV і TSV

```csharp
Scribe.Export(users, "users.csv");
Scribe.Export(users, "users.tsv");

Scribe.Csv()
    .Delimiter(';')
    .IncludeHeader()
    .Encoding(Encoding.UTF8)
    .Write(users, "users.csv");
```

Типізований експорт CSV/TSV потоко обробляє рядки по одному, зокрема з `IAsyncEnumerable<T>`, і застосовує лапки за RFC 4180 для роздільників, лапок, крайніх пробілів і багаторядкових полів. Налаштовуйте роздільник, заголовок, кодування/BOM, культуру, назви заголовків через `[ScribeColumn]` і ігноровані властивості через `[ScribeIgnore]`. `ProtectFormulas()` / `SafeSpreadsheetMode()` додає апостроф на початок ризикованих текстових полів (`=`, `+`, `-`, `@`, tab, CR); вихідні об'єкти не змінюються, а ця текстова модифікація є явною й задокументованою. `CsvReader.ReadRows` – потоковий парсер; типізований `Read<T>` повертає структуровані помилки імпорту.

[Посібник CSV](https://github.com/sunmeat/scribe/blob/main/docs/uk/csv.md)

## Шаблони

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

Синтаксис заповнювачів: `{{Path}}`, `{{Path:format}}` (рядок формату .NET), `{{Path ?? default text}}`, вкладені шляхи на кшталт `{{Customer.Name}}`, регістронезалежні ключі. Розв'язуються лише шляхи властивостей; жоден C#, JavaScript, виклик рефлексії або shell-команда не виконується. Значення розміщуються за унікальними сентинелами, тому дані користувача з `{{Other}}` ніколи не розкриваються повторно. Відсутні значення типово спричиняють зрозумілу `ScribeTemplateException`; налаштуйте `OnMissingValue(MissingValueBehavior.Empty | KeepPlaceholder)`. `Format(key, formatter)` додає власний форматувальник. Шаблони – це DOCX-файли; розширення виходу `.docx`, `.pdf`, `.html` або `.md` вибирає пряме збереження чи структурну конвертацію через `WordDocumentReader`.

```csharp
await Scribe.Template("certificate.docx")
    .GenerateManyAsync(students, outputDirectory: "./certificates");

await Scribe.Template("certificate.docx")
    .GenerateManyAsync(students, options =>
    {
        options.OutputDirectory = "./certificates";
        options.FileName = student => $"certificate-{student.Id}.pdf";
        options.MaxConcurrency = 4;
    });
```

Пакетна генерація ізолює кожен документ у свіжому редакторі, обмежує паралельність (1–32), підтримує прогрес і скасування, збирає часткові результати/помилки для кожного елемента й відхиляє імена файлів із каталогами, `..`, диском або недопустимими роздільниками. Обхід шляхів через імена отримувачів неможливий; типове ім'я файлу – `document-0001.docx`.

[Посібник шаблонів](https://github.com/sunmeat/scribe/blob/main/docs/uk/templates.md)

## Сертифікати

```csharp
Scribe.Certificate()
    .Recipient("Олена Коваленко")
    .Title("Certificate of Completion")
    .Course("AI & Digital Skills")
    .Issuer("Example Academy")
    .Instructor("Oleksandr Zahoruiko")
    .IssuedOn(DateTime.Today)
    .CertificateId(certificateId)
    .QrCode(verificationUrl)
    .Logo("logo.png")
    .Theme(CertificateTheme.Elegant)
    .Save("certificate.pdf");
```

Теми: `Academic`, `Classic`, `Modern`, `Elegant`, `Minimal`, `Gold`, `Botanical`, `Technology`, `DarkLuxury`. Підтримуються книжковий/альбомний макет, отримувач/заголовок/курс/видавець/викладач/дата/ідентифікатор, опис, логотип, надане користувачем зображення підпису (візуальний підпис, **не** криптографічний цифровий підпис) і QR-код. QR-код містить саме наданий вами URL або ідентифікатор; Scribe не розміщує службу перевірки й не заявляє автентичність. Вбудовані формулювання англійською або українською через `.Language("en" | "uk")` або `Scribe.Templates.Certificate(language)`.

[Посібник сертифікатів і рахунків](https://github.com/sunmeat/scribe/blob/main/docs/uk/invoices-certificates.md)

## Рахунки

```csharp
Scribe.Invoice()
    .Number("INV-2026-001")
    .Seller(seller)
    .Customer(customer)
    .Currency("EUR")
    .Items(items)
    .DueDate(dueDate)
    .Save("invoice.pdf");
```

Елементи – записи `ScribeInvoiceItem` (опис, кількість, ціна за одиницю, явний відсоток знижки, явний відсоток податку). Уся грошова арифметика використовує `decimal`; `Calculate()` повертає чисту суму рядка, знижку, оподатковувану суму, податок, підсумок рядка, проміжний підсумок, податок і загальну суму. Типове округлення – `MidpointRounding.AwayFromZero`, налаштовується через `.Rounding(...)` і `.DecimalPlaces(0..4)`. Scribe ніколи не вигадує податкові ставки чи реквізити компаній. `Save("invoice.xlsx" | "invoice.csv" | "invoice.json" | ...)` експортує відформатовану книгу рахунку, CSV позицій, структурований JSON або будь-який формат документного рендерера. Seller/Customer приймають `ScribeParty` з адресою/email/телефоном/податковим ID або простий рядок з іменем.

[Посібник сертифікатів і рахунків](https://github.com/sunmeat/scribe/blob/main/docs/uk/invoices-certificates.md)

## Звіти

```csharp
Scribe.Report()
    .Title("Sales Overview")
    .Subtitle("November 2026")
    .Metric("Revenue", revenue)
    .Metric("Orders", orderCount)
    .Metric("Customers", customerCount)
    .Chart(chart)
    .Table(orders)
    .Summary(summary)
    .Save("sales-report.pdf");
```

`ReportBuilder` обгортає універсальну модель документа: груповані KPI-метрики, діаграми, типізовані таблиці, пошукові HTML-таблиці, абзаци, списки, зображення, теми, водяні знаки й номери сторінок. Той самий звіт можна експортувати в PDF, DOCX, HTML або Markdown. Таблиці підтримують формати й вирівнювання за стовпцями, чергування рядків, межі, підписи й текст для порожньої таблиці. Рендерер повідомляє про інтерактивні можливості, не підтримувані у статичних форматах.

[Посібник звітів](https://github.com/sunmeat/scribe/blob/main/docs/uk/reports.md) · [Теми](https://github.com/sunmeat/scribe/blob/main/docs/uk/themes.md)

## Діаграми

```csharp
var chart = Scribe.Chart()
    .Title("Monthly Revenue")
    .Bar(months, revenue)
    .ShowLegend()
    .ShowValues()
    .Theme(ChartTheme.Modern);

document.Chart(chart);
presentation.Chart(chart);
```

Реалізовані види: вертикальні стовпці, горизонтальні смуги, груповані й стекові смуги, лінійні, площинні (стекові площини малюються сегментами), кругові, кільцеві й точкові діаграми. SVG – векторний; PNG растеризується SkiaSharp із вибраним масштабом. Пропущені значення (`null`) створюють проміжки й ніколи не вигадуються; NaN/Infinity відхиляються; кругові/кільцеві відхиляють від'ємні значення. HTML вбудовує SVG безпосередньо з підказками через `<title>`. PDF/Word/PPTX у цьому релізі використовують растрові PNG-знімки; нативні редаговані діаграми Excel/PowerPoint і нативний chart XML **не реалізовано** (PPTX дає попередження або PNG у режимі Fallback; XLSX повідомляє блоки діаграм як непідтримувані). Діаграми в PDF також растрові; Scribe не заявляє векторний PDF-вивід діаграм.

[Посібник із діаграм, штрихкодів і зображень](https://github.com/sunmeat/scribe/blob/main/docs/uk/charts.md)

## Теми

Вбудовані теми: `Default`, `Modern`, `Minimal`, `Corporate`, `Academic`, `Elegant`, `Classic`, `Nord`, `Dracula`, `Dark`, `Monochrome`, `Pastel`, `Newspaper`, `Botanical`, `Luxury`, `Technology`, `Colorful` і `Custom`. Також можна використовувати записи можливостей `ScribeFormats` для вибору форматів.

```csharp
var theme = ScribeTheme.Create()
    .PrimaryColor("#6366F1")
    .AccentColor("#EC4899")
    .TextColor("#1F2937")
    .BackgroundColor("#FFFFFF")
    .HeadingFont("Noto Sans")
    .BodyFont("Noto Sans")
    .Build();

Scribe.Document()
    .Theme(theme)
    .Title("Research Report")
    .Save("research.pdf");
```

Теми визначають кольори, сімейства шрифтів заголовків/тіла, базовий розмір шрифту, висоту рядка, відступи абзаців/секцій, кольори заголовків і чергування рядків таблиць, кольори поверхні коду та палітри діаграм. Колір ніколи не є єдиним носієм інформації: таблиці мають заголовки, діаграми – підписи/легенду, а попередження – коди. Теми – незмінні записи, розширювані виразами `with`; готові набори доступні як статичні властивості.

[Теми й стилі](https://github.com/sunmeat/scribe/blob/main/docs/uk/themes.md)

## Unicode і шрифти

Модель зберігає весь текст як .NET-рядки UTF-16, а експорт використовує UTF-8 для HTML, Markdown, CSV і JSON. Тести перевіряють українські `І і Ї ї Є є Ґ ґ`, французькі `Élodie façade`, `Олена`, інший кирилічний текст і HTML-екранування.

- **PDF:** упакована сім'я DejaVu Sans вбудовується й підмножується PDFsharp; покриття латиниці, грецької, кирилиці, івриту й арабської залежить від шрифту. Без складної форми скриптів чи bidi. Шрифти можна зареєструвати через `ScribePdfFonts.Register(family, regular, bold, italic, boldItalic)`. Для скриптів поза упакованими шрифтами (наприклад більшість CJK) очікуйте відсутні глифи, якщо не надасте власний TTF.
- **DOCX/XLSX/PPTX:** задайте назви сімейств шрифтів; шрифти надає переглядач. Вбудовування шрифтів у Office-вивід не реалізовано. Headless Linux і Docker не потребують Office для генерації.
- **HTML:** використовує CSS-стеки шрифтів; самодостатнє текстове відображення залежить від переглядача.
- **Зображення:** PNG і JPEG вбудовуються напряму в Office; PNG додатково в PDF; інші растрові формати перетворюються на PNG через SkiaSharp. GIF використовує перший кадр. SVG-зображення відхиляються як небезпечні для вбудованих блоків; мережевого завантаження зображень немає.
- Ліцензійне повідомлення PDF-шрифтів упаковане; DejaVu – дозвільна (Bitstream Vera + Arev).

[Посібник Unicode і шрифтів](https://github.com/sunmeat/scribe/blob/main/docs/uk/unicode.md)

## Конвертація документів

```csharp
var result = await Scribe.ConvertAsync("document.md", "document.pdf");
if (!result.Success)
{
    Console.WriteLine(result.Error);
}
Console.WriteLine($"{result.SourceFormat} -> {result.DestinationFormat}: {result.Duration}");
bool supported = Scribe.CanConvert(ScribeFormat.Docx, ScribeFormat.Pdf);
```

Реалізовані пари структурної конвертації:

- Markdown → PDF, DOCX, HTML, Markdown.
- CSV/TSV → XLSX, PDF, DOCX, HTML, Markdown, CSV, TSV.
- XLSX → CSV, TSV, HTML, Markdown, PDF, DOCX, XLSX (багатоаркушевий експорт стає заголовками + таблицями; CSV бере перший аркуш із попередженням про інші).
- DOCX → PDF, HTML, Markdown, DOCX (лише структура тексту/заголовків/таблиць; зображення й складні конструкції пропускаються з попередженнями).

У 1.0.0 немає PDF→DOCX/XLSX, DOCX→XLSX, суто зображувальної конвертації, OCR або зовнішнього рушія конвертації. `ConversionResult` містить формати джерела/призначення, успіх, попередження, непідтримувані елементи, втрати форматування, зовнішній рушій (null), тривалість, шлях виходу й помилку. Конвертація ніколи не перезаписує джерело, якщо шляхи джерела й призначення збігаються.

[Посібник з конвертації](https://github.com/sunmeat/scribe/blob/main/docs/uk/conversion.md)

## Обробка документів

Реалізовано читання/обробку: Excel XLSX → `ScribeWorkbook` і типізовані рядки; Word DOCX → модель документа з форматованим текстом/таблицями й пасивне вилучення тексту; Markdown → документ Scribe; потоковий парсер CSV/TSV і типізований імпорт; експорт пласких табличних колекцій і даних рахунку в JSON, XLSX або CSV; попередня перевірка ZIP-пакетів і виявлення макросів. Не реалізовано: загальний API інспекції документів, API вилучення тексту PDF (PdfPig нині є лише тестовою залежністю; вилучення PDF не надається як API Scribe), вилучення зображень, маніпуляції PDF, рендеринг попереднього перегляду = `Scribe.RenderAsync` немає у 1.0.0.

[Архітектура й дорожня карта](https://github.com/sunmeat/scribe/blob/main/docs/uk/architecture.md)

## Доступні пакети

**Один пакет містить усю функціональність 1.0.0:** `Sunmeat.Scribe.1.0.0.nupkg` (і `Sunmeat.Scribe.1.0.0.snupkg` із символами SourceLink). Інших пакетів Scribe немає й вони не потрібні.

Модульні вихідні проєкти залишаються окремими для зручності супроводу, але їхні збірки постачаються всередині цього пакета в `lib/net8.0`, `lib/net9.0`, `lib/net10.0` і `lib/net11.0`. Кожна тека TFM містить збірки модулів, їхню XML-документацію та головну `Sunmeat.Scribe.dll`; пакет також містить README, LICENSE, THIRD-PARTY-NOTICES, логотип і повідомлення про ліцензію DejaVu. Внутрішні збірки модулів **не є** окремими NuGet-пакетами й не згадуються як залежності пакета.

| Збірка модуля (всередині єдиного пакета) | Призначення |
| --- | --- |
| `Sunmeat.Scribe` | Fluent-фасад, точки входу `Scribe.*`, хелпери конвертації. |
| `Sunmeat.Scribe.Core` | Моделі, будівельники, теми, діагностика, реєстр експортерів і захисні механізми. |
| `Sunmeat.Scribe.Pdf` | PDF-рендерер із вбудованими шрифтами DejaVu. |
| `Sunmeat.Scribe.Word` | DOCX-рендерер, редактор, читач і вилучення тексту. |
| `Sunmeat.Scribe.Excel` | XLSX-рендерер і читач/імпортер. |
| `Sunmeat.Scribe.PowerPoint` | PPTX-рендерер. |
| `Sunmeat.Scribe.Html` | Автономні HTML-звіти. |
| `Sunmeat.Scribe.Markdown` | Експорт та імпорт Markdown. |
| `Sunmeat.Scribe.Csv` | Експорт, імпорт і потокова обробка CSV/TSV. |
| `Sunmeat.Scribe.Charts` | Рушій діаграм SVG/PNG. |
| `Sunmeat.Scribe.Barcodes` | QR-коди й лінійні штрихкоди. |
| `Sunmeat.Scribe.Templates` | Безпечні DOCX-шаблони й пакетна генерація. |

Інших NuGet-пакетів Scribe (додаткові пакети форматів, метапакет "All", CLI, DI чи ASP.NET Core-хелпери, OCR або адаптери зовнішніх рушіїв) у 1.0.0 немає.

## Інтеграція з ASP.NET Core

Окремого пакета-адаптера ASP.NET Core немає; використовуйте єдиний пакет `Sunmeat.Scribe` і повертайте згенерований документ із кінцевої точки через стандартний `Results.File`:

```csharp
app.MapGet("/reports/students", (IStudentReportService reports) =>
{
    byte[] pdf = reports.CreatePdf();
    return Results.File(pdf, "application/pdf", "students.pdf");
})
.RequireAuthorization();
```

Для великих файлів записуйте у тимчасовий потік або повертайте `FileStreamResult` після автентифікації користувача; ніколи не передавайте довільні шляхи із запиту в API шаблонів чи документів. Будівельники Scribe легкі й типово не реєструються в DI; контейнер DI не потрібен. Власний `IScribeRenderer` можна зареєструвати глобально для процесу через `Scribe.Create(options => options.AddRenderer(new MyRenderer()))`.

## Безпека

- XML-зовнішні сутності/розширення сутностей: Open XML SDK і Markdig розбирають без виконання DTD; raw HTML у Markdown вилучається.
- ZIP-пакети: `ScribePackageGuard` перевіряє кількість записів, заявлені розміри кожного запису й загальний розмір, коефіцієнт стиснення та шляхи обходу каталогів до розбору.
- Макроси, OLE-об'єкти, вбудований виконуваний вміст, JavaScript чи shell-команди не виконуються. Пакети Word із макросами відхиляються для редагування; макроси повідомляються в попередженнях перевірки/імпорту.
- Захист від CSV-формул опційний (`ProtectFormulas()`) і задокументований як зміна тексту. Рядки XLSX, що починаються з символів формул, лишаються inline-рядками; для збереження формули потрібен `SetFormula`, а його захист відхиляє зовнішні посилання на книги, DDE-подібні виклики й конструкції WEBSERVICE/RTD.
- HTML-екранування й екранування атрибутів застосовуються до всього тексту користувача; посилання зі схемами, відмінними від http/https/mailto/tel/#anchor, перетворюються на простий текст; raw HTML не приймається з недовірених даних.
- Обхід шляхів у пакетних іменах файлів відхиляється; завантаження зображень лише локальне з обмеженнями байтів/розмірів/пікселів; SVG відхиляється; жодних мережевих запитів, аналітики, телеметрії чи прихованих метаданих не додається. Метадані документа записуються лише з заданих вами значень (PDFsharp додає власні рядки Producer/Creator як інструментальні метадані PDF; Scribe не додає імені автора чи локального шляху).
- Вирази шаблонів обмежені шляхами властивостей, рядками формату й значеннями за замовчуванням; рекурсію/ін'єкцію через дані унеможливлено етапними сентинелами.
- Атомарний запис означає, що невдалий рендеринг не пошкоджує наявний цільовий файл.

Це не гарантія проти кожного шкідливого документа. Див. [SECURITY.md](https://github.com/sunmeat/scribe/blob/main/SECURITY.md) і [посібник з безпеки](https://github.com/sunmeat/scribe/blob/main/docs/uk/security.md).

## Ліцензування

Sunmeat.Scribe ліцензовано за MIT. Залежності вибрано з дозвільними умовами, придатними для комерційного використання: PDFsharp **6.2.4** (MIT; 6.5.x використовує AGPL-3.0-only і навмисно уникається), Open XML SDK (MIT), Markdig (BSD-2-Clause), SkiaSharp (MIT), ZXing.Net (Apache-2.0), шрифти DejaVu (дозвільна Bitstream Vera/Arev). Лише тестові пакети: PdfPig (Apache-2.0), xUnit (Apache-2.0), Microsoft.NET.Test.Sdk/coverlet (MIT). Жодних залежностей QuestPDF, iText, ClosedXML, EPPlus, NPOI, Syncfusion чи Aspose не використано. Див. [THIRD-PARTY-NOTICES.md](https://github.com/sunmeat/scribe/blob/main/THIRD-PARTY-NOTICES.md) і [docs/uk/licensing.md](https://github.com/sunmeat/scribe/blob/main/docs/uk/licensing.md).

## Продуктивність і обмеження

Scribe створено для детермінованих збірок, кешування об'єктів рендерингу в межах одного проходу, потокової обробки CSV/TSV, обмеженої паралельності пакетів і низьковартісної верстки тексту. PDF/Word/PowerPoint-документи повністю складаються або растеризують діаграми; справді потоковими до обмеженої пам'яті є лише CSV/TSV та експорт `IAsyncEnumerable` у CSV. Для бенчмарків потрібен окремий проєкт `Sunmeat.Scribe.Benchmarks`; результати не наводяться, якщо вони не виконані фактично; див. [docs/uk/benchmarks.md](https://github.com/sunmeat/scribe/blob/main/docs/uk/benchmarks.md). Жодні порівняння продуктивності не вигадано в цьому README.

Інші обмеження: без шифрування/підписів PDF; без нативного chart XML Office; без складної bidi/форми скриптів; TOC DOCX потребує оновлення полів; сумісність з Office перевірено лише настільки, наскільки записано в документації; шрифти для PDF можуть потребувати реєстрації; максимальні обмеження задокументовано в коді (`ScribeLimits`, ліміти ZIP, ліміти Excel). Сумісність із Microsoft Office і LibreOffice не припускається: перевірено лише результати, записані в [docs/uk/compatibility.md](https://github.com/sunmeat/scribe/blob/main/docs/uk/compatibility.md).

## Галерея документів

Генератор галереї використовує сам Scribe на синтетичних даних. Він створює справжні PDF, DOCX, XLSX, PPTX, HTML і Markdown.

```shell
dotnet run --project examples/GalleryGenerator -c Release -- ./examples/gallery/out
```

Див. [галерею](https://github.com/sunmeat/scribe/blob/main/docs/uk/gallery.md) і [знімки екрана](https://github.com/sunmeat/scribe/blob/main/docs/screenshots/) з фактично згенерованих прикладів.

## Архітектура й участь у проєкті

Рішення розділяє незмінну формат-нейтральну модель, fluent-композицію, контракти/можливості рендерерів, форматні рушії та модулі обробки. Див. [docs/uk/architecture.md](https://github.com/sunmeat/scribe/blob/main/docs/uk/architecture.md), [CONTRIBUTING.md](https://github.com/sunmeat/scribe/blob/main/CONTRIBUTING.md) і [docs/uk/custom-renderers.md](https://github.com/sunmeat/scribe/blob/main/docs/uk/custom-renderers.md). Повні виконувані приклади містяться в `examples/GalleryGenerator` і збираються рішенням; короткі фрагменти README використовують ілюстративні змінні (`students`, `statistics`, `data`, `chartData`), які представляють ваші дані. Будь ласка, підтримуйте відповідність README і коду.

## Екосистема Sunmeat

Scribe є частиною відкритої екосистеми .NET від Sunmeat.

| Бібліотека | Призначення | NuGet / Статус |
| --- | --- | --- |
| [Sunmeat.Prism](https://github.com/sunmeat/prism) | Серіалізація та перетворення форматів | [NuGet](https://www.nuget.org/packages/Sunmeat.Prism) |
| [Sunmeat.Pulse](https://github.com/sunmeat/pulse) | Структуроване логування | [NuGet](https://www.nuget.org/packages/Sunmeat.Pulse) |
| [Sunmeat.Nexus](https://github.com/sunmeat/nexus) | HTTP-запити та взаємодія з API | [NuGet](https://www.nuget.org/packages/Sunmeat.Nexus) |
| [Sunmeat.Lens](https://github.com/sunmeat/lens) | Аналіз коду та візуалізація архітектури | [NuGet](https://www.nuget.org/packages/Sunmeat.Lens) · [Roslyn](https://www.nuget.org/packages/Sunmeat.Lens.Roslyn) · [Raster](https://www.nuget.org/packages/Sunmeat.Lens.Raster) |
| [Sunmeat.Guard](https://github.com/sunmeat/guard) | Валідація та перевірка аргументів | [NuGet](https://www.nuget.org/packages/Sunmeat.Guard) |
| [Sunmeat.Diff](https://github.com/sunmeat/diff) | Порівняння даних і патчі | [NuGet](https://www.nuget.org/packages/Sunmeat.Diff) |
| [Sunmeat.Morph](https://github.com/sunmeat/morph) | Зіставлення та перетворення об’єктів | [NuGet](https://www.nuget.org/packages/Sunmeat.Morph) |
| [Sunmeat.Forge](https://github.com/sunmeat/forge) | Синтетичні та тестові дані | [NuGet](https://www.nuget.org/packages/Sunmeat.Forge) |
| [Sunmeat.Signal](https://github.com/sunmeat/signal) | Багатоканальні сповіщення | [NuGet](https://www.nuget.org/packages/Sunmeat.Signal) · [Extensions.DependencyInjection](https://www.nuget.org/packages/Sunmeat.Signal.Extensions.DependencyInjection) |
| [Sunmeat.Vault](https://github.com/sunmeat/vault) | Криптографія та зберігання секретів | [NuGet](https://www.nuget.org/packages/Sunmeat.Vault) |
| [Sunmeat.Portal](https://github.com/sunmeat/portal) | Файлові системи, сховища та резервні копії | [NuGet](https://www.nuget.org/packages/Sunmeat.Portal/) |
| [Sunmeat.Scribe](https://github.com/sunmeat/scribe) **(цей проєкт)** | Створення та обробка документів | 1.0.0: вихідний код і локальні пакети підготовлено; публікація в NuGet очікується |
| [Sunmeat.Flux](https://github.com/sunmeat/flux) | Внутрішньопроцесний Mediator, CQRS та Event Bus | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Flux/) |
| [Sunmeat.Synapse](https://github.com/sunmeat/synapse) | Єдиний API для хмарних і локальних ШІ-моделей, маршрутизація та контроль витрат | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Synapse/) |

[Усі опубліковані пакети](https://www.nuget.org/profiles/sunmeat) · [Сайт екосистеми](https://sunmeat.dev/dotnet)

Scribe 1.0.0 не має обов’язкової залежності від жодного іншого продукту Sunmeat; інтеграційні адаптери (Prism/Pulse/Guard/Diff/Morph/Forge/Lens/Signal/Vault/Nexus/Portal/Flux/Synapse) не входять до 1.0.0. Статус публікації належить кожному окремому проєкту Sunmeat і відображений у стовпці NuGet.

[Підтримати екосистему](https://sunmeat.dev/support)

---

## ❤️ Підтримайте проєкт

Sunmeat.Scribe – безкоштовне програмне забезпечення
з відкритим вихідним кодом, яке створює та підтримує
незалежний розробник.

Якщо Scribe заощаджує ваш час, спрощує створення
документів або допомагає перетворювати ваші ідеї
та дані на красиві документи, ви можете підтримати
його подальший розвиток.

Створення та підтримка безкоштовних інструментів
для розробників потребують часу, зусиль,
допитливості та ресурсів.

Ваша підтримка допомагає фінансувати:

- Нові формати документів і засоби рендерингу.
- Покращення підтримки PDF, Word, Excel і PowerPoint.
- Красиві шаблони документів та теми оформлення.
- Типографіку й підтримку різних мов світу.
- Оптимізацію продуктивності.
- Покращення безпеки й автоматизовані тести.
- Документацію, приклади та навчальні матеріали.
- Довгострокову підтримку та сумісність.
- Інфраструктуру розробки й ресурси для тестування.
- Інструменти розробки та підписки на сервіси
  штучного інтелекту, зокрема ChatGPT.
- Нові відкриті .NET-бібліотеки для спільноти.

Кожен внесок, незалежно від його розміру, має значення.

Навіть невеликий донат може допомогти перетворити
наступну ідею на ще один безкоштовний інструмент
для розробників.

Якщо ця бібліотека заощадила вам годину,
ви можете допомогти розробникові створити наступну.

[![Підтримати розробку](https://img.shields.io/badge/Support_development-EA4AAA?style=for-the-badge&logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)

[![Patreon](https://img.shields.io/badge/Patreon-000000?style=for-the-badge&logo=patreon&logoColor=white)](https://www.patreon.com/sunmeat)
[![Monobank](https://img.shields.io/badge/Monobank-181717?style=for-the-badge&logoColor=white)](https://send.monobank.ua/2YRyvEGWAn)

Фінансова підтримка є цілком добровільною.

Sunmeat.Scribe залишається безкоштовним
програмним забезпеченням із відкритим кодом.
Без платного розблокування функцій.
Без обов'язкових підписок.
Без реклами у створених вами документах.

Ви також можете підтримати проєкт, поставивши зірочку
на GitHub, повідомивши про помилки, долучившись
до розробки або розповівши про Scribe іншим розробникам.

[![Star on GitHub](https://img.shields.io/badge/Star_on_GitHub-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/sunmeat/scribe)
[![Developer website](https://img.shields.io/badge/sunmeat.dev-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://sunmeat.dev/)

---

**Створено з допитливістю. Відкрито для спільноти.**

Copyright © 2026 Oleksandr Zahoruiko · [sunmeat.dev](https://sunmeat.dev/)
