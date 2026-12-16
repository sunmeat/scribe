using System.Globalization;

namespace Sunmeat.Scribe;

/// <summary>Visual theme presets for generated certificates.</summary>
public enum CertificateTheme
{
    Academic,
    Classic,
    Modern,
    Elegant,
    Minimal,
    Gold,
    Botanical,
    Technology,
    DarkLuxury,
}

/// <summary>Fluent certificate and diploma composer built on the universal document model.</summary>
public sealed class CertificateBuilder
{
    private string? _recipient;
    private string _title = "Certificate of Completion";
    private string? _course;
    private string? _issuer;
    private string? _instructor;
    private DateTimeOffset? _issuedOn;
    private string? _certificateId;
    private string? _verificationUrl;
    private string? _description;
    private ScribeImage? _logo;
    private ScribeImage? _signature;
    private string? _signatureLabel;
    private CertificateTheme _certificateTheme = CertificateTheme.Elegant;
    private bool _landscape = true;
    private string _language = "en";

    /// <summary>Selects built-in certificate wording: "en" (English) or "uk" (Ukrainian).</summary>
    public CertificateBuilder Language(string language)
    {
        _language = string.Equals(language, "uk", StringComparison.OrdinalIgnoreCase) || string.Equals(language, "uk-UA", StringComparison.OrdinalIgnoreCase) ? "uk" : "en";
        return this;
    }

    public CertificateBuilder Recipient(string recipientName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientName);
        _recipient = recipientName;
        return this;
    }

    public CertificateBuilder Title(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        _title = title;
        return this;
    }

    public CertificateBuilder Course(string course)
    {
        _course = course;
        return this;
    }

    public CertificateBuilder Issuer(string issuer)
    {
        _issuer = issuer;
        return this;
    }

    public CertificateBuilder Instructor(string instructor)
    {
        _instructor = instructor;
        return this;
    }

    public CertificateBuilder IssuedOn(DateTime issuedOn) => IssuedOn(new DateTimeOffset(issuedOn));

    public CertificateBuilder IssuedOn(DateTimeOffset issuedOn)
    {
        _issuedOn = issuedOn;
        return this;
    }

    public CertificateBuilder CertificateId(string certificateId)
    {
        _certificateId = certificateId;
        return this;
    }

    /// <summary>Adds a QR code that encodes the supplied verification URL or identifier verbatim. Scribe does not host a verification service.</summary>
    public CertificateBuilder QrCode(string data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(data);
        _verificationUrl = data;
        return this;
    }

    public CertificateBuilder Description(string description)
    {
        _description = description;
        return this;
    }

    public CertificateBuilder Logo(string path)
    {
        _logo = ScribeImageLoader.FromFile(path);
        return this;
    }

    public CertificateBuilder Logo(byte[] imageData)
    {
        _logo = ScribeImageLoader.FromBytes(imageData);
        return this;
    }

    /// <summary>Places a user-supplied signature image. It is a visual signature, not a cryptographic digital signature.</summary>
    public CertificateBuilder Signature(string path, string? label = null)
    {
        _signature = ScribeImageLoader.FromFile(path);
        _signatureLabel = label;
        return this;
    }

    /// <summary>Places a user-supplied signature image from bytes.</summary>
    public CertificateBuilder Signature(byte[] imageData, string? label = null)
    {
        _signature = ScribeImageLoader.FromBytes(imageData);
        _signatureLabel = label;
        return this;
    }

    public CertificateBuilder Theme(CertificateTheme theme)
    {
        _certificateTheme = theme;
        return this;
    }

    public CertificateBuilder Landscape()
    {
        _landscape = true;
        return this;
    }

    public CertificateBuilder Portrait()
    {
        _landscape = false;
        return this;
    }

    public ScribeDocument Build()
    {
        if (string.IsNullOrWhiteSpace(_recipient))
        {
            throw new ScribeValidationException("A certificate needs a recipient name.");
        }

        var theme = CertificateThemes.Resolve(_certificateTheme);
        var uk = _language == "uk";
        var document = new ScribeDocumentBuilder()
            .Theme(theme)
            .PageSize(PageSize.A4)
            .Orientation(_landscape ? ScribeOrientation.Landscape : ScribeOrientation.Portrait)
            .Margins(54)
            .Culture(CultureInfo.InvariantCulture)
            .Metadata(m => m.Title(_title).Subject((uk ? "Сертифікат для " : "Certificate for ") + _recipient).Language(_language));
        if (_logo is not null)
        {
            document.Image(_logo.Data, options => options.Width(_landscape ? 72 : 60).AlignCenter().AltText("Issuer logo"));
        }

        if (!string.IsNullOrWhiteSpace(_issuer))
        {
            document.Paragraph(paragraph => paragraph
                .Align(ScribeTextAlignment.Center)
                .Bold(_issuer!)
                .Color(theme.MutedTextColor.ToHex()));
        }
        document.Paragraph(p => p.Align(ScribeTextAlignment.Center).Bold(_title.ToUpperInvariant()));
        document.Paragraph(p => p.Align(ScribeTextAlignment.Center).Italic(uk ? "Цим підтверджується, що" : "This is to certify that"));
        document.Paragraph(p => p
            .Align(ScribeTextAlignment.Center)
            .Bold(_recipient!)
            .Color(theme.PrimaryColor.ToHex()));
        if (!string.IsNullOrWhiteSpace(_description))
        {
            document.Paragraph(p => p.Align(ScribeTextAlignment.Center).Text(_description!));
        }

        if (!string.IsNullOrWhiteSpace(_course))
        {
            document.Paragraph(p => p
                .Align(ScribeTextAlignment.Center)
                .Text(uk ? "успішно завершив(ла) курс " : "has successfully completed the course ")
                .Bold(_course!)
                .Color(theme.AccentColor.ToHex()));
        }

        var details = new List<string>();
        if (!string.IsNullOrWhiteSpace(_instructor)) { details.Add((uk ? "Викладач: " : "Instructor: ") + _instructor); }
        if (_issuedOn is { } issued) { details.Add((uk ? "Дата видачі: " : "Issued on ") + issued.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)); }
        if (!string.IsNullOrWhiteSpace(_certificateId)) { details.Add((uk ? "Ідентифікатор сертифіката: " : "Certificate ID: ") + _certificateId); }
        if (details.Count > 0)
        {
            document.Paragraph(p => p.Align(ScribeTextAlignment.Center).Italic(string.Join("   ·   ", details)));
        }

        if (_signature is not null)
        {
            document.Image(_signature.Data, options => options.Width(120).AlignCenter().AltText(_signatureLabel ?? "Signature"));
            if (!string.IsNullOrWhiteSpace(_signatureLabel))
            {
                document.Paragraph(p => p.Align(ScribeTextAlignment.Center).Italic(_signatureLabel!));
            }
        }

        if (!string.IsNullOrWhiteSpace(_verificationUrl))
        {
            document.QrCode(_verificationUrl!, _landscape ? 72 : 64);
            document.Paragraph(p => p.Align(ScribeTextAlignment.Center).Italic(uk ? "Відскануйте, щоб відкрити посилання для перевірки, надане видавцем" : "Scan to open the verification link supplied by the issuer"));
        }

        return document.Build();
    }

    public ScribeRenderResult Save(string path) => ScribeExporter.Save(Build(), path);

    public Task<ScribeRenderResult> SaveAsync(string path, CancellationToken cancellationToken = default)
        => ScribeExporter.SaveAsync(Build(), path, cancellationToken: cancellationToken);

    public byte[] ToPdf(ScribeRenderOptions? options = null) => ScribeExporter.ToBytes(Build(), ScribeFormat.Pdf, options);

    public byte[] ToBytes(ScribeFormat format, ScribeRenderOptions? options = null) => ScribeExporter.ToBytes(Build(), format, options);

    public string ToHtml(ScribeRenderOptions? options = null) => ScribeExporter.ToString(Build(), ScribeFormat.Html, options);
}

internal static class CertificateThemes
{
    internal static ScribeTheme Resolve(CertificateTheme theme) => theme switch
    {
        CertificateTheme.Academic => ScribeTheme.Academic,
        CertificateTheme.Classic => ScribeTheme.Classic,
        CertificateTheme.Modern => ScribeTheme.Modern,
        CertificateTheme.Elegant => ScribeTheme.Elegant,
        CertificateTheme.Minimal => ScribeTheme.Minimal,
        CertificateTheme.Gold => ScribeTheme.Luxury with { Name = "Gold", HeadingFont = "Georgia", BodyFont = "Segoe UI" },
        CertificateTheme.Botanical => ScribeTheme.Botanical,
        CertificateTheme.Technology => ScribeTheme.Technology,
        CertificateTheme.DarkLuxury => ScribeTheme.Dracula with { Name = "Dark Luxury", PrimaryColor = ScribeColor.Parse("#E8CF8D"), AccentColor = ScribeColor.Parse("#D4AF37"), BackgroundColor = ScribeColor.Parse("#14110F"), SurfaceColor = ScribeColor.Parse("#201A15"), TextColor = ScribeColor.Parse("#F3E9D8"), BorderColor = ScribeColor.Parse("#6B5630") },
        _ => ScribeTheme.Elegant,
    };
}
