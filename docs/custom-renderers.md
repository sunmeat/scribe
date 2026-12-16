# Custom renderers

Implement one of the renderer contracts and register it. Registration is process-wide; `Scribe.Create` can also add renderers for a configured client.

```csharp
using Sunmeat.Scribe;

public sealed class HtmlCardRenderer : IScribeRenderer
{
    public ScribeFormat Format => ScribeFormat.Html;

    public ScribeFormatCapabilities Capabilities => ScribeFormats.GetCapabilities(ScribeFormat.Html);

    public async ValueTask<ScribeRenderResult> RenderAsync(
        ScribeDocument document,
        Stream destination,
        ScribeRenderOptions options,
        CancellationToken cancellationToken)
    {
        var html = document.ToHtml();
        var bytes = System.Text.Encoding.UTF8.GetBytes(html);
        await destination.WriteAsync(bytes, cancellationToken);
        return new ScribeRenderResult(Format, Array.Empty<ScribeWarning>(), null, bytes.Length);
    }
}

var scribe = Scribe.Create(options => options.AddRenderer(new HtmlCardRenderer()));
```

The example replaces the HTML renderer; to add a **new** format, extend the `ScribeFormat` enum (or contribute a new enum value), give it an extension mapping in `ScribeFormats`, and register a renderer for that value. Renderers should write only to the supplied destination, respect `CancellationToken`, return accurate capabilities and warnings, and never perform network access by default.

Workbooks use `IWorkbookRenderer.RenderAsync(ScribeWorkbook, ...)`; presentations use `IPresentationRenderer.RenderAsync(ScribePresentation, ...)`. See the public interfaces in `Sunmeat.Scribe.Core/Rendering/ScribeFormat.cs`.

## Built-in lookup

Built-in renderers register themselves with `[ModuleInitializer]`. `ScribeRendererRegistry.EnsureBuiltInsLoaded()` force-loads known renderer assemblies and runs their module constructors when a registry lookup occurs. For single-file/trimmed applications, reference the renderer packages explicitly.
