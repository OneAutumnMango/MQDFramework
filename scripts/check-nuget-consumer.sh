#!/usr/bin/env bash
# Usage: check-nuget-consumer.sh <feed-dir> <version>
# Builds a throwaway net472 library that references MQDModding.MQDFramework <version> from <feed-dir> and checks that
# the framework DLLs are compile-time only (not copied to the output). Prints "OK: ..." (exit 0) or "FAIL: ..." (exit 1).
set -uo pipefail

feed="${1:?usage: check-nuget-consumer.sh <feed-dir> <version>}"
version="${2:?usage: check-nuget-consumer.sh <feed-dir> <version>}"

if [ ! -d "$feed" ]; then
  echo "FAIL: feed directory $feed does not exist"
  exit 1
fi
feed="$(cd "$feed" && pwd)"
# On Git Bash / MSYS the dotnet CLI needs a Windows path in NuGet.config.
if command -v cygpath >/dev/null 2>&1; then
  feed="$(cygpath -m "$feed")"
fi
# The feed path goes into XML: escape & < > ".
# (sed, not ${var//pat/repl}: on bash 5.2 an unquoted & in the replacement means the matched text.)
feed_xml="$(printf '%s' "$feed" | sed -e 's/&/\&amp;/g' -e 's/</\&lt;/g' -e 's/>/\&gt;/g' -e 's/"/\&quot;/g')"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

cat > "$work/NuGet.config" <<CONFIG
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="feed" value="$feed_xml" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
    <add key="bepinex" value="https://nuget.bepinex.dev/v3/index.json" />
  </packageSources>
</configuration>
CONFIG

cat > "$work/Probe.csproj" <<PROJ
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net472</TargetFramework>
    <AssemblyName>Probe</AssemblyName>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NETFramework.ReferenceAssemblies" Version="1.0.3" PrivateAssets="all" />
    <PackageReference Include="BepInEx.Core" Version="5.4.21" PrivateAssets="all" ExcludeAssets="runtime" />
    <PackageReference Include="UnityEngine.Modules" Version="2018.4.0" PrivateAssets="all" ExcludeAssets="runtime" />
    <PackageReference Include="MQDModding.MQDFramework" Version="$version" />
  </ItemGroup>
</Project>
PROJ

cat > "$work/Probe.cs" <<'SRC'
using System;

public static class Probe
{
    public static Type[] Types() => new[] { typeof(MQDFramework.FrameworkPlugin), typeof(MQDFramework.Modding.ModManager) };
}
SRC

log="$work/build.log"
pkgs="$work/packages"
if command -v cygpath >/dev/null 2>&1; then
  pkgs="$(cygpath -m "$pkgs")"
fi
# Restore into a private packages folder so a version already in the global cache can't mask a broken package.
if ! (cd "$work" && dotnet build -c Release -nodeReuse:false -p:RestorePackagesPath="$pkgs" > "$log" 2>&1); then
  tail -n 30 "$log"
  echo "FAIL: consumer build against MQDModding.MQDFramework $version from $feed failed"
  exit 1
fi

copied="$(find "$work/bin/Release/net472" -name 'MQDFramework*.dll' 2>/dev/null)"
if [ -n "$copied" ]; then
  echo "FAIL: framework DLLs were copied to the consumer output: $copied"
  exit 1
fi
if [ ! -f "$work/bin/Release/net472/Probe.dll" ]; then
  echo "FAIL: consumer output has no Probe.dll"
  exit 1
fi

echo "OK: consumer built against MQDModding.MQDFramework $version and no MQDFramework*.dll was copied to its output"
