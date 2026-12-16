using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Sunmeat.Scribe;

/// <summary>How Scribe handles a placeholder whose value is absent.</summary>
public enum MissingValueBehavior
{
    /// <summary>Throw ScribeTemplateException naming the missing path (default).</summary>
    Throw,

    /// <summary>Replace with an empty string.</summary>
    Empty,

    /// <summary>Leave the original placeholder unchanged.</summary>
    KeepPlaceholder,
}

/// <summary>Thrown when a template cannot be rendered safely, for example because a required value is missing.</summary>
public sealed class ScribeTemplateException : ScribeException
{
    public ScribeTemplateException(string message)
        : base(message)
    {
    }

    public ScribeTemplateException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Progress callback payload for batch generation.</summary>
public sealed record BatchProgress(int Index, bool Success, string? OutputPath, string? Error, int Completed, int Failed);

/// <summary>Outcome of batch document generation. Failed items do not prevent other results from being returned.</summary>
public sealed record BatchResult<T>
{
    public IReadOnlyList<BatchItemResult<T>> Items { get; init; } = [];

    public int Completed => Items.Count(item => item.Success);

    public int Failed => Items.Count(item => !item.Success);

    public bool Cancelled { get; init; }
}

/// <summary>Per-recipient result of batch generation.</summary>
public sealed record BatchItemResult<T>
{
    public int Index { get; init; }

    public T? Model { get; init; }

    public bool Success { get; init; }

    public string? OutputPath { get; init; }

    public string? Error { get; init; }
}

/// <summary>Options for GenerateManyAsync.</summary>
public sealed class BatchOptions<T>
{
    /// <summary>Output directory. Defaults to "./output".</summary>
    public string OutputDirectory { get; set; } = "output";

    /// <summary>Produces a plain file name (no directories) for each model. Defaults to document-0001.docx.</summary>
    public Func<T, string>? FileName { get; set; }

    /// <summary>Maximum concurrent document generations (clamped to 1..32).</summary>
    public int MaxConcurrency { get; set; } = 2;

    public IProgress<BatchProgress>? Progress { get; set; }
}

/// <summary>
/// Secure DOCX template engine. Placeholders use <c>{{Path}}</c>, optional .NET format strings
/// (<c>{{Date:yyyy-MM-dd}}</c>, <c>{{Total:N2}}</c>, <c>{{Amount:C}}</c>) and optional defaults
/// (<c>{{Name ?? Valued customer}}</c>). Only property paths are resolved; no code is evaluated.
/// </summary>
public sealed class ScribeTemplate
{
    private static readonly Regex Placeholder = new(@"\{\{\s*(?<expr>[^{}]+?)\s*\}\}", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex PathPattern = new(@"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> PropertyCache = new();

    private readonly byte[] _templateBytes;
    private readonly Dictionary<string, TemplateValue> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Func<object?, string>> _formatters = new(StringComparer.OrdinalIgnoreCase);
    private CultureInfo _culture = CultureInfo.InvariantCulture;
    private MissingValueBehavior _missing = MissingValueBehavior.Throw;

    private sealed record TemplateValue(object? Value, string? Format);

    /// <summary>Opens a DOCX template file and validates that it is a safe DOCX package.</summary>
    public ScribeTemplate(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!Path.GetExtension(path).Equals(".docx", StringComparison.OrdinalIgnoreCase))
        {
            throw new ScribeUnsupportedException("Only DOCX templates are supported by Sunmeat.Scribe.Templates 1.0.0.");
        }

        _templateBytes = File.ReadAllBytes(path);
        using var probe = WordDocumentEditor.Open(new MemoryStream(_templateBytes, writable: false));
    }

    /// <summary>Sets an explicit value. The key matches the placeholder path inside {{ and }}.</summary>
    public ScribeTemplate Set(string key, object? value, string? format = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _values[key.Trim()] = new TemplateValue(value, format);
        return this;
    }

    /// <summary>Registers a custom safe formatter for a single placeholder path.</summary>
    public ScribeTemplate Format(string key, Func<object?, string> formatter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _formatters[key.Trim()] = formatter ?? throw new ArgumentNullException(nameof(formatter));
        return this;
    }

    /// <summary>Uses a culture for default numeric and date formatting (default invariant culture).</summary>
    public ScribeTemplate Culture(string cultureName)
    {
        _culture = ScribeRenderOptions.ResolveCulture(cultureName);
        return this;
    }

    /// <summary>Sets how absent values are handled. The default is to throw a clear template error.</summary>
    public ScribeTemplate OnMissingValue(MissingValueBehavior behavior)
    {
        _missing = behavior;
        return this;
    }

    /// <summary>Copies scalar public properties and nested objects (up to four levels) into placeholder values.</summary>
    public ScribeTemplate WithModel(object? model)
    {
        if (model is null)
        {
            return this;
        }

        var flattened = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        Flatten(model, string.Empty, 0, flattened, new HashSet<object>(ReferenceEqualityComparer.Instance));
        foreach (var pair in flattened)
        {
            _values[pair.Key] = new TemplateValue(pair.Value, null);
        }

        return this;
    }

    private static void Flatten(object? value, string prefix, int depth, Dictionary<string, object?> target, HashSet<object> visited)
    {
        if (value is null || depth > 4)
        {
            if (prefix.Length > 0)
            {
                target[prefix] = null;
            }

            return;
        }

        var type = value.GetType();
        if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) || type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(DateOnly) || type == typeof(TimeOnly) || type == typeof(Guid) || type == typeof(TimeSpan))
        {
            if (prefix.Length > 0)
            {
                target[prefix] = value;
            }

            return;
        }

        if (!type.IsValueType && !visited.Add(value))
        {
            return;
        }

        foreach (var property in PropertyCache.GetOrAdd(type, static t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(p => p.CanRead && p.GetIndexParameters().Length == 0).ToArray()))
        {
            object? propertyValue;
            try
            {
                propertyValue = property.GetValue(value);
            }
            catch (TargetInvocationException)
            {
                continue;
            }

            var path = prefix.Length == 0 ? property.Name : prefix + "." + property.Name;
            var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            if (propertyValue is null || propertyType.IsPrimitive || propertyType.IsEnum || propertyType == typeof(string) || propertyType == typeof(decimal) || propertyType == typeof(DateTime) || propertyType == typeof(DateTimeOffset) || propertyType == typeof(DateOnly) || propertyType == typeof(TimeOnly) || propertyType == typeof(Guid))
            {
                target[path] = propertyValue;
            }
            else if (propertyValue is not System.Collections.IEnumerable || propertyValue is string)
            {
                if (depth < 4)
                {
                    Flatten(propertyValue, path, depth + 1, target, visited);
                }
            }
        }
    }

    private Dictionary<string, object?> SnapshotModel(object? model)
    {
        var snapshot = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (model is not null)
        {
            Flatten(model, string.Empty, 0, snapshot, new HashSet<object>(ReferenceEqualityComparer.Instance));
        }

        return snapshot;
    }

    private bool TryResolve(string path, Dictionary<string, object?> modelValues, out object? value)
    {
        if (_values.TryGetValue(path, out var explicitValue))
        {
            value = explicitValue.Value;
            return true;
        }

        if (modelValues.TryGetValue(path, out value))
        {
            return true;
        }

        value = null;
        return false;
    }

    private string? ResolveExpression(string expression, Dictionary<string, object?> modelValues)
    {
        var defaultText = (string?)null;
        var left = expression;
        var defaultIndex = expression.IndexOf("??", StringComparison.Ordinal);
        if (defaultIndex >= 0)
        {
            left = expression[..defaultIndex].Trim();
            defaultText = expression[(defaultIndex + 2)..].Trim();
        }

        string? format = null;
        var colonIndex = left.IndexOf(':');
        var path = left;
        if (colonIndex >= 0)
        {
            path = left[..colonIndex].Trim();
            format = left[(colonIndex + 1)..].Trim();
        }

        if (!PathPattern.IsMatch(path))
        {
            return ResolveMissing($"unsupported placeholder expression '{{{{{expression}}}}}'", defaultText);
        }

        if (!TryResolve(path, modelValues, out var value) || value is null || (value is string textValue && textValue.Length == 0))
        {
            return ResolveMissing(path, defaultText);
        }

        if (format is null && _values.TryGetValue(path, out var stored) && stored.Format is not null)
        {
            format = stored.Format;
        }

        try
        {
            if (_formatters.TryGetValue(path, out var formatter))
            {
                return formatter(value);
            }

            return value switch
            {
                IFormattable formattable => format is null ? formattable.ToString(null, _culture) : formattable.ToString(format, _culture),
                _ => value.ToString() ?? string.Empty,
            };
        }
        catch (FormatException ex)
        {
            throw new ScribeTemplateException($"The format string '{format}' is invalid for placeholder '{path}': {ex.Message}", ex);
        }
    }

    private string? ResolveMissing(string path, string? defaultText)
    {
        if (defaultText is not null)
        {
            return defaultText;
        }

        return _missing switch
        {
            MissingValueBehavior.Throw => throw new ScribeTemplateException($"No value was provided for template placeholder '{path}'. Provide it with Set/WithModel or configure OnMissingValue."),
            MissingValueBehavior.Empty => string.Empty,
            _ => null,
        };
    }

    private WordDocumentEditor CreateEditor(object? model)
    {
        var editor = WordDocumentEditor.Open(new MemoryStream(_templateBytes, writable: false));
        try
        {
            var modelValues = SnapshotModel(model);
            var tokens = new HashSet<string>(StringComparer.Ordinal);
            foreach (var paragraph in editor.GetParagraphTexts())
            {
                foreach (Match match in Placeholder.Matches(paragraph))
                {
                    tokens.Add(match.Value);
                }
            }

            var staged = new List<(string Sentinel, string Value)>();
            foreach (var token in tokens)
            {
                var expression = Placeholder.Match(token).Groups["expr"].Value;
                var replacement = ResolveExpression(expression, modelValues);
                if (replacement is not null)
                {
                    // Stage values behind unique sentinels so data that itself contains {{...}} is never re-expanded.
                    var sentinel = "\uE000" + Guid.NewGuid().ToString("N") + "\uE001";
                    staged.Add((sentinel, replacement));
                    editor.Replace(token, sentinel);
                }
            }

            foreach (var (sentinel, value) in staged)
            {
                editor.Replace(sentinel, value);
            }

            return editor;
        }
        catch
        {
            editor.Dispose();
            throw;
        }
    }

    private ScribeRenderResult RenderEditor(string outputPath, object? model)
    {
        using var editor = CreateEditor(model);
        var extension = Path.GetExtension(outputPath);
        if (extension.Equals(".docx", StringComparison.OrdinalIgnoreCase))
        {
            editor.SaveAs(outputPath);
            return new ScribeRenderResult(ScribeFormat.Docx, [], null, new FileInfo(outputPath).Length);
        }

        var imported = WordDocumentReader.Import(editor.ToBytes());
        var result = ScribeExporter.Save(imported.Document, outputPath);
        var warnings = imported.Warnings.Concat(result.Warnings).ToArray();
        return result with { Warnings = warnings };
    }

    /// <summary>Renders the template with the configured values and writes the output file (format inferred from the extension).</summary>
    public ScribeRenderResult Save(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return RenderEditor(path, null);
    }

    /// <summary>Renders the template asynchronously.</summary>
    public Task<ScribeRenderResult> SaveAsync(string path, object? model = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.Run(() => RenderEditor(path, model), cancellationToken);
    }

    /// <summary>Renders the template with a model and writes the output file.</summary>
    public ScribeRenderResult Save(string path, object model)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(model);
        return RenderEditor(path, model);
    }

    /// <summary>Generates one personalized file per model in the given output directory.</summary>
    public Task<BatchResult<T>> GenerateManyAsync<T>(IEnumerable<T> models, string outputDirectory, CancellationToken cancellationToken = default)
        => GenerateManyAsync(models, options => options.OutputDirectory = outputDirectory, cancellationToken);

    /// <summary>Generates personalized files with bounded concurrency, progress reporting and per-item failure isolation.</summary>
    public async Task<BatchResult<T>> GenerateManyAsync<T>(IEnumerable<T> models, Action<BatchOptions<T>> configure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(models);
        ArgumentNullException.ThrowIfNull(configure);
        var options = new BatchOptions<T>();
        configure(options);
        var concurrency = Math.Clamp(options.MaxConcurrency, 1, 32);
        var outputDirectory = Path.GetFullPath(string.IsNullOrWhiteSpace(options.OutputDirectory) ? "output" : options.OutputDirectory);
        Directory.CreateDirectory(outputDirectory);
        var results = new List<(int Index, BatchItemResult<T> Result)>();
        var gate = new SemaphoreSlim(concurrency, concurrency);
        var tasks = new List<Task>();
        var completed = 0;
        var failed = 0;
        var index = 0;
        var cancelled = false;
        var lockObject = new object();
        var templateExtension = ".docx";

        foreach (var model in models)
        {
            var itemIndex = index++;
            if (cancellationToken.IsCancellationRequested)
            {
                cancelled = true;
                break;
            }

            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            var captured = model;
            tasks.Add(Task.Run(() =>
            {
                string? outputPath = null;
                string? error = null;
                var success = false;
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var fileName = options.FileName?.Invoke(captured) ?? $"document-{itemIndex + 1:0000}{templateExtension}";
                    if (!IsSafeFileName(fileName))
                    {
                        throw new ScribeValidationException($"Unsafe output file name '{fileName}'. File names must be a plain name with no directory components.");
                    }

                    outputPath = Path.GetFullPath(Path.Combine(outputDirectory, fileName));
                    if (!outputPath.StartsWith(outputDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                        !outputPath.StartsWith(outputDirectory + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new ScribeValidationException("The generated output path escapes the output directory.");
                    }

                    RenderEditor(outputPath, captured);
                    success = true;
                }
                catch (OperationCanceledException)
                {
                    error = "Cancelled.";
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    error = ex.Message;
                }
                finally
                {
                    gate.Release();
                }

                lock (lockObject)
                {
                    if (success) { completed++; } else { failed++; }
                    results.Add((itemIndex, new BatchItemResult<T> { Index = itemIndex, Model = captured, Success = success, OutputPath = outputPath, Error = error }));
                }

                try
                {
                    options.Progress?.Report(new BatchProgress(itemIndex, success, outputPath, error, completed, failed));
                }
                catch (Exception)
                {
                    // A faulty progress callback must not corrupt generated results.
                }
            }, CancellationToken.None));
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
        return new BatchResult<T> { Items = results.OrderBy(item => item.Index).Select(item => item.Result).ToArray(), Cancelled = cancelled || cancellationToken.IsCancellationRequested };
    }

    private static bool IsSafeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Contains("..", StringComparison.Ordinal) ||
            fileName.IndexOfAny(['/', '\\', ':', '\0']) >= 0 || fileName.StartsWith(' ') || fileName.EndsWith(' ') || fileName.EndsWith('.'))
        {
            return false;
        }

        return string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal) && !Path.IsPathRooted(fileName) && Path.GetExtension(fileName).Length > 1;
    }
}
