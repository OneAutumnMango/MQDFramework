#!/usr/bin/env bash
# Usage: check-tag-version.sh <tag>
# Exits 0 if <tag> equals the version in the [BepInPlugin] attribute of FrameworkPlugin.cs.
set -euo pipefail

tag="${1:?usage: check-tag-version.sh <tag>}"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source_file="$root/src/MQDFramework/FrameworkPlugin.cs"

# LC_ALL: Git Bash's default locale rejects grep -P.
version="$(LC_ALL=C.UTF-8 grep -oP '\[BepInPlugin\([^,]+, *[^,]+, *"\K[^"]+' "$source_file" || true)"
if [ -z "$version" ]; then
  echo "Could not parse the [BepInPlugin] version from $source_file" >&2
  exit 1
fi

if [ "$tag" != "$version" ]; then
  echo "Tag ($tag) does not match FrameworkPlugin version ($version)" >&2
  exit 1
fi
echo "Tag $tag matches FrameworkPlugin version"
