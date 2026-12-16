# Рахунки й сертифікати

## Рахунок

```csharp
var items = new[]
{
    new ScribeInvoiceItem { Description = "Widget", Quantity = 3, UnitPrice = 19.99m, DiscountPercent = 10, TaxRatePercent = 20 },
};

Scribe.Invoice()
    .Number("INV-2026-001")
    .IssueDate(DateTimeOffset.UtcNow)
    .Seller(new ScribeParty { Name = "Seller LLC", Email = "billing@example.test" })
    .Customer("Customer Inc")
    .Currency("EUR")
    .Items(items)
    .DueDate(DateTimeOffset.UtcNow.AddDays(14))
    .Rounding(MidpointRounding.AwayFromZero)
    .DecimalPlaces(2)
    .PaymentDetails("Bank details supplied by the seller.")
    .Notes("Thank you.")
    .Save("invoice.pdf");
```

`Calculate()` повертає `ScribeInvoiceTotals`:

- рядок: net = round(quantity × unitPrice, places, rounding); discount = round(net × DiscountPercent / 100); taxable = net − discount; tax = round(taxable × TaxRatePercent / 100); total = taxable + tax;
- subtotal = Σ net; DiscountTotal; TaxableSubtotal; TaxTotal; GrandTotal = Σ line total.

Уся арифметика — `decimal`. Типове округлення `MidpointRounding.AwayFromZero`, 2 знаки (0–4 налаштовуються). Scribe не вигадує податкових ставок і реквізитів. `.DefaultTaxRate` застосовується лише до позицій із `TaxRatePercent == 0`; `.DefaultDiscount` — аналогічно. Грошовий вивід використовує культуру будівельника (invariant типово) і код валюти (3 ASCII-літери).

`ScribeParty`: name, address lines, city, postal code, country, email, phone, tax ID, registration number. Додатково: логотип, реквізити оплати, примітки, QR-код, тема, `.DocumentTitle("RECEIPT")`.

- `.Save("invoice.pdf" | ".docx" | ".html" | ".md")`: документний вивід; `.ToPdf()`, `.ToHtml()`.
- `.Save("invoice.xlsx")`: робоча книга з реквізитами, типізованими сумами, числовими форматами й жирними підсумками.
- `.Save("invoice.csv")`/`.tsv`: пласкі позиції через CSV-рендерер.
- `.Save("invoice.json")` / `.ToJson()`: заголовки, позиції й підсумки (System.Text.Json, camelCase, UTF-8).
- `.Language("en"|"uk")`; `Scribe.Templates.Invoice(language)`/`Receipt(language)`.

Обмеження: без юридичної/податкової сертифікації, автоматичного визначення податків, мультивалютної конвертації чи платіжної інтеграції. Перевіряйте відповідність локальним вимогам.

## Сертифікат / диплом

```csharp
Scribe.Certificate()
    .Recipient("Олена Коваленко")
    .Title("Certificate of Completion")
    .Course("AI & Digital Skills")
    .Issuer("Example Academy")
    .Instructor("Oleksandr Zahoruiko")
    .IssuedOn(new DateTime(2026, 12, 16))
    .CertificateId("CERT-2026-0001")
    .QrCode("https://example.test/verify/CERT-2026-0001")
    .Logo("logo.png")
    .Theme(CertificateTheme.Elegant)
    .Save("certificate.pdf");
```

`CertificateTheme`: Academic, Classic, Modern, Elegant, Minimal, Gold, Botanical, Technology, DarkLuxury. Будівельник: `Recipient` (обов’язково), `Title` (типово "Certificate of Completion"), `Course`, `Issuer`, `Instructor`, `IssuedOn`, `CertificateId`, `QrCode(string)`, `Description`, `Logo(path|bytes)`, `Signature(path|bytes, label?)`, `Theme`, `Landscape()` типово, `Portrait()`, `Language("en"|"uk")`. Доступні `ToPdf`, `ToBytes(format)`, `ToHtml`, `Save`, `SaveAsync`.

QR кодує саме наданий URL/ідентифікатор; служба перевірки не хоститься й автентичність не заявляється. Підпис-зображення — візуальний підпис, не криптографічний цифровий підпис. Декоративні рамки, довільна типографіка поза шрифтами теми й окремий API пакетних сертифікатів відсутні; для персоналізованих DOCX-сертифікатів використовуйте `Scribe.Template`/пакетну генерацію.
