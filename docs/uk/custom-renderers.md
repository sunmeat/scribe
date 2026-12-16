# Власні рендерери

Реалізуйте `IScribeRenderer` (документи), `IWorkbookRenderer` (робочі книги) або `IPresentationRenderer` (презентації) й зареєструйте їх.

```csharp
public sealed class MyRenderer : IScribeRenderer
{
    public ScribeFormat Format => ScribeFormat.Html;
    public ScribeFormatCapabilities Capabilities => ScribeFormats.GetCapabilities(ScribeFormat.Html);

    public async ValueTask<ScribeRenderResult> RenderAsync(
        ScribeDocument document, Stream destination,
        ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(document.ToHtml());
        await destination.WriteAsync(bytes, cancellationToken);
        return new ScribeRenderResult(Format, Array.Empty<ScribeWarning>(), null, bytes.Length);
    }
}

var scribe = Scribe.Create(options => options.AddRenderer(new MyRenderer()));
```

Приклад замінює вбудований HTML-рендерер. Для **нового** формату розширте enum `ScribeFormat`, додайте розширення в `ScribeFormats` і зареєструйте рендерер. Рендерер має писати лише в наданий потік, поважати `CancellationToken`, чесно повертати capabilities/warnings, не виконувати мережевих запитів за замовчуванням і не виконувати свавільного коду.

Реєстрація глобальна для процесу; `Scribe.Create` додає рендерер(и) у загальний реєстр. Вбудовані рендерери реєструються `[ModuleInitializer]`; `ScribeRendererRegistry.EnsureBuiltInsLoaded()` примусово завантажує відомі збірки й виконує їхні module constructors. Для single-file/trimmed застосунків явно посилайтеся на потрібні пакети.
