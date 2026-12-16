using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;

namespace Sunmeat.Scribe;

internal static class HtmlPackage
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        ScribeRendererRegistry.Register(new HtmlRenderer());
    }
}

internal sealed class HtmlRenderer : IScribeRenderer
{
    public ScribeFormat Format => ScribeFormat.Html;

    public ScribeFormatCapabilities Capabilities => ScribeFormats.GetCapabilities(Format);

    public async ValueTask<ScribeRenderResult> RenderAsync(ScribeDocument document, Stream destination, ScribeRenderOptions options, CancellationToken cancellationToken)
    {
        var (html, warnings) = HtmlDocumentWriter.Build(document, options);
        var bytes = new UTF8Encoding(false).GetBytes(html);
        await destination.WriteAsync(bytes.AsMemory(), cancellationToken).ConfigureAwait(false);
        return new ScribeRenderResult(Format, warnings, null, bytes.Length);
    }
}

internal static class HtmlDocumentWriter
{
    private const string CssTemplate = """
        * { box-sizing: border-box; }
        :root { --bg:__L_BG__; --surface:__L_SURFACE__; --text:__L_TEXT__; --muted:__L_MUTED__; --border:__L_BORDER__; --primary:__L_PRIMARY__; --accent:__L_ACCENT__; --link:__L_PRIMARY__; --thead-bg:__L_THEADBG__; --thead-text:__L_THEADTXT__; --alt:__L_ALT__; --code-bg:__L_CODEBG__; --code-text:__L_CODETXT__; --danger:__DANGER__; }
        :root[data-theme="dark"] { --bg:__D_BG__; --surface:__D_SURFACE__; --text:__D_TEXT__; --muted:__D_MUTED__; --border:__D_BORDER__; --primary:__D_PRIMARY__; --accent:__D_ACCENT__; --link:__D_PRIMARY__; --thead-bg:__D_THEADBG__; --thead-text:__D_THEADTXT__; --alt:__D_ALT__; --code-bg:__D_CODEBG__; --code-text:__D_CODETXT__; }
        html { background: var(--bg); }
        body { margin: 0; background: var(--bg); color: var(--text); font-family: __BODY_FONT__; font-size: 15px; line-height: 1.55; -webkit-text-size-adjust: 100%; }
        .scribe-document { max-width: 980px; margin: 0 auto; padding: 26px 28px 64px; }
        .scribe-toolbar { max-width: 980px; margin: 0 auto; padding: 12px 28px 0; display: flex; justify-content: flex-end; }
        .scribe-theme-toggle, .scribe-table-controls button, .scribe-table-controls input, .scribe-table-controls select { font: inherit; font-size: 0.88rem; color: var(--text); background: var(--surface); border: 1px solid var(--border); border-radius: 7px; padding: 5px 10px; }
        .scribe-theme-toggle { cursor: pointer; }
        .scribe-theme-toggle:focus-visible, .scribe-table-controls button:focus-visible, .scribe-table-controls input:focus-visible, .scribe-table-controls select:focus-visible, .scribe-th-button:focus-visible { outline: 3px solid var(--primary); outline-offset: 2px; }
        h1, h2, h3, h4, h5, h6 { font-family: __HEADING_FONT__; color: var(--primary); line-height: 1.22; margin: 1.15em 0 0.45em; overflow-wrap: anywhere; }
        h1 { font-size: 2.1em; padding-bottom: 0.25em; border-bottom: 3px solid var(--accent); margin-top: 0.3em; }
        h2 { font-size: 1.5em; margin-top: 1.5em; }
        h3 { font-size: 1.2em; margin-top: 1.3em; }
        h4 { font-size: 1.04em; }
        p { margin: 0.55em 0; overflow-wrap: anywhere; }
        a { color: var(--link); text-decoration-thickness: 1px; text-underline-offset: 2px; }
        a:hover { text-decoration-thickness: 2px; }
        code { font-family: __MONO_FONT__; font-size: 0.9em; background: var(--code-bg); color: var(--code-text); padding: 0.1em 0.32em; border-radius: 4px; overflow-wrap: anywhere; }
        pre { background: var(--code-bg); color: var(--code-text); padding: 14px 16px; border-radius: 9px; overflow-x: auto; line-height: 1.5; tab-size: 4; border: 1px solid var(--border); }
        pre code { background: transparent; padding: 0; color: inherit; white-space: pre; overflow-wrap: normal; }
        .scribe-code-line { display: block; min-height: 1.5em; white-space: pre; }
        .scribe-line-number { display: inline-block; min-width: 2.2em; padding-right: 0.8em; text-align: right; color: var(--muted); user-select: none; }
        .tok-keyword { color: var(--primary); font-weight: 600; }
        .tok-string { color: var(--accent); }
        .tok-comment { color: var(--muted); font-style: italic; }
        .tok-number { color: var(--primary); }
        blockquote { margin: 12px 0; padding: 9px 18px; border-left: 4px solid var(--accent); background: var(--surface); border-radius: 0 8px 8px 0; }
        blockquote p { margin: 0.2em 0; }
        blockquote footer { color: var(--muted); font-size: 0.9em; margin-top: 4px; }
        ul, ol { padding-left: 1.5em; margin: 0.55em 0; }
        li { margin: 0.22em 0; overflow-wrap: anywhere; }
        .scribe-checklist { list-style: none; padding-left: 0.2em; }
        .scribe-checklist li { display: flex; gap: 0.5em; align-items: baseline; }
        .scribe-check { color: var(--primary); font-weight: 700; }
        .scribe-list-level-1 { margin-left: 1.4em; }
        .scribe-list-level-2 { margin-left: 2.8em; }
        figure { margin: 16px 0; }
        .scribe-figure img { max-width: 100%; height: auto; border-radius: 4px; }
        figcaption { color: var(--muted); font-size: 0.88em; margin-top: 5px; }
        .scribe-chart { text-align: center; }
        .scribe-chart svg { max-width: 100%; height: auto; }
        .scribe-code-image svg { display: block; width: 100%; height: auto; }
        .scribe-table-container { overflow-x: auto; margin: 14px 0; border-radius: 10px; }
        table { width: 100%; border-collapse: collapse; font-size: 0.94em; background: var(--bg); }
        .scribe-borders th, .scribe-borders td { border: 1px solid var(--border); }
        th, td { padding: 7px 10px; text-align: left; vertical-align: top; overflow-wrap: anywhere; }
        thead th { background: var(--thead-bg); color: var(--thead-text); font-weight: 700; }
        tbody tr:nth-child(even) { background: var(--alt); }
        caption { text-align: left; color: var(--muted); font-weight: 600; padding: 4px 0 8px; }
        .scribe-th-button { all: unset; box-sizing: border-box; cursor: pointer; display: inline-flex; align-items: center; gap: 5px; width: 100%; }
        .scribe-sort-indicator { font-size: 0.75em; opacity: 0.85; }
        .scribe-table-controls { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; margin: 12px 0 0; }
        .scribe-table-controls input[type="search"] { flex: 1 1 180px; min-width: 0; }
        .scribe-table-controls button { cursor: pointer; }
        .scribe-table-controls button:hover { border-color: var(--primary); }
        .scribe-table-filters { display: contents; }
        .scribe-table-status { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 8px; color: var(--muted); font-size: 0.86em; margin: 4px 0 6px; }
        .scribe-table-pagination { display: flex; gap: 6px; align-items: center; }
        .scribe-table-pagination button:disabled { opacity: 0.45; cursor: default; }
        .scribe-metrics { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 12px; margin: 16px 0; }
        .scribe-metric { background: var(--surface); border: 1px solid var(--border); border-radius: 11px; padding: 12px 15px; border-top: 3px solid var(--accent); }
        .scribe-metric .label { color: var(--muted); font-size: 0.8em; text-transform: uppercase; letter-spacing: 0.06em; }
        .scribe-metric .value { font-size: 1.55em; font-weight: 700; color: var(--primary); line-height: 1.3; overflow-wrap: anywhere; }
        .scribe-metric .hint { color: var(--muted); font-size: 0.82em; }
        .scribe-toc { background: var(--surface); border: 1px solid var(--border); border-radius: 11px; padding: 10px 20px 13px; margin: 16px 0; }
        .scribe-toc-title { font-weight: 700; color: var(--primary); margin: 0 0 4px; font-size: 1.06em; }
        .scribe-toc ol { list-style: none; padding-left: 0; margin: 0.2em 0; }
        .scribe-toc li { margin: 0.24em 0; }
        .scribe-toc a { text-decoration: none; }
        .scribe-toc a:hover { text-decoration: underline; }
        .scribe-toc-level-2 { margin-left: 1.25em; }
        .scribe-toc-level-3 { margin-left: 2.5em; }
        .scribe-toc-level-4, .scribe-toc-level-5, .scribe-toc-level-6 { margin-left: 3.75em; }
        hr { border: 0; border-top: 1px solid var(--border); margin: 22px 0; }
        .scribe-page-break { height: 0; margin: 0; }
        .scribe-header, .scribe-footer { color: var(--muted); font-size: 0.88em; border-bottom: 1px solid var(--border); padding-bottom: 8px; margin-bottom: 14px; }
        .scribe-footer { border-bottom: 0; border-top: 1px solid var(--border); padding-top: 8px; margin-top: 24px; }
        .scribe-watermark { position: fixed; top: 50%; left: 50%; transform: translate(-50%, -50%) rotate(__WATERMARK_ANGLE__deg); font-size: 64px; font-weight: 800; color: __WATERMARK_COLOR__; opacity: __WATERMARK_OPACITY__; pointer-events: none; white-space: nowrap; z-index: 0; letter-spacing: 0.08em; }
        .scribe-document { position: relative; z-index: 1; }
        .scribe-empty { color: var(--muted); font-style: italic; }
        @media (max-width: 640px) {
          .scribe-document { padding: 16px 16px 44px; }
          .scribe-toolbar { padding: 10px 16px 0; }
          h1 { font-size: 1.7em; }
          body { font-size: 14.5px; }
          th, td { padding: 6px 7px; }
        }
        @media print {
          html, body { background: #ffffff !important; color: #111111 !important; }
          :root, :root[data-theme="dark"] { --bg:#ffffff; --surface:#f7f7f7; --text:#111111; --muted:#555555; --border:#bcbcbc; --primary:#222222; --link:#222222; --thead-bg:#e8e8e8; --thead-text:#111111; --alt:#f6f6f6; --code-bg:#f4f4f4; --code-text:#111111; }
          .scribe-toolbar, .scribe-table-controls, .scribe-table-pagination, .no-print { display: none !important; }
          .scribe-document { max-width: none; padding: 0; }
          thead { display: table-header-group; }
          tr, figure, blockquote, pre { break-inside: avoid; }
          .scribe-page-break { break-after: page; page-break-after: always; height: 1px; }
          a { color: inherit; }
          .scribe-table-container { overflow: visible; }
        }
        """;

    private const string Script = """
        (function () {
          'use strict';
          function initTheme() {
            var root = document.documentElement;
            var button = document.querySelector('.scribe-theme-toggle');
            if (!button) { return; }
            function sync() {
              var dark = root.getAttribute('data-theme') === 'dark';
              button.setAttribute('aria-pressed', dark ? 'true' : 'false');
              button.textContent = dark ? 'Light theme' : 'Dark theme';
            }
            try {
              var saved = window.localStorage.getItem('scribe-theme');
              if (saved === 'light' || saved === 'dark') { root.setAttribute('data-theme', saved); }
            } catch (e) { /* storage may be disabled */ }
            sync();
            button.addEventListener('click', function () {
              var next = root.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
              root.setAttribute('data-theme', next);
              try { window.localStorage.setItem('scribe-theme', next); } catch (e) { /* ignore */ }
              sync();
            });
          }
          function initTables() {
            var tables = document.querySelectorAll('table[data-scribe-table]');
            Array.prototype.forEach.call(tables, function (table) {
              var wrap = table.closest('.scribe-interactive');
              if (!wrap) { return; }
              var tbody = table.tBodies[0];
              if (!tbody) { return; }
              var original = Array.prototype.slice.call(tbody.rows);
              var headers = Array.prototype.slice.call(table.querySelectorAll('thead th'));
              var search = wrap.querySelector('.scribe-table-search');
              var filtersHost = wrap.querySelector('.scribe-table-filters');
              var exportButton = wrap.querySelector('.scribe-table-export');
              var info = wrap.querySelector('.scribe-table-info');
              var previous = wrap.querySelector('.scribe-prev');
              var next = wrap.querySelector('.scribe-next');
              var paginate = table.getAttribute('data-paginate') === 'true';
              var sortable = table.getAttribute('data-sortable') === 'true';
              var filterable = table.getAttribute('data-filterable') === 'true';
              var pageSize = parseInt(table.getAttribute('data-page-size') || '10', 10);
              if (!(pageSize > 0)) { pageSize = 10; }
              var page = 1;
              var sortColumn = -1;
              var sortDirection = 1;
              var selects = [];
              var filtered = original.slice();
              function cellText(row, index) {
                var cell = row.cells[index];
                return cell ? cell.textContent.trim() : '';
              }
              if (filterable && filtersHost) {
                headers.forEach(function (th, index) {
                  var values = [];
                  var seen = Object.create(null);
                  original.forEach(function (row) {
                    var text = cellText(row, index);
                    if (!seen[text]) { seen[text] = true; values.push(text); }
                  });
                  if (values.length > 40) { return; }
                  values.sort(function (a, b) { return a.localeCompare(b); });
                  var select = document.createElement('select');
                  select.className = 'scribe-table-filter';
                  select.setAttribute('aria-label', 'Filter by ' + th.textContent.trim());
                  var all = document.createElement('option');
                  all.value = '';
                  all.textContent = 'All — ' + th.textContent.trim();
                  select.appendChild(all);
                  values.forEach(function (value) {
                    var option = document.createElement('option');
                    option.value = value;
                    option.textContent = value.length > 28 ? value.slice(0, 27) + '…' : value;
                    select.appendChild(option);
                  });
                  select.addEventListener('change', function () { page = 1; apply(false); });
                  filtersHost.appendChild(select);
                  selects[index] = select;
                });
              }
              function numericValue(text) {
                var cleaned = text.replace(/[\s,$€£₴%]/g, '').replace(',', '.');
                if (cleaned === '' || !/^[+-]?(?:\d+\.?\d*|\.\d+)(?:[eE][+-]?\d+)?$/.test(cleaned)) { return null; }
                var value = parseFloat(cleaned);
                return isFinite(value) ? value : null;
              }
              function apply(resetPage) {
                if (resetPage) { page = 1; }
                var query = search ? search.value.trim().toLowerCase() : '';
                filtered = original.filter(function (row) {
                  if (query && row.textContent.toLowerCase().indexOf(query) === -1) { return false; }
                  for (var i = 0; i < selects.length; i++) {
                    var select = selects[i];
                    if (select && select.value && cellText(row, i) !== select.value) { return false; }
                  }
                  return true;
                });
                if (sortable && sortColumn >= 0) {
                  filtered.sort(function (a, b) {
                    var av = cellText(a, sortColumn);
                    var bv = cellText(b, sortColumn);
                    var cmp;
                    var an = numericValue(av);
                    var bn = numericValue(bv);
                    if (an !== null && bn !== null) { cmp = an - bn; }
                    else { cmp = av.localeCompare(bv, undefined, { numeric: true, sensitivity: 'base' }); }
                    return cmp * sortDirection;
                  });
                }
                filtered.forEach(function (row) { tbody.appendChild(row); });
                var pages = paginate ? Math.max(1, Math.ceil(filtered.length / pageSize)) : 1;
                if (page > pages) { page = pages; }
                original.forEach(function (row) { row.style.display = 'none'; });
                filtered.forEach(function (row, index) {
                  row.style.display = (!paginate || Math.floor(index / pageSize) + 1 === page) ? '' : 'none';
                });
                if (info) {
                  var shown = paginate ? filtered.slice((page - 1) * pageSize, page * pageSize).length : filtered.length;
                  info.textContent = 'Showing ' + shown + ' of ' + filtered.length + ' row' + (filtered.length === 1 ? '' : 's') + (filtered.length !== original.length ? ' (filtered from ' + original.length + ')' : '') + (paginate ? ' · Page ' + page + ' of ' + pages : '');
                }
                if (previous) { previous.disabled = page <= 1; }
                if (next) { next.disabled = page >= pages; }
                headers.forEach(function (th, index) {
                  var button = th.querySelector('.scribe-th-button');
                  var indicator = th.querySelector('.scribe-sort-indicator');
                  if (button) {
                    if (index === sortColumn) {
                      th.setAttribute('aria-sort', sortDirection === 1 ? 'ascending' : 'descending');
                      if (indicator) { indicator.textContent = sortDirection === 1 ? '▲' : '▼'; }
                    } else {
                      th.removeAttribute('aria-sort');
                      if (indicator) { indicator.textContent = ''; }
                    }
                  }
                });
              }
              if (search) { search.addEventListener('input', function () { apply(true); }); }
              if (sortable) {
                headers.forEach(function (th, index) {
                  var button = th.querySelector('.scribe-th-button');
                  if (!button) { return; }
                  button.addEventListener('click', function () {
                    if (sortColumn === index) { sortDirection = -sortDirection; }
                    else { sortColumn = index; sortDirection = 1; }
                    apply(false);
                  });
                });
              }
              if (previous) { previous.addEventListener('click', function () { if (page > 1) { page--; apply(false); } }); }
              if (next) { next.addEventListener('click', function () { page++; apply(false); }); }
              if (exportButton) {
                exportButton.addEventListener('click', function () {
                  function esc(value) {
                    if (/[",\r\n]/.test(value)) { return '"' + value.replace(/"/g, '""') + '"'; }
                    return value;
                  }
                  var lines = [];
                  lines.push(headers.map(function (th) { return esc(th.textContent.trim()); }).join(','));
                  filtered.forEach(function (row) {
                    var cells = [];
                    for (var i = 0; i < headers.length; i++) {
                      var value = cellText(row, i);
                      if (value.length > 0 && /^[=+\-@\t\r]/.test(value)) { value = "'" + value; }
                      cells.push(esc(value));
                    }
                    lines.push(cells.join(','));
                  });
                  var blob = new Blob(['\ufeff' + lines.join('\r\n') + '\r\n'], { type: 'text/csv;charset=utf-8' });
                  var url = URL.createObjectURL(blob);
                  var link = document.createElement('a');
                  link.href = url;
                  link.download = 'report-data.csv';
                  document.body.appendChild(link);
                  link.click();
                  document.body.removeChild(link);
                  window.setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
                });
              }
              apply(false);
            });
          }
          function start() { initTheme(); initTables(); }
          if (document.readyState === 'loading') { document.addEventListener('DOMContentLoaded', start); } else { start(); }
        })();
        """;

    internal static (string Html, IReadOnlyList<ScribeWarning> Warnings) Build(ScribeDocument document, ScribeRenderOptions options)
    {
        var warnings = new List<ScribeWarning>();
        var outline = ScribeOutline.Build(document);
        var theme = document.Theme;
        var dark = theme.IsDark ? theme : ScribeTheme.Dark with { AccentColor = theme.AccentColor };
        var light = theme.IsDark ? ScribeTheme.Default with { AccentColor = theme.AccentColor } : theme;
        var builder = new StringBuilder(32_768);
        builder.Append("<!DOCTYPE html>\n<html lang=\"").Append(E(string.IsNullOrWhiteSpace(document.Metadata.Language) ? "en" : document.Metadata.Language!))
            .Append("\" data-theme=\"").Append(theme.IsDark ? "dark" : "light").Append("\">\n<head>\n<meta charset=\"utf-8\">\n");
        builder.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
        builder.Append("<title>").Append(E(DocumentTitle(document))).Append("</title>\n");
        if (!string.IsNullOrWhiteSpace(document.Metadata.Description))
        {
            builder.Append("<meta name=\"description\" content=\"").Append(Attribute(document.Metadata.Description!)).Append("\">\n");
        }

        if (!string.IsNullOrWhiteSpace(document.Metadata.Author))
        {
            builder.Append("<meta name=\"author\" content=\"").Append(Attribute(document.Metadata.Author!)).Append("\">\n");
        }

        if (!string.IsNullOrWhiteSpace(document.Metadata.Keywords.Count > 0 ? string.Join(", ", document.Metadata.Keywords) : null))
        {
            builder.Append("<meta name=\"keywords\" content=\"").Append(Attribute(string.Join(", ", document.Metadata.Keywords))).Append("\">\n");
        }

        builder.Append("<style>\n").Append(BuildCss(document, light, dark)).Append("</style>\n</head>\n<body>\n");
        builder.Append("<div class=\"scribe-toolbar\"><button type=\"button\" class=\"scribe-theme-toggle\" aria-label=\"Toggle color theme\" aria-pressed=\"").Append(theme.IsDark ? "true" : "false").Append("\">")
            .Append(theme.IsDark ? "Light theme" : "Dark theme").Append("</button></div>\n");
        if (document.Watermark?.Text is { Length: > 0 } watermarkText)
        {
            builder.Append("<div class=\"scribe-watermark\" aria-hidden=\"true\">").Append(E(watermarkText)).Append("</div>\n");
        }

        builder.Append("<main id=\"scribe-top\" class=\"scribe-document\">\n");
        var headingIndex = 0;
        RenderHeaderFooter(builder, document.Header, options, warnings, "header", document);
        foreach (var section in document.Sections)
        {
            foreach (var block in section.Blocks)
            {
                RenderBlock(builder, block, document, outline, ref headingIndex, options, warnings);
            }
        }

        RenderHeaderFooter(builder, document.Footer, options, warnings, "footer", document);
        builder.Append("</main>\n<script>\n").Append(Script).Append("</script>\n</body>\n</html>\n");
        if (options.Unsupported == ScribeUnsupportedBehavior.Strict && warnings.Count > 0)
        {
            throw new ScribeUnsupportedException(warnings[0].Message, warnings);
        }

        return (builder.ToString(), warnings);
    }

    private static string DocumentTitle(ScribeDocument document)
    {
        if (!string.IsNullOrWhiteSpace(document.Metadata.Title))
        {
            return document.Metadata.Title!;
        }

        var firstHeading = document.Blocks.OfType<ScribeHeading>().FirstOrDefault();
        return string.IsNullOrWhiteSpace(firstHeading?.Text) ? "Document" : firstHeading!.Text;
    }

    private static void RenderHeaderFooter(StringBuilder builder, ScribeHeaderFooter part, ScribeRenderOptions options, List<ScribeWarning> warnings, string name, ScribeDocument document)
    {
        if (part.IsEmpty)
        {
            return;
        }

        var warning = new ScribeWarning("SCRIBE-HTML-PAGE-" + name.ToUpperInvariant(), $"HTML reflows content and cannot place a repeating page {name}. The {name} was not rendered.", name, "skipped");
        if (options.Unsupported == ScribeUnsupportedBehavior.Strict)
        {
            warnings.Add(warning);
            return;
        }

        warnings.Add(warning);
        if (options.Unsupported != ScribeUnsupportedBehavior.Fallback)
        {
            return;
        }

        builder.Append("<").Append(name).Append(" class=\"scribe-").Append(name).Append("\">");
        foreach (var block in part.Blocks)
        {
            if (block is ScribeParagraph paragraph)
            {
                builder.Append("<p>").Append(RenderRuns(paragraph.Runs, document, forHeaderFooter: true)).Append("</p>");
            }
            else if (block is ScribeImage image)
            {
                builder.Append(RenderImage(image));
            }
        }

        builder.Append("</").Append(name).Append(">\n");
    }

    private static void RenderBlock(StringBuilder builder, ScribeBlock block, ScribeDocument document, IReadOnlyList<ScribeHeadingEntry> outline, ref int headingIndex, ScribeRenderOptions options, List<ScribeWarning> warnings)
    {
        switch (block)
        {
            case ScribeHeading heading:
                var entry = outline[headingIndex++];
                builder.Append("<h").Append(heading.Level).Append(" id=\"").Append(E(entry.Anchor)).Append("\">")
                    .Append(E(heading.Text)).Append("</h").Append(heading.Level).Append(">\n");
                break;
            case ScribeParagraph paragraph:
                builder.Append("<p");
                AppendParagraphStyle(builder, paragraph);
                builder.Append('>').Append(RenderRuns(paragraph.Runs, document, forHeaderFooter: false)).Append("</p>\n");
                break;
            case ScribeList list:
                RenderList(builder, list);
                break;
            case ScribeBlockQuote quote:
                builder.Append("<blockquote><p>").Append(RenderRuns(quote.Runs, document, forHeaderFooter: false)).Append("</p>");
                if (!string.IsNullOrWhiteSpace(quote.Attribution))
                {
                    builder.Append("<footer>— ").Append(E(quote.Attribution!)).Append("</footer>");
                }

                builder.Append("</blockquote>\n");
                break;
            case ScribeCodeBlock code:
                builder.Append("<pre class=\"scribe-code\" tabindex=\"0\"><code class=\"language-").Append(E((code.Language ?? "text").ToLowerInvariant())).Append("\">")
                    .Append(HtmlSyntaxHighlighter.Highlight(code.Code, code.Language, code.ShowLineNumbers)).Append("</code></pre>\n");
                break;
            case ScribeImage image:
                builder.Append(RenderImage(image)).Append('\n');
                break;
            case ScribeTable table:
                RenderTable(builder, table, document, options, warnings);
                break;
            case ScribeMetricCards metrics:
                builder.Append("<section class=\"scribe-metrics\" aria-label=\"Summary metrics\">");
                foreach (var metric in metrics.Metrics)
                {
                    builder.Append("<div class=\"scribe-metric\"><div class=\"label\">").Append(E(metric.Label)).Append("</div><div class=\"value\">")
                        .Append(E(metric.Value)).Append("</div>");
                    if (!string.IsNullOrWhiteSpace(metric.Hint))
                    {
                        builder.Append("<div class=\"hint\">").Append(E(metric.Hint!)).Append("</div>");
                    }

                    builder.Append("</div>");
                }

                builder.Append("</section>\n");
                break;
            case ScribeChartBlock chart:
                builder.Append("<figure class=\"scribe-chart\">").Append(ScribeCharts.RenderSvg(chart.Chart)).Append("</figure>\n");
                break;
            case ScribeTableOfContents toc:
                RenderToc(builder, outline, toc);
                break;
            case ScribeQrCode qr:
                var qrImage = ScribeBarcodes.GenerateQr(qr.Data, qr.Color, qr.BackgroundColor);
                builder.Append("<figure class=\"scribe-qr\" style=\"text-align:center\"><div class=\"scribe-code-image\" style=\"display:inline-block;width:")
                    .Append(qr.Size.ToString("0.##", CultureInfo.InvariantCulture)).Append("px\">").Append(qrImage.ToSvg()).Append("</div></figure>\n");
                break;
            case ScribeBarcode barcode:
                var barcodeImage = ScribeBarcodes.GenerateBarcode(barcode);
                builder.Append("<figure class=\"scribe-barcode\" style=\"text-align:center\"><div class=\"scribe-code-image\" style=\"display:inline-block;width:")
                    .Append(barcode.Width.ToString("0.##", CultureInfo.InvariantCulture)).Append("px\">").Append(barcodeImage.ToSvg()).Append("</div>");
                if (barcode.ShowText)
                {
                    builder.Append("<figcaption>").Append(E(barcode.Data)).Append("</figcaption>");
                }

                builder.Append("</figure>\n");
                break;
            case ScribePageBreak:
                builder.Append("<div class=\"scribe-page-break\" aria-hidden=\"true\"></div>\n");
                break;
            case ScribeHorizontalRule:
                builder.Append("<hr>\n");
                break;
            case ScribeCustomBlock custom:
                warnings.Add(new ScribeWarning("SCRIBE-HTML-CUSTOM-BLOCK", $"Custom block '{custom.Name}' has no HTML renderer and was skipped.", nameof(ScribeCustomBlock), "skipped"));
                break;
            default:
                warnings.Add(new ScribeWarning("SCRIBE-HTML-UNKNOWN-BLOCK", $"Block type {block.GetType().Name} is not supported by the HTML renderer and was skipped.", block.GetType().Name, "skipped"));
                break;
        }
    }

    private static string RenderRuns(IReadOnlyList<ScribeTextRun> runs, ScribeDocument document, bool forHeaderFooter)
    {
        var builder = new StringBuilder();
        foreach (var run in runs)
        {
            if (run.Field != ScribeTextFieldKind.None)
            {
                if (run.FieldPrefix is not null)
                {
                    builder.Append(E(run.FieldPrefix));
                }

                builder.Append(E(run.Field switch
                {
                    ScribeTextFieldKind.DocumentTitle => DocumentTitle(document),
                    ScribeTextFieldKind.CurrentDate => DateTimeOffset.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    _ => string.Empty,
                }));
                if (run.FieldSuffix is not null)
                {
                    builder.Append(E(run.FieldSuffix));
                }

                continue;
            }

            var text = E(run.Text).Replace("\n", "<br>", StringComparison.Ordinal);
            if (run.IsCode)
            {
                text = "<code>" + text + "</code>";
            }

            if (run.Bold) { text = "<strong>" + text + "</strong>"; }
            if (run.Italic) { text = "<em>" + text + "</em>"; }
            if (run.Underline) { text = "<u>" + text + "</u>"; }
            if (run.Strikethrough) { text = "<s>" + text + "</s>"; }
            if (!string.IsNullOrEmpty(run.Link) && IsSafeLink(run.Link!))
            {
                var link = run.Link!;
                text = "<a href=\"" + Attribute(link) + "\"" + (link.StartsWith('#') ? string.Empty : " rel=\"noopener noreferrer\"") + ">" + text + "</a>";
            }

            if (run.Color is { } color || run.FontFamily is not null || run.FontSize is not null)
            {
                var style = new StringBuilder();
                if (run.Color is { } c) { style.Append("color:").Append(c.ToCss()).Append(';'); }
                if (!string.IsNullOrWhiteSpace(run.FontFamily)) { style.Append("font-family:").Append(CssFont(run.FontFamily!)).Append(';'); }
                if (run.FontSize is { } size) { style.Append("font-size:").Append(size.ToString("0.##", CultureInfo.InvariantCulture)).Append("pt;"); }
                text = "<span style=\"" + Attribute(style.ToString()) + "\">" + text + "</span>";
            }

            builder.Append(text);
        }

        return builder.ToString();
    }

    private static void AppendParagraphStyle(StringBuilder builder, ScribeParagraph paragraph)
    {
        var style = new StringBuilder();
        if (paragraph.Alignment != ScribeTextAlignment.Left)
        {
            style.Append("text-align:").Append(paragraph.Alignment switch { ScribeTextAlignment.Center => "center", ScribeTextAlignment.Right => "right", ScribeTextAlignment.Justify => "justify", _ => "left" }).Append(';');
        }

        if (paragraph.SpaceAfter is { } spacing)
        {
            style.Append("margin-bottom:").Append(spacing.ToString("0.##", CultureInfo.InvariantCulture)).Append("pt;");
        }

        if (style.Length > 0)
        {
            builder.Append(" style=\"").Append(Attribute(style.ToString())).Append('"');
        }
    }

    private static void RenderList(StringBuilder builder, ScribeList list)
    {
        if (list.Checklist)
        {
            builder.Append("<ul class=\"scribe-checklist\">");
            foreach (var item in list.Items)
            {
                builder.Append("<li class=\"scribe-list-level-").Append(item.Level).Append("\"><span class=\"scribe-check\" aria-hidden=\"true\">")
                    .Append(item.IsChecked ? "☑" : "☐").Append("</span><span>").Append(E(item.Text)).Append("</span></li>");
            }

            builder.Append("</ul>\n");
            return;
        }

        var tag = list.Ordered ? "ol" : "ul";
        builder.Append('<').Append(tag).Append('>');
        foreach (var item in list.Items)
        {
            builder.Append("<li class=\"scribe-list-level-").Append(item.Level).Append("\">").Append(E(item.Text)).Append("</li>");
        }

        builder.Append("</").Append(tag).Append(">\n");
    }

    private static string RenderImage(ScribeImage image)
    {
        var builder = new StringBuilder();
        builder.Append("<figure class=\"scribe-figure\" style=\"text-align:").Append(image.Alignment.ToString().ToLowerInvariant()).Append("\">");
        builder.Append("<img src=\"data:").Append(Attribute(image.MediaType)).Append(";base64,").Append(Convert.ToBase64String(image.Data)).Append("\" alt=\"")
            .Append(Attribute(image.AltText ?? string.Empty)).Append('"');
        if (image.Width.HasValue || image.Height.HasValue)
        {
            builder.Append(" style=\"");
            if (image.Width.HasValue) { builder.Append("width:").Append((image.Width.Value * 96 / 72).ToString("0.##", CultureInfo.InvariantCulture)).Append("px;"); }
            if (image.Height.HasValue) { builder.Append("height:").Append((image.Height.Value * 96 / 72).ToString("0.##", CultureInfo.InvariantCulture)).Append("px;"); }
            builder.Append('"');
        }

        builder.Append('>');
        if (!string.IsNullOrWhiteSpace(image.Caption))
        {
            builder.Append("<figcaption>").Append(E(image.Caption!)).Append("</figcaption>");
        }

        builder.Append("</figure>");
        return builder.ToString();
    }

    private static void RenderTable(StringBuilder builder, ScribeTable table, ScribeDocument document, ScribeRenderOptions options, List<ScribeWarning> warnings)
    {
        var interactive = table.Searchable || table.Sortable || table.Filterable || table.Paginate;
        if (interactive)
        {
            builder.Append("<div class=\"scribe-interactive\" data-scribe-interactive=\"true\">\n<div class=\"scribe-table-controls no-print\">");
            if (table.Searchable)
            {
                builder.Append("<input type=\"search\" class=\"scribe-table-search\" placeholder=\"Search table…\" aria-label=\"Search table\">");
            }

            builder.Append("<span class=\"scribe-table-filters\"></span><button type=\"button\" class=\"scribe-table-export\">Export CSV</button></div>\n");
            builder.Append("<div class=\"scribe-table-status\"><span class=\"scribe-table-info\" aria-live=\"polite\"></span>");
            if (table.Paginate)
            {
                builder.Append("<span class=\"scribe-table-pagination no-print\"><button type=\"button\" class=\"scribe-prev\">Previous</button><button type=\"button\" class=\"scribe-next\">Next</button></span>");
            }

            builder.Append("</div>\n");
        }

        builder.Append("<div class=\"scribe-table-container\"><table class=\"scribe-table").Append(table.ShowBorders ? " scribe-borders" : string.Empty)
            .Append("\"");
        if (interactive)
        {
            builder.Append(" data-scribe-table=\"true\" data-paginate=\"").Append(table.Paginate ? "true" : "false")
                .Append("\" data-sortable=\"").Append(table.Sortable ? "true" : "false")
                .Append("\" data-filterable=\"").Append(table.Filterable ? "true" : "false")
                .Append("\" data-page-size=\"").Append(table.PageSize.ToString(CultureInfo.InvariantCulture)).Append('"');
        }

        builder.Append('>');
        if (!string.IsNullOrWhiteSpace(table.Caption))
        {
            builder.Append("<caption>").Append(E(table.Caption!)).Append("</caption>");
        }

        builder.Append("<thead><tr>");
        for (var columnIndex = 0; columnIndex < table.Columns.Count; columnIndex++)
        {
            var column = table.Columns[columnIndex];
            builder.Append("<th scope=\"col\" style=\"text-align:").Append(CssAlign(column.Alignment)).Append("\">");
            if (table.Sortable)
            {
                builder.Append("<button type=\"button\" class=\"scribe-th-button\" data-col=\"").Append(columnIndex).Append("\">")
                    .Append(E(column.Header)).Append("<span class=\"scribe-sort-indicator\" aria-hidden=\"true\"></span></button>");
            }
            else
            {
                builder.Append(E(column.Header));
            }

            builder.Append("</th>");
        }

        builder.Append("</tr></thead><tbody>");
        if (table.Rows.Count == 0)
        {
            builder.Append("<tr><td colspan=\"").Append(Math.Max(1, table.Columns.Count)).Append("\" class=\"scribe-empty\">")
                .Append(E(table.EmptyText ?? "No data.")).Append("</td></tr>");
        }

        for (var rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
        {
            var row = table.Rows[rowIndex];
            builder.Append("<tr>");
            for (var columnIndex = 0; columnIndex < table.Columns.Count; columnIndex++)
            {
                var column = table.Columns[columnIndex];
                var cell = columnIndex < row.Cells.Count ? row.Cells[columnIndex] : new ScribeTableCell();
                var style = new StringBuilder();
                var alignment = cell.Alignment ?? column.Alignment;
                if (alignment != ScribeTextAlignment.Left)
                {
                    style.Append("text-align:").Append(CssAlign(alignment)).Append(';');
                }

                if (cell.BackgroundColor is { } bg) { style.Append("background:").Append(bg.ToCss()).Append(';'); }
                if (cell.TextColor is { } fg) { style.Append("color:").Append(fg.ToCss()).Append(';'); }
                if (cell.Bold == true || row.IsTotal) { style.Append("font-weight:700;"); }
                if (cell.Italic == true) { style.Append("font-style:italic;"); }
                builder.Append("<td");
                if (style.Length > 0) { builder.Append(" style=\"").Append(Attribute(style.ToString())).Append('"'); }
                builder.Append('>');
                if (cell.Image is not null)
                {
                    var image = cell.Image;
                    builder.Append("<img src=\"data:").Append(Attribute(image.MediaType)).Append(";base64,").Append(Convert.ToBase64String(image.Data)).Append("\" alt=\"")
                        .Append(Attribute(image.AltText ?? string.Empty)).Append("\" style=\"max-width:100%;height:auto\">");
                    if (!string.IsNullOrEmpty(image.Caption))
                    {
                        builder.Append("<div>").Append(E(image.Caption)).Append("</div>");
                    }
                }
                else
                {
                    builder.Append(E(cell.Text));
                }

                builder.Append("</td>");
            }

            builder.Append("</tr>");
        }

        builder.Append("</tbody></table></div>");
        if (interactive)
        {
            builder.Append("\n</div>");
        }

        builder.Append('\n');
    }

    private static void RenderToc(StringBuilder builder, IReadOnlyList<ScribeHeadingEntry> outline, ScribeTableOfContents toc)
    {
        var entries = outline.Where(entry => entry.Level <= toc.MaxLevel).ToArray();
        if (entries.Length == 0)
        {
            return;
        }

        builder.Append("<nav class=\"scribe-toc\" aria-label=\"Table of contents\">");
        builder.Append("<div class=\"scribe-toc-title\">").Append(E(toc.Title ?? "Contents")).Append("</div><ol>");
        foreach (var entry in entries)
        {
            builder.Append("<li class=\"scribe-toc-level-").Append(entry.Level).Append("\"><a href=\"#").Append(E(entry.Anchor)).Append("\">")
                .Append(E(entry.Text)).Append("</a></li>");
        }

        builder.Append("</ol></nav>\n");
    }

    private static string BuildCss(ScribeDocument document, ScribeTheme light, ScribeTheme dark)
    {
        var css = CssTemplate
            .Replace("__L_BG__", light.BackgroundColor.ToHex()).Replace("__L_SURFACE__", light.SurfaceColor.ToHex())
            .Replace("__L_TEXT__", light.TextColor.ToHex()).Replace("__L_MUTED__", light.MutedTextColor.ToHex())
            .Replace("__L_BORDER__", light.BorderColor.ToHex()).Replace("__L_PRIMARY__", light.PrimaryColor.ToHex())
            .Replace("__L_ACCENT__", light.AccentColor.ToHex()).Replace("__L_THEADBG__", light.TableHeaderBackground.ToHex())
            .Replace("__L_THEADTXT__", light.TableHeaderText.ToHex()).Replace("__L_ALT__", light.TableAlternatingRow.ToHex())
            .Replace("__L_CODEBG__", light.CodeBackground.ToHex()).Replace("__L_CODETXT__", light.CodeTextColor.ToHex())
            .Replace("__D_BG__", dark.BackgroundColor.ToHex()).Replace("__D_SURFACE__", dark.SurfaceColor.ToHex())
            .Replace("__D_TEXT__", dark.TextColor.ToHex()).Replace("__D_MUTED__", dark.MutedTextColor.ToHex())
            .Replace("__D_BORDER__", dark.BorderColor.ToHex()).Replace("__D_PRIMARY__", dark.PrimaryColor.ToHex())
            .Replace("__D_ACCENT__", dark.AccentColor.ToHex()).Replace("__D_THEADBG__", dark.TableHeaderBackground.ToHex())
            .Replace("__D_THEADTXT__", dark.TableHeaderText.ToHex()).Replace("__D_ALT__", dark.TableAlternatingRow.ToHex())
            .Replace("__D_CODEBG__", dark.CodeBackground.ToHex()).Replace("__D_CODETXT__", dark.CodeTextColor.ToHex())
            .Replace("__DANGER__", dark.DangerColor.ToHex())
            .Replace("__BODY_FONT__", FontStack(light.BodyFont, "Segoe UI, Arial, sans-serif"))
            .Replace("__HEADING_FONT__", FontStack(light.HeadingFont, "Georgia, \"Times New Roman\", serif"))
            .Replace("__MONO_FONT__", "Consolas, \"Cascadia Mono\", \"Courier New\", monospace");
        css += "\n";
        if (document.Watermark is { } watermark)
        {
            css = css.Replace("__WATERMARK_ANGLE__", watermark.Angle.ToString("0.##", CultureInfo.InvariantCulture))
                .Replace("__WATERMARK_COLOR__", watermark.Color.ToHex())
                .Replace("__WATERMARK_OPACITY__", watermark.Opacity.ToString("0.###", CultureInfo.InvariantCulture));
        }
        else
        {
            css = css.Replace("__WATERMARK_ANGLE__", "0").Replace("__WATERMARK_COLOR__", "#000000").Replace("__WATERMARK_OPACITY__", "0");
        }

        return css;
    }

    private static string FontStack(string family, string fallback)
    {
        return CssFont(family) + ", " + fallback;
    }

    private static string CssFont(string family) => "\"" + family.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Replace("\r", " ", StringComparison.Ordinal) + "\"";

    private static string CssAlign(ScribeTextAlignment alignment) => alignment switch
    {
        ScribeTextAlignment.Center => "center",
        ScribeTextAlignment.Right => "right",
        ScribeTextAlignment.Justify => "justify",
        _ => "left",
    };

    private static bool IsSafeLink(string link)
    {
        if (link.StartsWith('#'))
        {
            return true;
        }

        return Uri.TryCreate(link, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto" or "tel";
    }

    private static string E(string value) => WebUtility.HtmlEncode(value);

    private static string Attribute(string value) => WebUtility.HtmlEncode(value);
}
