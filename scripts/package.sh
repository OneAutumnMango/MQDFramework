#!/usr/bin/env bash
# Usage: package.sh <version> <outdir>
# Packages the Release build into <outdir>: a BepInEx-layout zip plus the loose DLLs and XML docs.
set -euo pipefail

version="${1:?usage: package.sh <version> <outdir>}"
outdir="${2:?usage: package.sh <version> <outdir>}"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
bin="$root/src/MQDFramework/bin/Release/net472"
files=(MQDFramework.dll MQDFramework.Core.dll MQDFramework.xml MQDFramework.Core.xml)

for f in "${files[@]}"; do
  if [ ! -f "$bin/$f" ]; then
    echo "Missing build output: $bin/$f (run 'dotnet build MQDFramework.sln -c Release' first)" >&2
    exit 1
  fi
done
if [ ! -f "$root/LICENSE" ]; then
  echo "Missing $root/LICENSE" >&2
  exit 1
fi

# Run each candidate instead of using `command -v`: on Windows `python3` can be the Microsoft Store stub, which exists but fails.
if python3 -c '' >/dev/null 2>&1; then
  py=python3
elif python -c '' >/dev/null 2>&1; then
  py=python
else
  echo "python3 or python is required to create the zip" >&2
  exit 1
fi

mkdir -p "$outdir"
outdir="$(cd "$outdir" && pwd)"
zip="$outdir/MQDFramework-$version-BepInEx.zip"
rm -f "$zip"

stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
plugin_dir="$stage/BepInEx/plugins/MQDFramework"
mkdir -p "$plugin_dir"
cp "$bin/MQDFramework.dll" "$bin/MQDFramework.Core.dll" "$root/LICENSE" "$plugin_dir/"

(cd "$stage" && "$py" -m zipfile -c "$zip" BepInEx)
cp "$bin/MQDFramework.dll" "$bin/MQDFramework.Core.dll" "$bin/MQDFramework.xml" "$bin/MQDFramework.Core.xml" "$outdir/"
echo "Packaged $zip"
