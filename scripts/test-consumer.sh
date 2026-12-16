#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
art="${1:-$root/artifacts}"
art="$(cd "$art" && pwd)"
nupkg="$art/Sunmeat.Scribe.1.0.0.nupkg"
snupkg="$art/Sunmeat.Scribe.1.0.0.snupkg"
[ -f "$nupkg" ] || { echo "Missing single package artifact: $nupkg" >&2; exit 1; }
[ -f "$snupkg" ] || { echo "Missing single symbol package artifact: $snupkg" >&2; exit 1; }
[ "$(find "$art" -maxdepth 1 -type f -name '*.nupkg' | wc -l | tr -d ' ')" = "1" ] || { echo 'Artifacts directory must contain exactly one .nupkg' >&2; exit 1; }
for version in 8 9 10 11; do
  if ! dotnet --list-runtimes | grep -q "Microsoft.NETCore.App $version\."; then
    echo "Missing .NET $version runtime; install all four runtimes before running this consumer test." >&2
    exit 1
  fi
done

source_dir="$root/consumer/Sunmeat.Scribe.Consumer"
tmp="$(mktemp -d "${TMPDIR:-/tmp}/scribe-consumer-XXXXXX")"
feed="$tmp/feed"
app="$tmp/app"
packages="$tmp/packages"
mkdir -p "$feed" "$app"
cp "$nupkg" "$feed/Sunmeat.Scribe.1.0.0.nupkg"
cp "$source_dir/Sunmeat.Scribe.Consumer.csproj" "$app/Sunmeat.Scribe.Consumer.csproj"
cp "$source_dir/Program.cs" "$app/Program.cs"
feed_config="$feed"
if command -v cygpath >/dev/null 2>&1; then
  feed_config="$(cygpath -w "$feed")"
fi
cat > "$app/NuGet.Config" <<EOF
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="scribe-local" value="$feed_config" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
EOF
success=0
cleanup() {
  if [ "$success" = "1" ] && [ "${KEEP_CONSUMER_TEMP:-0}" != "1" ]; then
    rm -rf "$tmp"
  else
    echo "Temporary consumer directory kept: $tmp" >&2
  fi
}
trap cleanup EXIT
export NUGET_PACKAGES="$packages"
cd "$app"
echo 'Adding Sunmeat.Scribe 1.0.0 from the single-package local feed...'
dotnet add Sunmeat.Scribe.Consumer.csproj package Sunmeat.Scribe --version 1.0.0 --source "$feed" --no-restore
dotnet restore --nologo
dotnet build -c Release --no-restore --nologo
grep -q 'PackageReference Include="Sunmeat.Scribe" Version="1.0.0"' Sunmeat.Scribe.Consumer.csproj || { echo 'dotnet add package did not add the expected reference' >&2; exit 1; }
if grep -q 'ProjectReference' Sunmeat.Scribe.Consumer.csproj; then echo 'consumer must not contain ProjectReference' >&2; exit 1; fi
grep -q '"Sunmeat.Scribe/1.0.0"' obj/project.assets.json || { echo 'isolated restore assets do not contain Sunmeat.Scribe/1.0.0' >&2; exit 1; }
for tfm in net8.0 net9.0 net10.0 net11.0; do
  dll="$app/bin/Release/$tfm/Sunmeat.Scribe.Consumer.dll"
  out="$tmp/out/$tfm"
  echo "Running isolated consumer on $tfm..."
  dotnet "$dll" "$out"
done
success=1
echo 'Isolated consumer tests passed on .NET 8, 9, 10 and 11.'
