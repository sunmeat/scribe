param([string]$ArtifactsDirectory = (Join-Path (Split-Path -Parent $PSScriptRoot) 'artifacts'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path -Parent $PSScriptRoot
$dir = [IO.Path]::GetFullPath($ArtifactsDirectory)
$failures = [System.Collections.Generic.List[string]]::new()
$tfmList = @('net8.0', 'net9.0', 'net10.0', 'net11.0')
$modules = @('Sunmeat.Scribe', 'Sunmeat.Scribe.Core', 'Sunmeat.Scribe.Pdf', 'Sunmeat.Scribe.Word', 'Sunmeat.Scribe.Excel', 'Sunmeat.Scribe.PowerPoint', 'Sunmeat.Scribe.Html', 'Sunmeat.Scribe.Markdown', 'Sunmeat.Scribe.Csv', 'Sunmeat.Scribe.Charts', 'Sunmeat.Scribe.Barcodes', 'Sunmeat.Scribe.Templates')
$external = [ordered]@{ 'DocumentFormat.OpenXml' = '3.5.1'; 'Markdig' = '1.6.0'; 'PDFsharp' = '6.2.4'; 'SkiaSharp' = '3.119.2'; 'SkiaSharp.NativeAssets.Linux.NoDependencies' = '3.119.2'; 'System.Security.Cryptography.Pkcs' = '8.0.2'; 'ZXing.Net' = '0.16.11' }
$metaFiles = @('README.md', 'README.uk.md', 'CHANGELOG.md', 'LICENSE', 'THIRD-PARTY-NOTICES.md', 'scribe.png', 'licenses/LICENSE_DEJAVU')
function Add-Failure([string]$message) { $script:failures.Add($message) }
function Get-ChildElement($node, [string]$localName) {
    foreach ($child in $node.ChildNodes) { if ($child.NodeType -eq 'Element' -and $child.LocalName -eq $localName) { return $child } }
    return $null
}
function Get-EntryText($entry) {
    $reader = New-Object IO.StreamReader($entry.Open())
    try { return $reader.ReadToEnd() } finally { $reader.Close() }
}
function Get-EntryBytes($entry) {
    $memory = New-Object IO.MemoryStream
    $stream = $entry.Open()
    try { $stream.CopyTo($memory) } finally { $stream.Close() }
    return $memory.ToArray()
}
if (-not (Test-Path $dir)) { Write-Host "Artifacts directory not found: $dir" -ForegroundColor Red; exit 1 }
$packageFiles = @(Get-ChildItem $dir -File | Sort-Object Name)
$nupkgs = @($packageFiles | Where-Object { $_.Name -like '*.nupkg' })
$snupkgs = @($packageFiles | Where-Object { $_.Name -like '*.snupkg' })
if ($nupkgs.Count -ne 1) { Add-Failure "Expected exactly one .nupkg, found $($nupkgs.Count): $($nupkgs.Name -join ', ')" }
if ($snupkgs.Count -ne 1) { Add-Failure "Expected exactly one .snupkg, found $($snupkgs.Count): $($snupkgs.Name -join ', ')" }
if ($packageFiles.Count -ne 2) { Add-Failure "Unexpected artifact files: $($packageFiles.Name -join ', ')" }
if ($nupkgs.Count -eq 1 -and $nupkgs[0].Name -ne 'Sunmeat.Scribe.1.0.0.nupkg') { Add-Failure "Unexpected nupkg name: $($nupkgs[0].Name)" }
if ($snupkgs.Count -eq 1 -and $snupkgs[0].Name -ne 'Sunmeat.Scribe.1.0.0.snupkg') { Add-Failure "Unexpected snupkg name: $($snupkgs[0].Name)" }

if ($nupkgs.Count -eq 1) {
    $zip = [IO.Compression.ZipFile]::OpenRead($nupkgs[0].FullName)
    try {
        $map = @{}
        foreach ($entry in $zip.Entries) { $map[$entry.FullName] = $entry }
        $nuspecName = @($map.Keys | Where-Object { $_ -match '^[^/]+\.nuspec$' }) | Select-Object -First 1
        if (-not $nuspecName) { Add-Failure 'nupkg has no root nuspec' }
        else {
            [xml]$document = Get-EntryText $map[$nuspecName]
            $metadata = $document.SelectSingleNode("/*[local-name()='package']/*[local-name()='metadata']")
            function Get-Meta([string]$name) { $node = Get-ChildElement $metadata $name; if ($node) { return $node.InnerText }; return $null }
            if ((Get-Meta 'id') -ne 'Sunmeat.Scribe') { Add-Failure "id is not Sunmeat.Scribe: $(Get-Meta 'id')" }
            if ((Get-Meta 'version') -ne '1.0.0') { Add-Failure "version is not 1.0.0: $(Get-Meta 'version')" }
            if ((Get-Meta 'readme') -ne 'README.md') { Add-Failure "readme metadata is not README.md: $(Get-Meta 'readme')" }
            if ((Get-Meta 'icon') -ne 'scribe.png') { Add-Failure "icon metadata is not scribe.png: $(Get-Meta 'icon')" }
            $license = Get-ChildElement $metadata 'license'
            if (-not $license -or $license.GetAttribute('type') -ne 'expression' -or $license.InnerText -ne 'MIT') { Add-Failure 'license is not MIT expression' }
            $repository = Get-ChildElement $metadata 'repository'
            if (-not $repository -or $repository.GetAttribute('url') -ne 'https://github.com/sunmeat/scribe') { Add-Failure 'repository URL is incorrect or missing' }
            if (-not $repository.GetAttribute('commit')) { Add-Failure 'repository commit metadata is missing' }
            $description = Get-Meta 'description'
            if (-not $description -or $description.Length -lt 40) { Add-Failure 'package description is missing or too short' }
            $dependencies = Get-ChildElement $metadata 'dependencies'
            if (-not $dependencies) { Add-Failure 'nuspec has no dependencies element' }
            else {
                $groups = @($dependencies.ChildNodes | Where-Object { $_.NodeType -eq 'Element' -and $_.LocalName -eq 'group' })
                if ($groups.Count -ne 4) { Add-Failure "Expected 4 dependency groups, found $($groups.Count)" }
                $seenTfms = @()
                foreach ($group in $groups) {
                    $tfm = $group.GetAttribute('targetFramework')
                    $seenTfms += $tfm
                    $actual = @{}
                    foreach ($dependency in $group.ChildNodes) {
                        if ($dependency.NodeType -ne 'Element' -or $dependency.LocalName -ne 'dependency') { continue }
                        $id = $dependency.GetAttribute('id')
                        $version = $dependency.GetAttribute('version')
                        if ($id -like 'Sunmeat.*') { Add-Failure "Internal project dependency must not be in nuspec: $id" }
                        $actual[$id] = $version
                    }
                    $expectedIds = @($external.Keys | Sort-Object)
                    $actualIds = @($actual.Keys | Sort-Object)
                    if (($expectedIds -join '|') -ne ($actualIds -join '|')) { Add-Failure "$tfm dependency set differs: $($actualIds -join ', ')" }
                    foreach ($id in $external.Keys) { if ($actual.ContainsKey($id) -and $actual[$id] -ne $external[$id]) { Add-Failure "$tfm dependency $id version $($actual[$id]) != $($external[$id])" } }
                }
                if ((@($seenTfms | Sort-Object) -join '|') -ne (($tfmList | Sort-Object) -join '|')) { Add-Failure "Dependency groups target frameworks differ: $($seenTfms -join ', ')" }
            }
        }
        foreach ($file in $metaFiles) { if (-not $map.ContainsKey($file)) { Add-Failure "nupkg missing root file: $file" } }
        foreach ($tfm in $tfmList) {
            $libDlls = @($map.Keys | Where-Object { $_ -match "^lib/$([regex]::Escape($tfm))/[^/]+\.dll$" } | Sort-Object)
            $libXmls = @($map.Keys | Where-Object { $_ -match "^lib/$([regex]::Escape($tfm))/[^/]+\.xml$" } | Sort-Object)
            $expectedDlls = @($modules | ForEach-Object { "lib/$tfm/$_.dll" } | Sort-Object)
            $expectedXmls = @($modules | ForEach-Object { "lib/$tfm/$_.xml" } | Sort-Object)
            if (($libDlls -join '|') -ne ($expectedDlls -join '|')) { Add-Failure "$tfm DLL set differs: $($libDlls -join ', ')" }
            if (($libXmls -join '|') -ne ($expectedXmls -join '|')) { Add-Failure "$tfm XML documentation set differs" }
        }
        $allLib = @($map.Keys | Where-Object { $_ -like 'lib/*' -and $_ -match '\.(dll|xml)$' })
        if ($allLib.Count -ne 96) { Add-Failure "Expected 96 lib archive entries (48 DLL + 48 XML), found $($allLib.Count)" }
        $pdfDll = $map['lib/net10.0/Sunmeat.Scribe.Pdf.dll']
        if ($pdfDll) {
            $text = [Text.Encoding]::UTF8.GetString((Get-EntryBytes $pdfDll))
            foreach ($font in @('DejaVuSans.ttf', 'DejaVuSans-Bold.ttf', 'DejaVuSans-Oblique.ttf', 'DejaVuSans-BoldOblique.ttf', 'DejaVuSansMono.ttf', 'DejaVuSerif.ttf', 'DejaVuSerif-Bold.ttf')) {
                if (-not $text.Contains("Sunmeat.Scribe.Pdf.Fonts.$font")) { Add-Failure "PDF assembly missing embedded font resource: $font" }
            }
        }
    }
    finally { $zip.Dispose() }
}

if ($snupkgs.Count -eq 1) {
    $zip = [IO.Compression.ZipFile]::OpenRead($snupkgs[0].FullName)
    try {
        $map = @{}
        foreach ($entry in $zip.Entries) { $map[$entry.FullName] = $entry }
        $expectedPdbs = @($tfmList | ForEach-Object { $tfm = $_; $modules | ForEach-Object { "lib/$tfm/$_.pdb" } } | Sort-Object)
        $actualPdbs = @($map.Keys | Where-Object { $_ -like 'lib/*' -and $_ -like '*.pdb' } | Sort-Object)
        if (($expectedPdbs -join '|') -ne ($actualPdbs -join '|')) { Add-Failure "Symbol package PDB set differs (expected 48 PDBs)" }
        $sourcelinkPdbs = 0
        foreach ($pdb in $actualPdbs) {
            $bytes = Get-EntryBytes $map[$pdb]
            $text = [Text.Encoding]::UTF8.GetString($bytes)
            if ($text.Contains('raw.githubusercontent.com/sunmeat/scribe')) { $sourcelinkPdbs++ }
        }
        if ($sourcelinkPdbs -ne $actualPdbs.Count) { Add-Failure "SourceLink repository URL present in only $sourcelinkPdbs of $($actualPdbs.Count) PDBs" }
    }
    finally { $zip.Dispose() }
}

if ($failures.Count -gt 0) {
    $failures | ForEach-Object { Write-Host "PACKAGE CHECK: $_" -ForegroundColor Red }
    exit 1
}
Write-Host "Package checks passed: 1 package + 1 symbol package, 4 TFMs, 12 assemblies and XML docs per TFM, external dependencies only, embedded fonts, SourceLink PDBs." -ForegroundColor Green
