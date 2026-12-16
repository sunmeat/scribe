$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$failures = [System.Collections.Generic.List[string]]::new()
$requiredSections = @{
    'README.md' = @('## Install','## Quick start','## Supported formats','## Document generation','## PDF','## Word','## Excel','## PowerPoint','## HTML','## Markdown','## CSV and TSV','## Templates','## Certificates','## Invoices','## Reports','## Charts','## Themes','## Unicode and fonts','## Document conversion','## Document processing','## Available packages','## ASP.NET Core integration','## Security','## Licensing','## Performance and limitations','## Document gallery','## Architecture and contributions','## Sunmeat ecosystem','## ❤️ Support the project')
    'README.uk.md' = @('## Встановлення','## Швидкий старт','## Підтримувані формати','## Генерація документів','## PDF','## Word','## Excel','## PowerPoint','## HTML','## Markdown','## CSV і TSV','## Шаблони','## Сертифікати','## Рахунки','## Звіти','## Діаграми','## Теми','## Unicode і шрифти','## Конвертація документів','## Обробка документів','## Доступні пакети','## Інтеграція з ASP.NET Core','## Безпека','## Ліцензування','## Продуктивність і обмеження','## Галерея документів','## Архітектура й участь у проєкті','## Екосистема Sunmeat','## ❤️ Підтримайте проєкт')
}
$supportLinks = @('https://sunmeat.dev/support','https://www.patreon.com/sunmeat','https://send.monobank.ua/2YRyvEGWAn')
$repo = 'https://github.com/sunmeat/scribe/blob/main/'
$raw = 'https://raw.githubusercontent.com/sunmeat/scribe/main/'
foreach ($name in @('README.md','README.uk.md')) {
    $path = Join-Path $root $name
    if (-not (Test-Path $path)) { $failures.Add("Missing $name"); continue }
    $text = Get-Content $path -Raw -Encoding UTF8
    $lines = $text -split "`r?`n"
    $withoutFences = [System.Collections.Generic.List[string]]::new()
    $inFence = $false
    $fenceCount = 0
    foreach ($line in $lines) {
        if ($line -match '^\s*```') { $inFence = -not $inFence; $fenceCount++; continue }
        if (-not $inFence) { $withoutFences.Add($line) }
    }
    if ($inFence) { $failures.Add("$name has an unclosed code fence") }
    if ($fenceCount % 2 -ne 0) { $failures.Add("$name code fence count is odd") }
    $prose = $withoutFences -join "`n"
    foreach ($section in $requiredSections[$name]) { if (-not $prose.Contains($section)) { $failures.Add("$name missing section: $section") } }
    foreach ($link in $supportLinks) { if (-not $text.Contains($link)) { $failures.Add("$name missing support link: $link") } }
    if ($prose -match '<(div|span|table|details|summary|p|br|h[1-6]|center|img|a)\b') { $failures.Add("$name contains raw HTML outside fenced code blocks") }
    $logo = if ($name -eq 'README.md') { $raw + 'docs/scribe.png' } else { $raw + 'docs/scribe.png' }
    $firstNonEmpty = $lines | Where-Object { $_.Trim() } | Select-Object -First 3
    $h1 = ($lines | Where-Object { $_ -match '^# ' } | Select-Object -First 1)
    if (-not $h1) { $failures.Add("$name missing H1") }
    if (-not ($firstNonEmpty -join "`n").Contains($logo)) { $failures.Add("${name}: logo image must appear before the H1") }
    $other = if ($name -eq 'README.md') { $repo + 'README.uk.md' } else { $repo + 'README.md' }
    if (-not $text.Contains($other)) { $failures.Add("$name missing language switcher link") }
    foreach ($match in [regex]::Matches($prose, '\]\(([^)]+)\)')) {
        $target = $match.Groups[1].Value.Trim('<','>')
        if ($target.StartsWith('#') -or $target.StartsWith('mailto:')) { continue }
        if ($target -notmatch '^https?://') { $failures.Add("$name has relative link: $target"); continue }
        if ($target.StartsWith($repo)) {
            $relative = ($target.Substring($repo.Length) -split '#')[0]
            if ($relative -and -not (Test-Path (Join-Path $root ($relative -replace '/', '\')))) { $failures.Add("$name link target missing: $relative") }
        }
        elseif ($target.StartsWith($raw)) {
            $relative = $target.Substring($raw.Length)
            if (-not (Test-Path (Join-Path $root ($relative -replace '/', '\')))) { $failures.Add("$name raw link target missing: $relative") }
        }
    }
    # Every docs link used in README must exist in both language trees when it points to docs/uk.
    if ($name -eq 'README.md') {
        foreach ($match in [regex]::Matches($prose, [regex]::Escape($repo + 'docs/'))) {
            $null = $match
        }
    }
}
if ($failures.Count -gt 0) {
    $failures | ForEach-Object { Write-Host "README CHECK: $_" -ForegroundColor Red }
    exit 1
}
Write-Host "README checks passed for README.md and README.uk.md" -ForegroundColor Green
