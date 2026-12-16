param(
    [string]$ArtifactsDirectory = (Join-Path (Split-Path -Parent $PSScriptRoot) 'artifacts'),
    [switch]$KeepTemporary
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$art = [IO.Path]::GetFullPath($ArtifactsDirectory)
$nupkg = Join-Path $art 'Sunmeat.Scribe.1.0.0.nupkg'
$snupkg = Join-Path $art 'Sunmeat.Scribe.1.0.0.snupkg'
if (-not (Test-Path $nupkg)) { throw "Missing single package artifact: $nupkg" }
if (-not (Test-Path $snupkg)) { throw "Missing single symbol package artifact: $snupkg" }
if (@(Get-ChildItem $art -File | Where-Object { $_.Name -like '*.nupkg' }).Count -ne 1) { throw 'Artifacts directory must contain exactly one .nupkg' }

$source = Join-Path $root 'consumer\Sunmeat.Scribe.Consumer'
$tempRoot = Join-Path ([IO.Path]::GetTempPath()) ('scribe-consumer-' + [Guid]::NewGuid().ToString('N'))
$feed = Join-Path $tempRoot 'feed'
$app = Join-Path $tempRoot 'app'
$packages = Join-Path $tempRoot 'packages'
New-Item -ItemType Directory -Path $feed, $app | Out-Null
Copy-Item $nupkg (Join-Path $feed 'Sunmeat.Scribe.1.0.0.nupkg')
Copy-Item (Join-Path $source 'Sunmeat.Scribe.Consumer.csproj') (Join-Path $app 'Sunmeat.Scribe.Consumer.csproj')
Copy-Item (Join-Path $source 'Program.cs') (Join-Path $app 'Program.cs')
$feedXml = [Security.SecurityElement]::Escape($feed)
$config = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="scribe-local" value="$feedXml" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
"@
[IO.File]::WriteAllText((Join-Path $app 'NuGet.Config'), $config, [Text.UTF8Encoding]::new($false))
if (@(Get-ChildItem $feed -Filter '*.nupkg').Count -ne 1) { throw 'Local feed must contain exactly one Scribe package' }

$oldPackages = $env:NUGET_PACKAGES
$env:NUGET_PACKAGES = $packages
$success = $false
try {
    Push-Location $app
    try {
        Write-Host 'Adding Sunmeat.Scribe 1.0.0 from the single-package local feed...'
        & dotnet add Sunmeat.Scribe.Consumer.csproj package Sunmeat.Scribe --version 1.0.0 --source $feed --no-restore 2>&1 | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw 'dotnet add package failed' }
        & dotnet restore --nologo 2>&1 | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw 'dotnet restore failed' }
        & dotnet build -c Release --no-restore --nologo 2>&1 | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw 'consumer build failed' }
    }
    finally { Pop-Location }

    $projectText = Get-Content (Join-Path $app 'Sunmeat.Scribe.Consumer.csproj') -Raw
    if ($projectText -notmatch 'PackageReference Include="Sunmeat\.Scribe" Version="1\.0\.0"') { throw 'dotnet add package did not add the expected PackageReference' }
    if ($projectText -match 'ProjectReference') { throw 'consumer must not use ProjectReference' }
    $assets = Get-Content (Join-Path $app 'obj\project.assets.json') -Raw
    if ($assets -notmatch '"Sunmeat\.Scribe/1\.0\.0"') { throw 'isolated restore assets do not contain Sunmeat.Scribe/1.0.0' }

    $globalRuntimes = (& dotnet --list-runtimes 2>&1) -join "`n"
    $hasGlobal8 = $globalRuntimes -match 'Microsoft\.NETCore\.App 8\.'
    $userDotnet = Join-Path $env:USERPROFILE '.dotnet\dotnet.exe'
    foreach ($tfm in @('net8.0', 'net9.0', 'net10.0', 'net11.0')) {
        $dll = Join-Path $app "bin\Release\$tfm\Sunmeat.Scribe.Consumer.dll"
        $out = Join-Path $tempRoot "out\$tfm"
        if ($tfm -eq 'net8.0' -and -not $hasGlobal8 -and (Test-Path $userDotnet)) {
            # Local developer machine may keep .NET 8 in the user-wide runtime folder.
            Push-Location $tempRoot
            try { $runOutput = & $userDotnet $dll $out 2>&1 } finally { Pop-Location }
        }
        else {
            $runOutput = & dotnet $dll $out 2>&1
        }
        $runOutput | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw "Consumer failed on $tfm with exit code $LASTEXITCODE" }
        if (-not (($runOutput -join "`n") -match 'CONSUMER SMOKE PASSED')) { throw "Consumer on $tfm did not report success" }
    }
    $success = $true
    Write-Host "Isolated consumer tests passed on .NET 8, 9, 10 and 11. Temporary directory: $tempRoot" -ForegroundColor Green
}
finally {
    if ($null -eq $oldPackages) { Remove-Item Env:\NUGET_PACKAGES -ErrorAction SilentlyContinue } else { $env:NUGET_PACKAGES = $oldPackages }
    if ($success -and -not $KeepTemporary) { Remove-Item $tempRoot -Recurse -Force -ErrorAction SilentlyContinue }
    elseif (-not $success) { Write-Host "Temporary consumer directory kept for diagnosis: $tempRoot" -ForegroundColor Yellow }
}
