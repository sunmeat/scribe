# Building, installing and publishing

Sunmeat.Scribe 1.0.0 produces exactly two release files from one package project:

- `Sunmeat.Scribe.1.0.0.nupkg`
- `Sunmeat.Scribe.1.0.0.snupkg` (SourceLink symbols)

The module projects under `src/` are compile-time project references. They are not packable and never produce separately publishable packages.

## Prerequisites

- .NET SDK 11.0.101 (pinned by `global.json`).
- .NET runtimes 8, 9, 10 and 11 to execute the full test matrix. CI installs all four; locally `dotnet --list-runtimes` must show them.
- NuGet.org access for external dependencies.

## Build, test and pack locally

```powershell
dotnet restore Sunmeat.Scribe.sln
dotnet build Sunmeat.Scribe.sln -c Release --no-restore
dotnet test tests/Sunmeat.Scribe.Tests/Sunmeat.Scribe.Tests.csproj -c Release --no-build
dotnet pack src/Sunmeat.Scribe/Sunmeat.Scribe.csproj -c Release --no-build --include-symbols -o artifacts
pwsh scripts/check-readme.ps1
pwsh scripts/check-package.ps1 -ArtifactsDirectory artifacts
pwsh scripts/test-consumer.ps1 -ArtifactsDirectory artifacts
```

PowerShell equivalents on Linux/macOS (with `pwsh` installed) are `scripts/check-readme.ps1`, `scripts/check-package.ps1`, `scripts/test-consumer.ps1`; Bash equivalents are `scripts/check-readme.sh`, `scripts/check-package.sh`, `scripts/test-consumer.sh` and expect Bash 4+ and Python 3 for package checks.

`check-package.*` asserts the single package, all 12 module assemblies plus XML docs for each of four TFMs, only external dependencies in the nuspec, embedded DejaVu fonts and SourceLink PDBs in the `.snupkg`. The consumer test copies the committed project in `consumer/` outside the solution, creates a local feed containing only the one `.nupkg`, adds the package with `dotnet add package Sunmeat.Scribe --version 1.0.0 --source <feed>`, and runs the smoke test on .NET 8, 9, 10 and 11.

## Installing from local artifacts

```shell
dotnet add package Sunmeat.Scribe --version 1.0.0 --source C:\Users\Alex\GitHub\scribe\artifacts
```

or add the artifacts folder as a named NuGet source and use the regular command:

```shell
dotnet nuget add source C:\Users\Alex\GitHub\scribe\artifacts --name scribe-local
dotnet add package Sunmeat.Scribe --version 1.0.0
```

After publication the same command works with NuGet.org:

```shell
dotnet add package Sunmeat.Scribe --version 1.0.0
```

## GitHub Actions publication (manual approval only)

`.github/workflows/publish.yml` is the only publishing workflow. It has no push or schedule trigger; it can only be started manually via **Actions → Publish Sunmeat.Scribe 1.0.0 (manual approval required) → Run workflow**. The input must be exactly `1.0.0`.

Before first use, a maintainer must:

1. Create a protected GitHub environment named `nuget` with required reviewers.
2. Add a NuGet.org API key with package push permission as the environment secret `NUGET_API_KEY` (or configure NuGet.org Trusted Publishing for this repository/workflow/environment and adapt the final push step).
3. Ensure the workflow runs from `main` and the CI run for the same commit is green.

The workflow restores, builds, runs all tests, packs the single package directly from `src/Sunmeat.Scribe/Sunmeat.Scribe.csproj`, validates package and README, runs the isolated consumer test, then pushes exactly `Sunmeat.Scribe.1.0.0.nupkg` and `Sunmeat.Scribe.1.0.0.snupkg` with `--skip-duplicate`.

**Do not run this workflow without explicit release approval.** NuGet package versions are immutable once published; unlisting does not delete a version. This repository's release preparation has not published the package.

## Manual equivalent

```powershell
$env:NUGET_API_KEY = '<from your secret store, never commit it>'
dotnet nuget push artifacts/Sunmeat.Scribe.1.0.0.nupkg --api-key $env:NUGET_API_KEY --source https://api.nuget.org/v3/index.json --skip-duplicate
dotnet nuget push artifacts/Sunmeat.Scribe.1.0.0.snupkg --api-key $env:NUGET_API_KEY --source https://api.nuget.org/v3/index.json --skip-duplicate
Remove-Item Env:\NUGET_API_KEY
```

Never publish from an uncommitted or untested tree. Record the final commit SHA, CI run and package hashes in [RELEASE_READINESS.md](https://github.com/sunmeat/scribe/blob/main/RELEASE_READINESS.md).
