using System.Globalization;
using System.Text.Json;

namespace Sunmeat.Scribe;

/// <summary>Postal party information for invoices and receipts.</summary>
public sealed record ScribeParty
{
    public string Name { get; init; } = string.Empty;

    public string? AddressLine1 { get; init; }

    public string? AddressLine2 { get; init; }

    public string? City { get; init; }

    public string? PostalCode { get; init; }

    public string? Country { get; init; }

    public string? Email { get; init; }

    public string? Phone { get; init; }

    public string? TaxId { get; init; }

    /// <summary>Free-form additional line such as a registration number supplied by the user.</summary>
    public string? RegistrationNumber { get; init; }

    public static implicit operator ScribeParty(string name) => new() { Name = name ?? string.Empty };
}

/// <summary>One invoice line item. Percent values are explicit; Scribe never invents tax rates.</summary>
public sealed record ScribeInvoiceItem
{
    public string Description { get; init; } = string.Empty;

    public decimal Quantity { get; init; } = 1;

    public decimal UnitPrice { get; init; }

    /// <summary>Discount percentage from 0 to 100.</summary>
    public decimal DiscountPercent { get; init; }

    /// <summary>Tax percentage supplied by the user. Use 0 for no tax.</summary>
    public decimal TaxRatePercent { get; init; }
}

/// <summary>Calculated invoice line amounts.</summary>
public sealed record ScribeInvoiceLine
{
    public string Description { get; init; } = string.Empty;

    public decimal Quantity { get; init; }

    public decimal UnitPrice { get; init; }

    public decimal Net { get; init; }

    public decimal Discount { get; init; }

    public decimal TaxableAmount { get; init; }

    public decimal Tax { get; init; }

    public decimal Total { get; init; }
}

/// <summary>Complete invoice calculation result using decimal arithmetic and explicit rounding.</summary>
public sealed record ScribeInvoiceTotals
{
    public IReadOnlyList<ScribeInvoiceLine> Lines { get; init; } = [];

    public decimal Subtotal { get; init; }

    public decimal DiscountTotal { get; init; }

    public decimal TaxableSubtotal { get; init; }

    public decimal TaxTotal { get; init; }

    public decimal GrandTotal { get; init; }

    public int DecimalPlaces { get; init; } = 2;

    public MidpointRounding Rounding { get; init; } = MidpointRounding.AwayFromZero;
}

/// <summary>Fluent invoice generator with deterministic decimal calculations and multi-format export.</summary>
public sealed class InvoiceBuilder
{
    private readonly List<ScribeInvoiceItem> _items = [];
    private ScribeParty? _seller;
    private ScribeParty? _customer;
    private string _number = string.Empty;
    private string _currency = "USD";
    private DateTimeOffset _issueDate = DateTimeOffset.Now;
    private DateTimeOffset? _dueDate;
    private decimal _taxRateOverride = -1;
    private decimal _discountOverride = -1;
    private MidpointRounding _rounding = MidpointRounding.AwayFromZero;
    private int _decimalPlaces = 2;
    private string? _paymentDetails;
    private string? _notes;
    private ScribeImage? _logo;
    private string? _qrCode;
    private ScribeTheme _theme = ScribeTheme.Modern;
    private string _title = "INVOICE";
    private CultureInfo _culture = CultureInfo.InvariantCulture;
    private string _language = "en";

    /// <summary>Selects built-in invoice wording: "en" (English) or "uk" (Ukrainian).</summary>
    public InvoiceBuilder Language(string language)
    {
        _language = string.Equals(language, "uk", StringComparison.OrdinalIgnoreCase) || string.Equals(language, "uk-UA", StringComparison.OrdinalIgnoreCase) ? "uk" : "en";
        return this;
    }

    /// <summary>Sets the document title, for example INVOICE or RECEIPT.</summary>
    public InvoiceBuilder DocumentTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        _title = title;
        return this;
    }

    public InvoiceBuilder Number(string number)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        _number = number;
        return this;
    }

    public InvoiceBuilder Seller(ScribeParty seller)
    {
        _seller = seller ?? throw new ArgumentNullException(nameof(seller));
        return this;
    }

    public InvoiceBuilder Customer(ScribeParty customer)
    {
        _customer = customer ?? throw new ArgumentNullException(nameof(customer));
        return this;
    }

    public InvoiceBuilder Currency(string currency)
    {
        if (string.IsNullOrWhiteSpace(currency) || currency.Length is < 3 or > 3 || !currency.All(char.IsAsciiLetter))
        {
            throw new ArgumentException("Currency must be a three-letter ISO 4217 code such as EUR or USD.", nameof(currency));
        }

        _currency = currency.ToUpperInvariant();
        return this;
    }

    public InvoiceBuilder IssueDate(DateTimeOffset issueDate)
    {
        _issueDate = issueDate;
        return this;
    }

    public InvoiceBuilder DueDate(DateTimeOffset dueDate)
    {
        _dueDate = dueDate;
        return this;
    }

    public InvoiceBuilder Items(IEnumerable<ScribeInvoiceItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _items.Clear();
        _items.AddRange(items);
        return this;
    }

    /// <summary>Sets a default tax rate percentage applied to items whose own TaxRatePercent is not explicitly set via ApplyDefaultTaxRate.</summary>
    public InvoiceBuilder DefaultTaxRate(decimal percent)
    {
        if (percent is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(percent), "Tax rate percentage must be between 0 and 100.");
        }

        _taxRateOverride = percent;
        return this;
    }

    /// <summary>Sets an explicit default discount percentage applied to items with zero discount.</summary>
    public InvoiceBuilder DefaultDiscount(decimal percent)
    {
        if (percent is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(percent), "Discount percentage must be between 0 and 100.");
        }

        _discountOverride = percent;
        return this;
    }

    /// <summary>Sets the rounding mode for monetary calculations (default AwayFromZero).</summary>
    public InvoiceBuilder Rounding(MidpointRounding rounding)
    {
        _rounding = rounding;
        return this;
    }

    /// <summary>Sets the number of fractional digits for monetary rounding (0-4).</summary>
    public InvoiceBuilder DecimalPlaces(int places)
    {
        if (places is < 0 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(places), "Decimal places must be between 0 and 4.");
        }

        _decimalPlaces = places;
        return this;
    }

    public InvoiceBuilder PaymentDetails(string paymentDetails)
    {
        _paymentDetails = paymentDetails;
        return this;
    }

    public InvoiceBuilder Notes(string notes)
    {
        _notes = notes;
        return this;
    }

    public InvoiceBuilder Logo(string path)
    {
        _logo = ScribeImageLoader.FromFile(path);
        return this;
    }

    public InvoiceBuilder Logo(byte[] imageData)
    {
        _logo = ScribeImageLoader.FromBytes(imageData);
        return this;
    }

    public InvoiceBuilder QrCode(string data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(data);
        _qrCode = data;
        return this;
    }

    public InvoiceBuilder Theme(ScribeTheme theme)
    {
        _theme = theme ?? throw new ArgumentNullException(nameof(theme));
        return this;
    }

    public InvoiceBuilder Culture(string cultureName)
    {
        _culture = ScribeRenderOptions.ResolveCulture(cultureName);
        return this;
    }

    /// <summary>Calculates all line amounts and totals with decimal arithmetic and the configured rounding mode.</summary>
    public ScribeInvoiceTotals Calculate()
    {
        var lines = new List<ScribeInvoiceLine>(_items.Count);
        decimal subtotal = 0, discountTotal = 0, taxableTotal = 0, taxTotal = 0, grandTotal = 0;
        foreach (var item in _items)
        {
            if (item.Quantity < 0 || item.UnitPrice < 0)
            {
                throw new ScribeValidationException("Invoice quantities and unit prices cannot be negative.");
            }

            if (item.DiscountPercent is < 0 or > 100 || item.TaxRatePercent is < 0 or > 100)
            {
                throw new ScribeValidationException("Invoice discount and tax percentages must be between 0 and 100.");
            }

            if (string.IsNullOrWhiteSpace(item.Description))
            {
                throw new ScribeValidationException("Every invoice item needs a description.");
            }

            var net = Round(item.Quantity * item.UnitPrice, _rounding, _decimalPlaces);
            var discount = Round(net * item.DiscountPercent / 100m, _rounding, _decimalPlaces);
            var taxable = net - discount;
            var tax = Round(taxable * item.TaxRatePercent / 100m, _rounding, _decimalPlaces);
            var total = taxable + tax;
            lines.Add(new ScribeInvoiceLine
            {
                Description = item.Description,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                Net = net,
                Discount = discount,
                TaxableAmount = taxable,
                Tax = tax,
                Total = total,
            });
            subtotal += net;
            discountTotal += discount;
            taxableTotal += taxable;
            taxTotal += tax;
            grandTotal += total;
        }

        return new ScribeInvoiceTotals
        {
            Lines = lines,
            Subtotal = subtotal,
            DiscountTotal = discountTotal,
            TaxableSubtotal = taxableTotal,
            TaxTotal = taxTotal,
            GrandTotal = grandTotal,
            DecimalPlaces = _decimalPlaces,
            Rounding = _rounding,
        };
    }

    private static decimal Round(decimal value, MidpointRounding mode, int places) => Math.Round(value, places, mode);

    private List<ScribeInvoiceItem> EffectiveItems()
    {
        return _items.Select(item => item with
        {
            TaxRatePercent = item.TaxRatePercent == 0 && _taxRateOverride >= 0 ? _taxRateOverride : item.TaxRatePercent,
            DiscountPercent = item.DiscountPercent == 0 && _discountOverride >= 0 ? _discountOverride : item.DiscountPercent,
        }).ToList();
    }

    public ScribeDocument Build()
    {
        if (_items.Count == 0)
        {
            throw new ScribeValidationException("An invoice needs at least one line item.");
        }

        if (_seller is null || _customer is null)
        {
            throw new ScribeValidationException("An invoice needs both seller and customer information.");
        }

        var items = EffectiveItems();
        // Calculate with effective defaults.
        var previousItems = _items.ToList();
        _items.Clear();
        _items.AddRange(items);
        var totals = Calculate();
        _items.Clear();
        _items.AddRange(previousItems);

        string Money(decimal amount) => $"{_currency} {amount.ToString("N" + _decimalPlaces.ToString(CultureInfo.InvariantCulture), _culture)}";
        var uk = _language == "uk";
        string T(string en, string ukText) => uk ? ukText : en;
        var builder = new ScribeDocumentBuilder()
            .Theme(_theme)
            .Culture(_culture)
            .PageSize(PageSize.A4)
            .Margins(44)
            .Metadata(m => m.Title($"{_title} {_number}".Trim()).Author(_seller.Name).Language(_language));
        if (_logo is not null)
        {
            builder.Image(_logo.Data, options => options.Width(96).Align(ScribeTextAlignment.Left).AltText("Seller logo"));
        }

        builder.Title($"{_title} {_number}".Trim());
        builder.Paragraph(p => p.Text($"{T("Issue date", "Дата випуску")}: {_issueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}" + (_dueDate.HasValue ? $"   ·   {T("Due date", "Термін оплати")}: {_dueDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}" : string.Empty)));
        builder.Heading(T("Parties", "Сторони"), 3);
        builder.Paragraph(p => p.Bold(T("Seller: ", "Продавець: ")).Text(FormatParty(_seller)));
        builder.Paragraph(p => p.Bold(T("Customer: ", "Покупець: ")).Text(FormatParty(_customer)));

        var table = new ScribeTable
        {
            Columns =
            [
                new ScribeTableColumn { Header = T("Description", "Опис"), Alignment = ScribeTextAlignment.Left, WidthWeight = 2.2 },
                new ScribeTableColumn { Header = T("Qty", "К-сть"), Alignment = ScribeTextAlignment.Right },
                new ScribeTableColumn { Header = T("Unit price", "Ціна"), Alignment = ScribeTextAlignment.Right },
                new ScribeTableColumn { Header = T("Discount", "Знижка"), Alignment = ScribeTextAlignment.Right },
                new ScribeTableColumn { Header = T("Tax", "Податок"), Alignment = ScribeTextAlignment.Right },
                new ScribeTableColumn { Header = T("Amount", "Вартість"), Alignment = ScribeTextAlignment.Right },
            ],
            Rows = totals.Lines.Select(line => new ScribeTableRow
            {
                Cells =
                [
                    new ScribeTableCell(line.Description),
                    new ScribeTableCell(line.Quantity.ToString("0.####", _culture)) { Alignment = ScribeTextAlignment.Right },
                    new ScribeTableCell(Money(line.UnitPrice)) { Alignment = ScribeTextAlignment.Right },
                    new ScribeTableCell(Money(line.Discount)) { Alignment = ScribeTextAlignment.Right },
                    new ScribeTableCell(Money(line.Tax)) { Alignment = ScribeTextAlignment.Right },
                    new ScribeTableCell(Money(line.Total)) { Alignment = ScribeTextAlignment.Right },
                ],
            }).ToArray(),
            ShowBorders = true,
            HeaderStyle = ScribeStyle.Bold,
        };
        builder.Heading(T("Line items", "Позиції"), 3);
        builder.Table(table);
        builder.Table(new ScribeTable
        {
            Columns =
            [
                new ScribeTableColumn { Header = T("Summary", "Підсумок"), WidthWeight = 2.2 },
                new ScribeTableColumn { Header = T("Amount", "Сума"), Alignment = ScribeTextAlignment.Right },
            ],
            Rows =
            [
                new ScribeTableRow { Cells = [new ScribeTableCell(T("Subtotal", "Проміжний підсумок")), new ScribeTableCell(Money(totals.Subtotal)) { Alignment = ScribeTextAlignment.Right }] },
                new ScribeTableRow { Cells = [new ScribeTableCell(T("Discounts", "Знижки")), new ScribeTableCell("-" + Money(totals.DiscountTotal)) { Alignment = ScribeTextAlignment.Right }] },
                new ScribeTableRow { Cells = [new ScribeTableCell(T("Tax", "Податок")), new ScribeTableCell(Money(totals.TaxTotal)) { Alignment = ScribeTextAlignment.Right }] },
                new ScribeTableRow { IsTotal = true, Cells = [new ScribeTableCell(T("Total due", "До сплати")) { Bold = true }, new ScribeTableCell(Money(totals.GrandTotal)) { Alignment = ScribeTextAlignment.Right, Bold = true }] },
            ],
            ShowBorders = true,
        });
        if (!string.IsNullOrWhiteSpace(_paymentDetails))
        {
            builder.Heading(T("Payment details", "Реквізити для оплати"), 3);
            builder.Paragraph(_paymentDetails!);
        }

        if (!string.IsNullOrWhiteSpace(_notes))
        {
            builder.Heading(T("Notes", "Примітки"), 3);
            builder.Paragraph(_notes!);
        }

        if (!string.IsNullOrWhiteSpace(_qrCode))
        {
            builder.QrCode(_qrCode!, 92);
        }

        builder.Paragraph(p => p.Italic(uk ? $"Усі суми вказано у {_currency}. Округлення: {_rounding}, знаків після коми: {_decimalPlaces}." : $"All amounts are in {_currency}. Rounding: {_rounding}, {_decimalPlaces} decimal places."));
        return builder.Build();
    }

    private static string FormatParty(ScribeParty party)
    {
        var parts = new List<string> { party.Name };
        if (!string.IsNullOrWhiteSpace(party.AddressLine1)) { parts.Add(party.AddressLine1!); }
        if (!string.IsNullOrWhiteSpace(party.AddressLine2)) { parts.Add(party.AddressLine2!); }
        var cityLine = string.Join(" ", new[] { party.PostalCode, party.City, party.Country }.Where(value => !string.IsNullOrWhiteSpace(value)));
        if (cityLine.Length > 0) { parts.Add(cityLine); }
        if (!string.IsNullOrWhiteSpace(party.Email)) { parts.Add("Email: " + party.Email); }
        if (!string.IsNullOrWhiteSpace(party.Phone)) { parts.Add("Phone: " + party.Phone); }
        if (!string.IsNullOrWhiteSpace(party.TaxId)) { parts.Add("Tax ID: " + party.TaxId); }
        if (!string.IsNullOrWhiteSpace(party.RegistrationNumber)) { parts.Add("Registration: " + party.RegistrationNumber); }
        return string.Join(", ", parts);
    }

    /// <summary>Builds an invoice document, or invoice data for JSON or a flat-items workbook for XLSX.</summary>
    public ScribeRenderResult Save(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Path.GetFullPath(path);
        if (Path.GetExtension(fullPath).Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            var directory = Path.GetDirectoryName(fullPath)!;
            Directory.CreateDirectory(directory);
            var temp = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
            try
            {
                File.WriteAllText(temp, ToJson(), new System.Text.UTF8Encoding(false));
                File.Move(temp, fullPath, true);
                return new ScribeRenderResult(ScribeFormat.Json, [], null, new FileInfo(fullPath).Length);
            }
            catch
            {
                if (File.Exists(temp)) { File.Delete(temp); }
                throw;
            }
        }

        if (Path.GetExtension(fullPath).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            var totals = Calculate();
            var seller = _seller!;
            var customer = _customer!;
            var workbook = new ExcelBuilder();
            var sheet = workbook.Sheet("Invoice");
            var row = 1;
            sheet.Cell(row, 1).SetValue(_title + " " + _number).Bold().FontSize(16);
            row += 2;
            sheet.Cell(row, 1).SetValue("Seller").Bold(); sheet.Cell(row, 2).SetValue(seller.Name); row++;
            if (!string.IsNullOrEmpty(seller.AddressLine1)) { sheet.Cell(row, 1).SetValue("Address"); sheet.Cell(row, 2).SetValue(seller.AddressLine1); row++; }
            if (!string.IsNullOrEmpty(seller.TaxId)) { sheet.Cell(row, 1).SetValue("Tax ID"); sheet.Cell(row, 2).SetValue(seller.TaxId); row++; }
            sheet.Cell(row, 1).SetValue("Customer").Bold(); sheet.Cell(row, 2).SetValue(customer.Name); row++;
            sheet.Cell(row, 1).SetValue("Currency").Bold(); sheet.Cell(row, 2).SetValue(_currency); row++;
            sheet.Cell(row, 1).SetValue("Issue date").Bold(); sheet.Cell(row, 2).SetValue(_issueDate.DateTime); sheet.Cell(row, 2).NumberFormat("yyyy-mm-dd"); row++;
            if (_dueDate.HasValue) { sheet.Cell(row, 1).SetValue("Due date").Bold(); sheet.Cell(row, 2).SetValue(_dueDate.Value.DateTime); sheet.Cell(row, 2).NumberFormat("yyyy-mm-dd"); row++; }
            row++;
            var headerRow = row;
            var headers = new[] { "Description", "Quantity", "Unit price", "Discount", "Tax", "Amount" };
            for (var c = 0; c < headers.Length; c++) { sheet.Cell(headerRow, c + 1).SetValue(headers[c]).Bold().Background(_theme.TableHeaderBackground.ToHex()).TextColor(_theme.TableHeaderText.ToHex()); }
            row++;
            foreach (var line in totals.Lines)
            {
                sheet.Cell(row, 1).SetValue(line.Description);
                sheet.Cell(row, 2).SetValue(line.Quantity);
                sheet.Cell(row, 3).SetValue(line.UnitPrice).NumberFormat("#,##0.00");
                sheet.Cell(row, 4).SetValue(line.Discount).NumberFormat("#,##0.00");
                sheet.Cell(row, 5).SetValue(line.Tax).NumberFormat("#,##0.00");
                sheet.Cell(row, 6).SetValue(line.Total).NumberFormat("#,##0.00");
                row++;
            }

            sheet.Cell(row, 5).SetValue("Subtotal").Bold(); sheet.Cell(row, 6).SetValue(totals.Subtotal).Bold().NumberFormat("#,##0.00"); row++;
            sheet.Cell(row, 5).SetValue("Tax").Bold(); sheet.Cell(row, 6).SetValue(totals.TaxTotal).Bold().NumberFormat("#,##0.00"); row++;
            sheet.Cell(row, 5).SetValue("Total due").Bold(); sheet.Cell(row, 6).SetValue(totals.GrandTotal).Bold().NumberFormat("#,##0.00");
            return workbook.Save(path);
        }

        if (Path.GetExtension(fullPath).Equals(".csv", StringComparison.OrdinalIgnoreCase) || Path.GetExtension(fullPath).Equals(".tsv", StringComparison.OrdinalIgnoreCase))
        {
            var totals = Calculate();
            var data = new ScribeTabularData(
                [
                    new ScribeTableColumn { Header = "Description", Key = "Description" },
                    new ScribeTableColumn { Header = "Quantity", Key = "Quantity" },
                    new ScribeTableColumn { Header = "UnitPrice", Key = "UnitPrice" },
                    new ScribeTableColumn { Header = "Net", Key = "Net" },
                    new ScribeTableColumn { Header = "Discount", Key = "Discount" },
                    new ScribeTableColumn { Header = "Tax", Key = "Tax" },
                    new ScribeTableColumn { Header = "Total", Key = "Total" },
                ],
                totals.Lines.Select(line => new object?[] { line.Description, line.Quantity, line.UnitPrice, line.Net, line.Discount, line.Tax, line.Total }).ToArray());
            var document = new ScribeDocumentBuilder()
                .Table(new ScribeTable
                {
                    Columns = data.Columns,
                    Rows = data.Rows.Select(values => new ScribeTableRow { Cells = values.Select(value => new ScribeTableCell(ScribeFormatting.FormatValue(value, null, _culture))).ToArray() }).ToArray(),
                })
                .Build();
            return ScribeExporter.Save(document, path);
        }

        return ScribeExporter.Save(Build(), path);
    }

    /// <summary>Serializes invoice data (header, items, calculated totals) as JSON.</summary>
    public string ToJson(bool indented = true)
    {
        var totals = Calculate();
        var payload = new
        {
            title = _title,
            number = _number,
            seller = _seller,
            customer = _customer,
            currency = _currency,
            issueDate = _issueDate,
            dueDate = _dueDate,
            items = EffectiveItems(),
            totals = new
            {
                subtotal = totals.Subtotal,
                discountTotal = totals.DiscountTotal,
                taxableSubtotal = totals.TaxableSubtotal,
                taxTotal = totals.TaxTotal,
                grandTotal = totals.GrandTotal,
                decimalPlaces = totals.DecimalPlaces,
                rounding = totals.Rounding.ToString(),
                lines = totals.Lines,
            },
            paymentDetails = _paymentDetails,
            notes = _notes,
        };
        return JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            WriteIndented = indented,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        });
    }

    public byte[] ToPdf(ScribeRenderOptions? options = null) => ScribeExporter.ToBytes(Build(), ScribeFormat.Pdf, options);

    public string ToHtml(ScribeRenderOptions? options = null) => ScribeExporter.ToString(Build(), ScribeFormat.Html, options);
}
