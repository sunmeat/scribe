# Isolated NuGet consumer test

This directory is **not** part of `Sunmeat.Scribe.sln` and contains no `ProjectReference`.
The script adds the single normal NuGet dependency with `dotnet add package`:

```xml
dotnet add package Sunmeat.Scribe --version 1.0.0 --source <feed> --no-restore
```

`scripts/test-consumer.ps1` and `scripts/test-consumer.sh` copy these files to a
temporary directory outside the solution, create a local feed containing **only**
`Sunmeat.Scribe.1.0.0.nupkg`, add the package with `dotnet add package`, build the
consumer for .NET 8/9/10/11 and run the smoke test on every installed runtime.
NuGet.org is used only for external dependencies.
