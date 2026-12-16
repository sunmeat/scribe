namespace Sunmeat.Scribe;

/// <summary>Localized entry points for built-in document templates. All builders stay fully editable through the public API.</summary>
public static class ScribeTemplates
{
    /// <summary>Languages supported by the built-in template wording.</summary>
    public static IReadOnlyList<string> Languages { get; } = ["en", "uk"];

    /// <summary>Creates an invoice builder with localized labels.</summary>
    public static InvoiceBuilder Invoice(string language = "en")
        => new InvoiceBuilder().Language(language).DocumentTitle(IsUkrainian(language) ? "РАХУНОК" : "INVOICE");

    /// <summary>Creates a receipt builder with localized labels; fill in the supplied items and parties.</summary>
    public static InvoiceBuilder Receipt(string language = "en")
        => new InvoiceBuilder().Language(language).DocumentTitle(IsUkrainian(language) ? "КВИТАНЦІЯ" : "RECEIPT");

    /// <summary>Creates a certificate builder with localized wording.</summary>
    public static CertificateBuilder Certificate(string language = "en")
        => new CertificateBuilder().Language(language).Title(IsUkrainian(language) ? "Сертифікат про завершення" : "Certificate of Completion");

    /// <summary>Creates a diploma builder with localized wording.</summary>
    public static CertificateBuilder Diploma(string language = "en")
        => new CertificateBuilder().Language(language).Title(IsUkrainian(language) ? "Диплом" : "Diploma");

    /// <summary>Creates a report builder; labels are supplied by the caller in the selected language.</summary>
    public static ReportBuilder Report(string language = "en")
        => new ReportBuilder().Culture(IsUkrainian(language) ? "uk-UA" : "en-US");

    private static bool IsUkrainian(string language) => string.Equals(language, "uk", StringComparison.OrdinalIgnoreCase) || string.Equals(language, "uk-UA", StringComparison.OrdinalIgnoreCase);
}
