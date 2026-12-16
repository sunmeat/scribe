param([string]$ArtifactsDirectory = (Join-Path (Split-Path -Parent $PSScriptRoot) 'artifacts'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path -Parent $PSScriptRoot
$dir = [IO.Path]::GetFullPath($ArtifactsDirectory)
if (-not (Test-Path $dir)) { Write-Host "Artifacts directory not found: $dir" -ForegroundColor Red; exit 1 }
$expected = @('Sunmeat.Scribe','Sunmeat.Scribe.Core','Sunmeat.Scribe.Pdf','Sunmeat.Scribe.Word','Sunmeat.Scribe.Excel','Sunmeat.Scribe.PowerPoint','Sunmeat.Scribe.Html','Sunmeat.Scribe.Markdown','Sunmeat.Scribe.Csv','Sunmeat.Scribe.Charts','Sunmeat.Scribe.Barcodes','Sunmeat.Scribe.Templates')
$failures = [System.Collections.Generic.List[string]]::new()
$packages = Get-ChildItem $dir -Filter '*.nupkg' | Where-Object { $_.Name -notmatch '\.symbols\.nupkg$' }
if ($packages.Count -ne $expected.Count) { $failures.Add("Expected $($expected.Count) packages, found $($packages.Count)") }
foreach ($id in $expected) {
    $package = $packages | Where-Object { $_.Name -ieq "$id.1.0.0.nupkg" } | Select-Object -First 1
    if (-not $package) { $failures.Add("Missing package $id 1.0.0"); continue }
    $zip = [IO.Compression.ZipFile]::OpenRead($package.FullName)
    try {
        $names = $zip.Entries | ForEach-Object { $_.FullName }
        $nuspec = $names | Where-Object { $_ -match '^[^/]+\.nuspec$' } | Select-Object -First 1
        if (-not $nuspec) { $failures.Add("$id missing nuspec"); continue }
        $reader = New-Object IO.StreamReader($zip.GetEntry($nuspec).Open())
        [xml]$xml = $reader.ReadToEnd(); $reader.Close()
        $meta = $xml.package.metadata
        if ($meta.id -ne $id) { $failures.Add("$id nuspec id mismatch: $($meta.id)") }
        if ($meta.version -ne '1.0.0') { $failures.Add("$id version $($meta.version)") }
        if ($meta.license.type -ne 'expression' -or $meta.license.'#text' -ne 'MIT') { $failures.Add("$id license not MIT expression") }
        if ($meta.repository.url -ne 'https://github.com/sunmeat/scribe') { $failures.Add("$id repository.url incorrect") }
        foreach ($lib in @('net8.0','net9.0','net10.0','net11.0')) { if (-not ($names | Where-Object { $_ -like "lib/$lib/*.dll" })) { $failures.Add("$id missing lib/$lib DLL") } }
        foreach ($doc in @('README.md','README.uk.md','scribe.png')) { if (-not ($names -contains $doc)) { $failures.Add("$id missing $doc") } }
        if ($id -eq 'Sunmeat.Scribe.Pdf' -and -not ($names | Where-Object { $_ -like 'licenses/*' })) { $failures.Add("$id missing bundled font license") }
        if ($id -eq 'Sunmeat.Scribe.Pdf') { if (($names | Where-Object { $_ -like 'lib/*/Sunmeat.Scribe.Pdf.dll' }).Count -ne 4) { $failures.Add("$id should contain 4 lib DLLs") } }
    }
    finally { $zip.Dispose() }
}
$symbols = @(Get-ChildItem $dir -Filter '*.snupkg').Count
if ($symbols -ne $expected.Count) { $failures.Add("Expected $($expected.Count) symbol packages, found $symbols") }
if ($failures.Count -gt 0) { $failures | ForEach-Object { Write-Host "PACKAGE CHECK: $_" -ForegroundColor Red }; exit 1 }
Write-Host "Package checks passed: $($packages.Count) packages + $symbols symbol packages in $dir" -ForegroundColor Green
