#!/usr/bin/env bash
# Usage: check-nuget-package.sh <nupkg> <version>
# Verifies the MQDModding.MQDFramework package layout and nuspec. Prints "OK: ..." (exit 0) or one "FAIL: ..." line per problem (exit 1).
set -uo pipefail

nupkg="${1:?usage: check-nuget-package.sh <nupkg> <version>}"
version="${2:?usage: check-nuget-package.sh <nupkg> <version>}"

if command -v python3 >/dev/null 2>&1; then
  py=python3
elif command -v python >/dev/null 2>&1; then
  py=python
else
  echo "FAIL: python3 or python is required to inspect the package"
  exit 1
fi

"$py" -I - "$nupkg" "$version" <<'PY'
import re
import sys
import zipfile

nupkg, version = sys.argv[1], sys.argv[2]
fails = []


def fail(msg):
    fails.append("FAIL: " + msg)


try:
    zf = zipfile.ZipFile(nupkg)
except (OSError, zipfile.BadZipFile) as e:
    print("FAIL: %s does not exist or is not a zip (%s)" % (nupkg, e))
    sys.exit(1)

with zf:
    names = [n for n in zf.namelist() if not n.endswith("/")]

    fixed = {
        "MQDModding.MQDFramework.nuspec",
        "[Content_Types].xml",
        "_rels/.rels",
        "LICENSE",
        "README.md",
        "ref/net472/MQDFramework.dll",
        "ref/net472/MQDFramework.Core.dll",
        "ref/net472/MQDFramework.xml",
        "ref/net472/MQDFramework.Core.xml",
    }
    psmdcp = re.compile(r"^package/services/metadata/core-properties/[^/]+\.psmdcp$")

    for n in sorted(fixed - set(names)):
        fail("missing entry: " + n)
    psm = [n for n in names if psmdcp.match(n)]
    if len(psm) != 1:
        fail("expected exactly one core-properties .psmdcp entry, found %d" % len(psm))
    for n in names:
        if n in fixed or psmdcp.match(n):
            continue
        if re.match(r"^(lib|build|contentFiles|runtimes)/", n):
            fail("forbidden folder entry: " + n)
        elif n.lower().endswith(".pdb"):
            fail("forbidden .pdb entry: " + n)
        else:
            fail("unexpected entry: " + n)

    # The nuspec checks are regexes over the raw XML text, not a parsed document.
    if "MQDModding.MQDFramework.nuspec" in names:
        nuspec = zf.read("MQDModding.MQDFramework.nuspec").decode("utf-8-sig")

        def has(pattern):
            return re.search(pattern, nuspec) is not None

        if not has(r"<id>MQDModding.MQDFramework</id>"):
            fail("nuspec id is not MQDModding.MQDFramework")
        if not has(r"<version>" + re.escape(version) + r"</version>"):
            fail("nuspec version is not " + version)
        if has(r"<dependenc"):
            fail("nuspec has a dependencies/dependency element")
        if not has(r'<license type="file">LICENSE</license>'):
            fail('nuspec lacks <license type="file">LICENSE</license>')
        if not has(r"<readme>README\.md</readme>"):
            fail("nuspec lacks <readme>README.md</readme>")
        if not has(r'<repository\b[^>]*\burl="https://github\.com/OneAutumnMango/MQDFramework"'):
            fail("nuspec lacks a <repository> with url https://github.com/OneAutumnMango/MQDFramework")
        if not has(r"<authors>OneAutumnMango</authors>"):
            fail("nuspec authors is not OneAutumnMango")

if fails:
    print("\n".join(fails))
    sys.exit(1)
print("OK: %s has the expected MQDModding.MQDFramework %s layout and nuspec" % (nupkg, version))
PY
