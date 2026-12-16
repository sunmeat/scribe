using System.Runtime.CompilerServices;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using SkiaSharp;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

namespace Sunmeat.Scribe;

internal static class PowerPointPackage
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        ScribeRendererRegistry.Register(new PresentationRenderer());
    }
}

internal sealed class PresentationRenderer : IPresentationRenderer
{
    public ScribeFormat Format => ScribeFormat.Pptx;

    public ValueTask<ScribeRenderResult> RenderAsync(ScribePresentation presentation, Stream destination, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (bytes, warnings) = PresentationWriter.Write(presentation, options, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        destination.Write(bytes, 0, bytes.Length);
        return ValueTask.FromResult(new ScribeRenderResult(Format, warnings, presentation.Slides.Count, bytes.Length));
    }
}

internal sealed class PresentationWriter
{
    private readonly ScribePresentation _presentation;
    private readonly ScribeRenderOptions _options;
    private readonly CancellationToken _cancellationToken;
    private readonly List<ScribeWarning> _warnings = [];

    private PresentationWriter(ScribePresentation presentation, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        _presentation = presentation;
        _options = options;
        _cancellationToken = cancellationToken;
    }

    internal static (byte[] Bytes, IReadOnlyList<ScribeWarning> Warnings) Write(ScribePresentation presentation, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        var writer = new PresentationWriter(presentation, options, cancellationToken);
        return writer.Build();
    }

    private (byte[] Bytes, IReadOnlyList<ScribeWarning> Warnings) Build()
    {
        using var memory = new MemoryStream();
        using (var package = PresentationDocument.Create(memory, PresentationDocumentType.Presentation))
        {
            var presentationPart = package.AddPresentationPart();
            var theme = _presentation.Theme;
            var masterPart = presentationPart.AddNewPart<SlideMasterPart>();
            var themePart = masterPart.AddNewPart<ThemePart>();
            themePart.Theme = PresentationTheme.Build(theme);
            themePart.Theme.Save();

            var layoutPart = masterPart.AddNewPart<SlideLayoutPart>();
            layoutPart.SlideLayout = new P.SlideLayout(
                new P.CommonSlideData(PresentationTheme.EmptyShapeTree()),
                new P.ColorMapOverride(new A.MasterColorMapping()))
            {
                Type = P.SlideLayoutValues.Blank,
                Preserve = true,
            };
            layoutPart.SlideLayout.Save();
            layoutPart.AddPart(masterPart);

            var layoutRelId = masterPart.GetIdOfPart(layoutPart);
            masterPart.SlideMaster = new P.SlideMaster(
                new P.CommonSlideData(PresentationTheme.EmptyShapeTree()),
                PresentationTheme.BuildColorMap(),
                new P.SlideLayoutIdList(new P.SlideLayoutId { Id = 2147483649U, RelationshipId = layoutRelId }))
            {
                Preserve = true,
            };
            masterPart.SlideMaster.Save();

            var slideIdList = new P.SlideIdList();
            uint slideId = 256;
            for (var index = 0; index < _presentation.Slides.Count; index++)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                var slide = _presentation.Slides[index];
                var slidePart = presentationPart.AddNewPart<SlidePart>();
                slidePart.AddPart(layoutPart);
                var canvas = new SlideCanvas(slidePart, slide, index + 1, _presentation.Slides.Count, _presentation, _options, _warnings);
                canvas.Build();
                slidePart.Slide?.Save();
                slideIdList.AppendChild(new P.SlideId { Id = slideId++, RelationshipId = presentationPart.GetIdOfPart(slidePart) });
            }

            var presentation = new P.Presentation(
                new P.SlideMasterIdList(new P.SlideMasterId { Id = 2147483648U, RelationshipId = presentationPart.GetIdOfPart(masterPart) }),
                slideIdList,
                new P.SlideSize { Cx = (int)Emu(_presentation.Size.WidthPoints), Cy = (int)Emu(_presentation.Size.HeightPoints), Type = SlideSizeType(_presentation.Size) },
                new P.NotesSize { Cx = 6858000, Cy = 9144000 });
            presentationPart.Presentation = presentation;
            if (_options.IncludeDocumentMetadata)
            {
                var core = package.PackageProperties;
                var metadata = _presentation.Metadata;
                if (!string.IsNullOrEmpty(metadata.Title)) { core.Title = metadata.Title; }
                if (!string.IsNullOrEmpty(metadata.Author)) { core.Creator = metadata.Author; }
                if (!string.IsNullOrEmpty(metadata.Subject)) { core.Subject = metadata.Subject; }
                if (!string.IsNullOrEmpty(metadata.Description)) { core.Description = metadata.Description; }
                if (metadata.Keywords.Count > 0) { core.Keywords = string.Join("; ", metadata.Keywords); }
                if (!string.IsNullOrEmpty(metadata.Language)) { core.Language = metadata.Language; }
                if (metadata.CreatedAt.HasValue) { core.Created = metadata.CreatedAt.Value.LocalDateTime; }
                if (metadata.ModifiedAt.HasValue) { core.Modified = metadata.ModifiedAt.Value.LocalDateTime; }
            }

            presentationPart.Presentation.Save();
        }

        if (_options.Unsupported == ScribeUnsupportedBehavior.Strict && _warnings.Count > 0)
        {
            throw new ScribeUnsupportedException(_warnings[0].Message, _warnings);
        }

        return (memory.ToArray(), _warnings);
    }

    private static P.SlideSizeValues SlideSizeType(ScribeSlideSize size)
    {
        var ratio = size.WidthPoints / size.HeightPoints;
        return Math.Abs(ratio - (16.0 / 9.0)) < 0.02 ? P.SlideSizeValues.Screen16x9
            : Math.Abs(ratio - (4.0 / 3.0)) < 0.02 ? P.SlideSizeValues.Screen4x3
            : P.SlideSizeValues.Custom;
    }

    internal static long Emu(double points) => (long)Math.Round(points * 12700);
}

internal static class PresentationTheme
{
    internal static P.CommonSlideData NewCommonSlideData() => new(EmptyShapeTree());

    internal static P.ShapeTree EmptyShapeTree() => new(
        new P.NonVisualGroupShapeProperties(
            new P.NonVisualDrawingProperties { Id = 1U, Name = string.Empty },
            new P.NonVisualGroupShapeDrawingProperties(),
            new P.ApplicationNonVisualDrawingProperties()),
        new P.GroupShapeProperties(new A.TransformGroup(
            new A.Offset { X = 0L, Y = 0L }, new A.Extents { Cx = 0L, Cy = 0L }, new A.ChildOffset { X = 0L, Y = 0L }, new A.ChildExtents { Cx = 0L, Cy = 0L })));

    internal static P.ColorMap BuildColorMap() => new()
    {
        Background1 = A.ColorSchemeIndexValues.Light1,
        Text1 = A.ColorSchemeIndexValues.Dark1,
        Background2 = A.ColorSchemeIndexValues.Light2,
        Text2 = A.ColorSchemeIndexValues.Dark2,
        Accent1 = A.ColorSchemeIndexValues.Accent1,
        Accent2 = A.ColorSchemeIndexValues.Accent2,
        Accent3 = A.ColorSchemeIndexValues.Accent3,
        Accent4 = A.ColorSchemeIndexValues.Accent4,
        Accent5 = A.ColorSchemeIndexValues.Accent5,
        Accent6 = A.ColorSchemeIndexValues.Accent6,
        Hyperlink = A.ColorSchemeIndexValues.Hyperlink,
        FollowedHyperlink = A.ColorSchemeIndexValues.FollowedHyperlink,
    };

    internal static A.Theme Build(ScribeTheme theme)
    {
        var accent = theme.ChartPalette.Count >= 6
            ? theme.ChartPalette.Take(6).ToArray()
            : Enumerable.Range(0, 6).Select(i => theme.ChartPalette[i % theme.ChartPalette.Count]).ToArray();
        A.RgbColorModelHex Hex(ScribeColor color) => new() { Val = color.ToHex().TrimStart('#') };
        return new A.Theme(
            new A.ThemeElements(
                new A.ColorScheme(
                    new A.Dark1Color(Hex(theme.TextColor)),
                    new A.Light1Color(Hex(theme.BackgroundColor)),
                    new A.Dark2Color(Hex(theme.PrimaryColor)),
                    new A.Light2Color(Hex(theme.SurfaceColor)),
                    new A.Accent1Color(Hex(accent[0])),
                    new A.Accent2Color(Hex(accent[1])),
                    new A.Accent3Color(Hex(accent[2])),
                    new A.Accent4Color(Hex(accent[3])),
                    new A.Accent5Color(Hex(accent[4])),
                    new A.Accent6Color(Hex(accent[5])),
                    new A.Hyperlink(Hex(theme.PrimaryColor)),
                    new A.FollowedHyperlinkColor(Hex(theme.AccentColor)))
                { Name = "Scribe" },
                new A.FontScheme(
                    new A.MajorFont(new A.LatinFont { Typeface = theme.HeadingFont }, new A.EastAsianFont { Typeface = string.Empty }, new A.ComplexScriptFont { Typeface = string.Empty }),
                    new A.MinorFont(new A.LatinFont { Typeface = theme.BodyFont }, new A.EastAsianFont { Typeface = string.Empty }, new A.ComplexScriptFont { Typeface = string.Empty }))
                { Name = "Scribe" },
                new A.FormatScheme(
                    new A.FillStyleList(
                        new A.SolidFill(new A.SchemeColor { Val = A.SchemeColorValues.Accent1 }),
                        new A.SolidFill(new A.SchemeColor { Val = A.SchemeColorValues.Accent2 }),
                        new A.SolidFill(new A.SchemeColor { Val = A.SchemeColorValues.Accent3 })),
                    new A.LineStyleList(
                        new A.Outline(new A.SolidFill(new A.SchemeColor { Val = A.SchemeColorValues.Accent1 })) { Width = 9525 },
                        new A.Outline(new A.SolidFill(new A.SchemeColor { Val = A.SchemeColorValues.Accent2 })) { Width = 19050 },
                        new A.Outline(new A.SolidFill(new A.SchemeColor { Val = A.SchemeColorValues.Accent3 })) { Width = 28575 }),
                    new A.EffectStyleList(new A.EffectStyle(new A.EffectList()), new A.EffectStyle(new A.EffectList()), new A.EffectStyle(new A.EffectList())),
                    new A.BackgroundFillStyleList(
                        new A.SolidFill(new A.SchemeColor { Val = A.SchemeColorValues.Background1 }),
                        new A.SolidFill(new A.SchemeColor { Val = A.SchemeColorValues.Accent1 }),
                        new A.SolidFill(new A.SchemeColor { Val = A.SchemeColorValues.Accent2 })))
                { Name = "Scribe" }))
        { Name = "Scribe Theme" };
    }
}
