#!/usr/bin/env bash
# Usage: check-docs-theme.sh <site-dir>
# Checks that a built DocFX site (docfx/_site) carries the PEAK-wiki-style theme from docfx/template/public.
# Prints one FAIL line per failed assertion and exits 1 at the end if any failed; prints OK and exits 0 when all hold.
set -uo pipefail

site="${1:?usage: check-docs-theme.sh <site-dir>}"

failed=0
fail() { echo "FAIL: $*"; failed=1; }

if [ ! -d "$site" ]; then
  echo "FAIL: site directory not found: $site"
  exit 1
fi

css="$site/public/main.css"
if [ ! -f "$css" ]; then
  fail "missing $css"
else
  # Each custom property is defined, and the reference values are present.
  for prop in --mqd-accent --mqd-accent-low --mqd-accent-high --mqd-text-accent --mqd-hairline --mqd-bg --mqd-content-width; do
    grep -Eq -- "${prop}[[:space:]]*:" "$css" || fail "main.css does not define $prop"
  done
  for value in '#16161f' '#d27fdf' '#2d273b' '#93439f' '#9545a1' '50rem'; do
    grep -qi -- "$value" "$css" || fail "main.css does not contain reference value $value"
  done

  # No custom font: no @font-face and no url() references (nothing for the browser to fetch).
  grep -Eq '@font-face' "$css" && fail "main.css has an @font-face (the site uses the regular font)"
  grep -Eq 'url\(' "$css" && fail "main.css has a url() reference (no font or asset files are shipped)"

  # No external requests.
  if grep -Eq 'https?://' "$css"; then
    fail "main.css contains an http(s):// URL (no external font or asset requests allowed)"
  fi
fi

# The landing page links the stylesheet.
if [ ! -f "$site/index.html" ]; then
  fail "missing $site/index.html"
else
  grep -Eq 'href="[^"]*public/main\.css' "$site/index.html" || fail "index.html does not link public/main.css"
fi

if [ "$failed" -eq 0 ]; then
  echo "OK"
fi
exit "$failed"
