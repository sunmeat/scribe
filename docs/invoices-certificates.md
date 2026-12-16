# Invoices and certificates

## Invoice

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

`InvoiceBuilder.Calculate()` returns `ScribeInvoiceTotals`:

- per line: net = round(quantity × unitPrice, places, rounding); discount = round(net × DiscountPercent / 100); taxable = net − discount; tax = round(taxable × TaxRatePercent / 100); total = taxable + tax;
- subtotal = sum(net); discount total; taxable subtotal; tax total; grand total = sum(line total).

All arithmetic uses `decimal`. Default rounding is `MidpointRounding.AwayFromZero`, default places 2 (0–4 configurable). Scribe never invents tax rates or seller/customer details. `.DefaultTaxRate(percent)` applies only to items with `TaxRatePercent == 0`; `.DefaultDiscount(percent)` similarly only where `DiscountPercent == 0`. Monetary display uses the builder culture (default invariant) and currency code (must be 3 ASCII letters).

Other features: seller/customer `ScribeParty` fields (address lines, city, postal code, country, email, phone, tax ID, registration number), optional logo image, payment details, notes, QR code, theme, `.DocumentTitle("RECEIPT")` for receipts.

Outputs:

- `.Save("invoice.pdf" | ".docx" | ".html" | ".md")` / `.ToPdf()` / `.ToHtml()`: formatted document through the universal model.
- `.Save("invoice.xlsx")`: native workbook with header info, typed item amounts, number formats and bold totals.
- `.Save("invoice.csv")` or `.csv` line-item export: flat rows via CSV renderer; `.tsv` also possible.
- `.Save("invoice.json")` / `.ToJson()`: headers, items, and calculated totals as UTF-8 JSON (System.Text.Json, camelCase).
- `.Language("en" | "uk")` localizes built-in labels; `Scribe.Templates.Invoice(language)` / `Receipt(language)` provide localized builders.

Limitations: no legal/tax compliance claim, no automatic tax determination, no multi-currency conversion, no payment processing. Ensure your invoice format meets local requirements.

## Certificate / diploma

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

`CertificateTheme`: Academic, Classic, Modern, Elegant, Minimal, Gold, Botanical, Technology, DarkLuxury. Builder: `Recipient` (required), `Title` (default "Certificate of Completion"), `Course`, `Issuer`, `Instructor`, `IssuedOn`, `CertificateId`, `QrCode(string)`, `Description`, `Logo(path|bytes)`, `Signature(path|bytes, label?)`, `Theme`, `Landscape()` default, `Portrait()`, `Language("en"|"uk")`. `ToPdf`, `ToBytes(format)`, `ToHtml`, `Save`, `SaveAsync` are available.

The QR code encodes exactly the user-supplied URL or identifier; no verification service is hosted and no authenticity is claimed. A signature image is a visual signature and not a cryptographic digital signature. Decorative page borders, custom typography beyond theme fonts and certificate batch are not separate APIs; use `Scribe.Template` / batch generation for personalized DOCX-based certificates.
