# Template polish (PEAKModding ideas, Phase 1) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers-optimized:subagent-driven-development (recommended) or superpowers-optimized:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give MQDTemplate user props, local game references, an optional publicizer, `--no-tutorial` and `--library` flags, Nullable plus analyzers plus CSharpier, and Verify snapshot tests of the scaffolded output; and restyle the DocFX docs site to match the PEAK wiki's layout and colours.
**Architecture:** All template work happens in `C:\msys64\home\david\mqd_modding\MQDTemplate`: a new root `Directory.Build.props` carries per-machine settings and game-folder discovery, the mod csproj picks local game DLLs or the `UnityEngine.Modules` stub with one `Exists()` condition, and `template.json` gains three bool parameters whose conditionals strip or add csproj and source blocks. A `tests/Template.Tests` xUnit project scaffolds the template and compares it to checked-in snapshots; shell scripts keep only logic checks. Framework docs in `MQDFramework/docfx` are updated last, then themed with a DocFX template overlay (CSS variables from the PEAK wiki palette, self-hosted title font).
**Tech Stack:** .NET SDK 9 (`dotnet new` templating, MSBuild), xUnit 2 + Verify + `Microsoft.TemplateEngine.Authoring.TemplateVerifier`, bash, GitHub Actions, CSharpier, DocFX 2.78.4.
**Spec:** `docs/specs/2026-12-08-peakmodding-ideas-design.md` (in the `MQDFramework` repo), Phase 1. Plan conflicts resolve against the spec.
**Assumptions:** Assumes `dotnet new` evaluates `<!--#if (x) -->` blocks in `.csproj`/`.props` and `//#if (x)` blocks in `.cs`, will NOT work if a file type is skipped (Task 3 verifies by building both flag states). Assumes `Microsoft.TemplateEngine.Authoring.TemplateVerifier` 9.0.x runs on SDK 9, will NOT work if it needs SDK 10; then target the test project at `net10.0` and add `10.0.x` to the CI `setup-dotnet` versions (Task 6 decides). Assumes nuget.org and `nuget.bepinex.dev` are reachable. Assumes MageQuit's data folder is the only `*_Data` folder in its install.

## Global Constraints

- Repos: `C:\msys64\home\david\mqd_modding\MQDTemplate` (all code) and `C:\msys64\home\david\mqd_modding\MQDFramework` (docs only). Shell: Git Bash. No commits and no pushes unless the user asks.
- Mod target stays `net472`; the .NET SDK floor stays 9 (no net10 requirement for mod authors).
- Release tags are exactly `X.Y.Z`, no `v` prefix. Nexus is the only distribution target: no Thunderstore, no ThunderPipe.
- No game files, DLLs or decompiled code in either repo, in any scaffold's output, or in any zip. Game DLLs are referenced with `Private=false`.
- Framework version shown to adopters stays `0.1.2` (csproj `MQDFrameworkVersion`, `[BepInDependency]`, mod README must keep agreeing).
- Generated workflows keep `actions/checkout@v4`, `actions/setup-dotnet@v4`, `actions/cache@v4`, `actions/upload-artifact@v4`; dotnet `9.0.x`; default `GITHUB_TOKEN` only.
- A scaffold must build with zero warnings and zero errors in Release.
- Scaffold loop used below (run in `MQDTemplate`; `<flags>` are the flags under test):
  `dotnet new install . --force && rm -rf ../scaffold-test && dotnet new mqd-mod --name Cool_Mod2 --guid com.test.coolmod2 --modDescription "Test mod." <flags> -o ../scaffold-test`

## Review Focus

- `GameDir` set to a folder with no `*_Data` folder, or with two of them: build still succeeds on the stubs and prints a warning naming the problem (Task 1 test).
- `--no-tutorial` or `--library` leaving unbalanced `#if` markers: the csproj must stay valid XML and build (Task 3 test builds both states).
- `tests/` or the check scripts leaking into a scaffold (Task 6 asserts they are absent).
- Snapshots differing between Ubuntu and Windows because of CRLF (Task 6 pins LF; CI runs both OSes).
- `Assembly-CSharp` referenced twice when `--publicize` is on (Task 2 test builds against MageQuit).

---

## File Structure

`MQDTemplate` (all paths relative to it):
- Create `Directory.Build.props`, `Config.Build.user.props.template`, `global.json`, `.config/dotnet-tools.json`
- Create `scripts/check-game-refs.sh` (template-only), `scripts/check-package.sh` (ships in scaffolds), `tests/Template.Tests/*` and `tests/Directory.Build.props`
- Modify `MyMod/MyMod.csproj`, `MyMod/Plugin.cs`, `MyMod/Patches/ExampleModule.cs`, `.template.config/template.json`, `.gitignore`, `.gitattributes`, `scripts/package.sh`, `scripts/check-template.sh`, `.github/workflows/ci.yml`, `.github/workflows/template-test.yml`, `README.md`

`MQDFramework`:
- Create `docfx/template/public/main.css`, `docfx/template/public/fonts/*`, `scripts/check-docs-theme.sh`; modify `docfx/docfx.json`, `docfx/toc.yml` (Task 9)
- Modify `docfx/` pages and `README.md` that mention `csproj.user`, `ScriptsDeployDir`, `PluginsDeployDir` or the template flags (found by grep in Task 8)

---

### Task 1: User props and local game references

**Files:**
- Create: `Directory.Build.props`, `Config.Build.user.props.template`, `scripts/check-game-refs.sh`
- Modify: `MyMod/MyMod.csproj`, `.template.config/template.json` (exclude `scripts/check-game-refs.sh` and `Config.Build.user.props`), `.gitignore` (add `Config.Build.user.props`)

**Interfaces:**
- Consumes: nothing
- Produces: MSBuild properties `GameDir`, `ManagedDir`, `ScriptsDeployDir`, `PluginsDeployDir` (set in `Config.Build.user.props` or on the command line); script `scripts/check-game-refs.sh <scaffold-dir> <Name>` (exit 0 when all assertions hold)

**Security flag:** `none`

**Does NOT cover:** more than one `*_Data` folder under `GameDir` is not resolved: `ManagedDir` stays empty, the stubs are used and a warning says so. `GameDir` never points at the game's BepInEx folder (deploy dirs are separate).

- [x] **Step 1: Write the failing test.** Create `scripts/check-game-refs.sh` (bash, `set -uo pipefail`, same `FAIL:` / exit-1 style as `check-template.sh`). It builds the scaffold's solution in Release three times and asserts: (a) no `GameDir`: output contains no `GameDir is set` text; (b) `-p:GameDir=<empty temp dir>`: build exits 0 and output contains `GameDir is set but no *_Data/Managed folder was found`; (c) `-p:GameDir=<temp dir with A_Data/Managed and B_Data/Managed>`: build exits 0 and output contains `more than one *_Data/Managed folder`. Temp dirs come from `mktemp -d` and are removed on exit.
- [x] **Step 2: Run it and confirm it fails.** Run the scaffold loop with no flags, then `bash scripts/check-game-refs.sh ../scaffold-test Cool_Mod2`. Expected: `FAIL:` lines for (b) and (c).
- [x] **Step 3: Create `Directory.Build.props`** (root of the scaffold, so it applies to `MyMod/`). It imports `Config.Build.user.props` when present; leaves `GameDir`, `ScriptsDeployDir`, `PluginsDeployDir` empty by default; and sets `ManagedDir` only when it is empty and `GameDir` exists, using `[System.IO.Directory]::GetDirectories('$(GameDir)', '*_Data')`: exactly one match gives `<match>/Managed/`. Two or more matches set a property `MQDManagedAmbiguous=true`. `Config.Build.user.props.template` documents the three properties with Windows example paths (`C:\Program Files (x86)\Steam\steamapps\common\MageQuit`, `...\BepInEx\scripts`, `...\BepInEx\plugins`) inside a `<PropertyGroup>`.
- [x] **Step 4: Edit `MyMod/MyMod.csproj`.** Wrap the existing `UnityEngine.Modules` `PackageReference` in an `ItemGroup Condition="!Exists('$(ManagedDir)')"`. Add an `ItemGroup Condition="Exists('$(ManagedDir)')"` that includes `$(ManagedDir)*.dll` as `LocalReferences` excluding `Mono*.dll;netstandard.dll;System*.dll;mscorlib.dll`, then `<Reference Include="@(LocalReferences)" Private="false" />`. Add a target `WarnGameDir` (`BeforeTargets="ResolveAssemblyReferences"`) with two `Warning` tasks: when `GameDir` is set and `ManagedDir` is empty and `MQDManagedAmbiguous` is not true, text `GameDir is set but no *_Data/Managed folder was found under it; building against the UnityEngine.Modules stubs.`; when `MQDManagedAmbiguous` is true, text `GameDir contains more than one *_Data/Managed folder; set ManagedDir explicitly. Building against the UnityEngine.Modules stubs.` Update the deploy-dir comment to point at `Config.Build.user.props`.
- [x] **Step 5: Update `template.json` excludes and `.gitignore`**, then run the scaffold loop and `bash scripts/check-game-refs.sh ../scaffold-test Cool_Mod2`. Expected: `OK` and exit 0.
- [x] **Step 6: Local real-game check (manual, not CI).** Run `dotnet build ../scaffold-test/Cool_Mod2.sln -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\MageQuit"`. Expected: exit 0, no warnings, and `../scaffold-test/Cool_Mod2/bin/Release/net472/` contains `Cool_Mod2.dll` but no `UnityEngine*.dll` or `Assembly-CSharp.dll`.

### Task 2: Optional `--publicize` flag

**Files:**
- Modify: `.template.config/template.json`, `MyMod/MyMod.csproj`

**Interfaces:**
- Consumes: `ManagedDir` and the `LocalReferences` item group from Task 1
- Produces: template bool parameter `publicize` (symbol name `publicize`, default `false`)

**Security flag:** `none`

**Does NOT cover:** publicizing assemblies other than `Assembly-CSharp`. Publicizing has no effect without a resolved `ManagedDir` (the stub path has no `Assembly-CSharp`).

- [x] **Step 1: Write the failing test.** Run the scaffold loop with `--publicize` and build with `-p:GameDir=<MageQuit path>`. Expected now: the template rejects the unknown option `--publicize`.
- [x] **Step 2: Add the `publicize` bool parameter to `template.json`** (description `Publicize Assembly-CSharp so internal game members can be used (needs GameDir).`, default `false`).
- [x] **Step 3: Edit the csproj.** Inside `<!--#if (publicize) -->` / `<!--#endif -->` markers add `PackageReference Include="BepInEx.AssemblyPublicizer.MSBuild" Version="0.4.3" PrivateAssets="all"` and, in the local-reference group, exclude `Assembly-CSharp.dll` from the `LocalReferences` glob and add `<Reference Include="$(ManagedDir)Assembly-CSharp.dll" Private="false" Publicize="true" />`. Without the flag the glob keeps including `Assembly-CSharp.dll`.
- [x] **Step 4: Verify.** Scaffold with `--publicize`, build with the MageQuit `GameDir`. Expected: exit 0, no warnings, no duplicate-reference warning. Then scaffold without the flag and build the same way: exit 0.

### Task 3: Nullable, analyzers, PolySharp, `global.json`, CSharpier

**Files:**
- Create: `global.json`, `.config/dotnet-tools.json`
- Modify: `MyMod/MyMod.csproj`, `MyMod/Plugin.cs`, `MyMod/Patches/ExampleModule.cs`

**Interfaces:**
- Consumes: nothing
- Produces: formatted, nullable-clean scaffold sources; `dotnet csharpier check .` passes in a scaffold

**Security flag:** `none`

**Does NOT cover:** treating warnings as errors in the shipped csproj (the zero-warning rule is enforced by CI scaffold builds, not by `TreatWarningsAsErrors`). `AnalysisMode`/CA rules are not enabled.

- [x] **Step 1: Write the failing test.** In a fresh scaffold run `dotnet tool restore && dotnet csharpier check .`. Expected: fails (no tool manifest yet).
- [x] **Step 2: Create `global.json`** (`sdk.version` `9.0.0`, `rollForward` `latestMajor`) and `.config/dotnet-tools.json` pinning `csharpier` at `1.4.2` (command `csharpier`).
- [x] **Step 3: Edit the csproj:** add `<Nullable>enable</Nullable>`, `PackageReference Include="PolySharp" Version="1.15.0" PrivateAssets="all"` and `PackageReference Include="BepInEx.Analyzers" Version="1.*" PrivateAssets="all"`.
- [x] **Step 4: Fix nullability in `Plugin.cs` and `ExampleModule.cs`:** `Log` becomes `internal static ManualLogSource? Log { get; private set; }`; resolve any other nullable warnings the build reports without changing behaviour.
- [x] **Step 5: Format and verify.** In `MQDTemplate` run `dotnet tool restore && dotnet csharpier format MyMod`. Scaffold (no flags) and run, in the scaffold, `dotnet tool restore && dotnet csharpier check . && dotnet build Cool_Mod2.sln -c Release`. Expected: check passes; build shows `0 Warning(s)` and `0 Error(s)`. If CSharpier reflows the template's own `//#if` comments (Task 4 adds them), re-run format after Task 4.

### Task 4: `--no-tutorial` and `--library` flags

**Files:**
- Modify: `.template.config/template.json`, `MyMod/MyMod.csproj`, `MyMod/Plugin.cs`, `MyMod/Patches/ExampleModule.cs`, `Directory.Build.props`, `Config.Build.user.props.template`

**Interfaces:**
- Consumes: template build state from Tasks 1 to 3
- Produces: bool parameters `no-tutorial` and `library` (both default `false`) with conditionals used by every later task's scaffolds

**Security flag:** `none`

**Does NOT cover:** XML doc comments (`///`) and the `[BepInDependency]`/version comments are never stripped, since `check-template.sh` and docs rely on them. `--library` adds package metadata only; it does not pack or publish anything.

- [x] **Step 1: Write the failing test.** Run the scaffold loop with `--no-tutorial --library`. Expected: rejected unknown options.
- [x] **Step 2: Add both bool parameters to `template.json`.**
- [x] **Step 3: Wrap tutorial comments in conditionals.** In every `.csproj`/`.props`/`.template` file wrap explanatory `<!-- ... -->` blocks (framework-release rationale, net472 rationale, deploy dirs, `Directory.Build.props` header) in `<!--#if (!no-tutorial) -->` ... `<!--#endif -->`. In `.cs` files wrap the large non-XML-doc comment blocks (the `EXAMPLE MODULE AND PATCH` header in `ExampleModule.cs`, the `STUB:` note, inline `// Registers...` explanations in `Plugin.cs`) in `//#if (!no-tutorial)` ... `//#endif`. Keep every `///` comment.
- [x] **Step 4: Add `--library` metadata** inside `<!--#if (library) -->`: in the csproj set `IsPackable` true, `PackageId` `$(AssemblyName)`, `Authors`, `Description`, `PackageLicenseExpression` `MIT`, `PackageReadmeFile` `README.md`, `RepositoryUrl` (empty elements for the author to fill; the mod README lists them) and `<None Include="README.md" Pack="true" PackagePath="/" />`; otherwise `IsPackable` is `false`.
- [x] **Step 5: Verify all four states.** Scaffold with no flags, `--no-tutorial`, `--library`, and `--no-tutorial --library --publicize`; for each run `dotnet build Cool_Mod2.sln -c Release` (add the MageQuit `GameDir` for the publicize case) and `dotnet csharpier check .`. Expected: `0 Warning(s)`, `0 Error(s)`, check passes; `--no-tutorial` scaffolds contain no `<!--` comments in the csproj. Re-run `dotnet csharpier format MyMod` in the template if check fails because of directive comments.

### Task 5: Zip content guard in `package.sh`

**Files:**
- Modify: `scripts/package.sh`

**Interfaces:**
- Consumes: `package.sh <version> <outdir>` as it exists
- Produces: `package.sh` exits 1 when the zip holds any entry other than `BepInEx/plugins/<Name>/<Name>.dll` and `BepInEx/plugins/<Name>/LICENSE` (plus directory entries)

**Security flag:** `none`

**Does NOT cover:** the `.pdb` is intentionally not shipped. Checks the zip only, not the build output folder.

- [x] **Step 1: Write the failing test.** Split the guard into `scripts/check-package.sh <zip> <Name>` (called by `package.sh`, also runnable alone). Create a hand-made zip containing `BepInEx/plugins/Cool_Mod2/Cool_Mod2.dll` and `BepInEx/plugins/Cool_Mod2/UnityEngine.dll` and run `bash scripts/check-package.sh <zip> Cool_Mod2`. Expected now: the script does not exist.
- [x] **Step 2: Implement `check-package.sh`:** list entries with `python -m zipfile -l`; for any entry outside the allowed set print `Unexpected file in package: <entry>` and exit 1. Call it at the end of `package.sh`. Add `scripts/check-package.sh` to the scaffold (it is not excluded in `template.json`).
- [x] **Step 3: Verify.** The hand-made bad zip exits 1 naming `UnityEngine.dll`; a normal `package.sh 1.0.0 dist` on a built scaffold prints `Packaged ...` and exits 0.

### Task 6: Snapshot tests

**Files:**
- Create: `tests/Template.Tests/Template.Tests.csproj`, `tests/Template.Tests/TemplateSnapshotTests.cs`, `tests/Template.Tests/PathHelper.cs`, `tests/Directory.Build.props` (an empty `<Project />` so the template's root props do not apply), `tests/Template.Tests/Snapshots/**` (generated)
- Modify: `.template.config/template.json` (exclude `tests/**`), `.gitattributes` (`tests/Template.Tests/Snapshots/** text eol=lf`)

**Interfaces:**
- Consumes: template parameters `guid`, `modDescription`, `no-tutorial`, `library`, `publicize`
- Produces: `dotnet test tests/Template.Tests -c Release` verifying two scenarios against `Snapshots/`

**Security flag:** `none`

**Does NOT cover:** building the scaffold (the workflow does that). Does not test `--publicize` against a real game folder.

- [x] **Step 1: Write the failing test.** `TemplateSnapshotTests.Snapshot(NamedTemplateScenario scenario)` (xUnit `[Theory]` over `Data`) builds `TemplateVerifierOptions("mqd-mod")` with `TemplatePath` = repo root (found by walking up from the test assembly to `.template.config`), `ScenarioName`, `DoNotAppendTemplateArgsToScenarioName = true`, `VerificationExcludePatterns = ["**/bin/**", "**/obj/**", "**/libs/**"]`, and runs `new VerificationEngine(logger).Execute(options)`. Scenarios: `Default` (name `DefaultTest`, args `--guid com.test.default --modDescription "Default test."`) and `AllFlags` (name `AllFlagsTest`, same args plus `--no-tutorial --library --publicize`). A third `[Fact]` asserts that scaffolding writes no file under `tests/` and none named `check-template.sh`, `check-game-refs.sh`.
- [x] **Step 2: Create the project file.** Packages: `Microsoft.NET.Test.Sdk` 18.13.0, `xunit` 2.9.3, `xunit.runner.visualstudio` 3.1.5, `Neovolve.Logging.Xunit` 6.3.0, `Microsoft.TemplateEngine.Authoring.TemplateVerifier` 9.0.321, `Verify.Xunit` 31.12.5; `TargetFramework` `net9.0`; `Compile Remove="Snapshots/**/*"` and `None Include="Snapshots/**/*"` as in `PEAKModding/BepInExTemplate`'s `tests/Template.Tests.csproj`. If restore or run fails because the verifier needs SDK 10, switch to `net10.0` and verifier `10.0.405`, and note it in Task 7's workflow.
- [x] **Step 3: Run to see failure.** `dotnet test tests/Template.Tests -c Release`. Expected: both scenarios fail with missing verified snapshots; scaffolded files appear as `*.received.*`.
- [x] **Step 4: Exclude `tests/**` in `template.json`, review the received files, accept them** by renaming `*.received.*` to `*.verified.*` (or moving the received folders to `Snapshots/<scenario>.verified/`), checking the content by eye: no `MyMod` or `com.author.mymod`, GUID and description applied, `--no-tutorial` output has no tutorial comments.
- [x] **Step 5: Re-run.** Expected: all tests PASS. Then delete `.received` leftovers and confirm `git status` lists only intended files.

### Task 7: Workflows and script trimming

**Files:**
- Modify: `.github/workflows/template-test.yml`, `.github/workflows/ci.yml`, `scripts/check-template.sh`

**Interfaces:**
- Consumes: `check-game-refs.sh` (Task 1), snapshot tests (Task 6), CSharpier manifest (Task 3), the zip guard (Task 5)
- Produces: a template CI that runs snapshots, scaffold builds (default and all flags), `check-template.sh` and `check-game-refs.sh`; a scaffolded `ci.yml` that checks formatting

**Security flag:** `none`

**Does NOT cover:** running anything on GitHub (the user pushes). Does not add publish or NuGet steps (Phase 2).

- [x] **Step 1: Trim `check-template.sh`.** Remove assertions 1 to 3 (placeholders, GUID/description, workflow presence); the snapshots own them. Keep framework-version agreement and the tag accept/reject checks. Run it on a default scaffold; expected `OK`.
- [x] **Step 2: Edit `template-test.yml`.** Add a `snapshots` job (matrix `ubuntu-latest`, `windows-latest`, bash shell) that runs `dotnet test tests/Template.Tests -c Release`. In the existing `scaffold` job add: a second scaffold with `--no-tutorial --library` built in Release, a step running `bash scripts/check-game-refs.sh "$RUNNER_TEMP/scaffold" Cool_Mod2`, and a `dotnet csharpier check .` in each scaffold. If Task 6 chose `net10.0`, add `10.0.x` to the job's `setup-dotnet`.
- [x] **Step 3: Edit `ci.yml` (ships in scaffolds):** after setup-dotnet add steps `dotnet tool restore` and `dotnet csharpier check .`.
- [x] **Step 4: Verify locally.** Run the three commands the workflow runs on a default scaffold: `bash scripts/check-template.sh ...`, `bash scripts/check-game-refs.sh ...`, `dotnet test tests/Template.Tests -c Release`. Expected: all pass. Validate both workflow files parse (`python -c "import yaml,sys; [yaml.safe_load(open(f)) for f in sys.argv[1:]]" .github/workflows/*.yml`).

### Task 8: Docs

**Files:**
- Modify: `MQDTemplate/README.md`; every `MQDFramework/docfx` page and `MQDFramework/README.md` that Step 1 finds

**Interfaces:**
- Consumes: final flag names (`--no-tutorial`, `--library`, `--publicize`) and `Config.Build.user.props` properties
- Produces: docs that no longer mention `<Mod>.csproj.user` as the way to set deploy folders

**Security flag:** `none`

**Does NOT cover:** NuGet install of the template or framework (Phase 2). No framework code or CHANGELOG change.

- [x] **Step 1: Find mentions.** Run `grep -rn "csproj.user\|ScriptsDeployDir\|PluginsDeployDir" MQDFramework/docfx MQDFramework/README.md MQDTemplate/README.md` and list the hits.
- [x] **Step 2: Update `MQDTemplate/README.md`:** parameter table gains `--no-tutorial`, `--library`, `--publicize`; the deploy section uses `Config.Build.user.props` (copy from the `.template` file; properties `GameDir`, `ScriptsDeployDir`, `PluginsDeployDir`); add a short "Reference the real game" section (local DLLs when the Managed folder is found, stubs otherwise, the two warnings); the structure tree lists the new files; the contributing section describes the snapshot tests and how to accept new snapshots.
- [x] **Step 3: Update each framework page from Step 1** to the same commands and file names; no other rewording.
- [x] **Step 4: Verify.** In `MQDFramework` run `dotnet build MQDFramework.sln -c Release`, `docfx metadata docfx/docfx.json`, `docfx build docfx/docfx.json --warningsAsErrors`. Expected: both docfx commands exit 0. Re-run the grep from Step 1: no remaining stale hits.

---

### Task 9: Docs site theme matching the PEAK wiki

**Files:**
- Create: `MQDFramework/docfx/template/public/main.css`, `MQDFramework/docfx/template/public/fonts/*` (self-hosted DarumaDrop One woff2 plus its OFL license text), `MQDFramework/scripts/check-docs-theme.sh`
- Modify: `MQDFramework/docfx/docfx.json` (add the `template` folder to the `build.template` list after `default` and `modern`; add `_gitContribute`/`_gitUrlPattern` global metadata so each page gets an "Improve this page" link), `MQDFramework/docfx/toc.yml` (an external GitHub item), `MQDFramework/docfx/reference/repository-layout.md` (one line naming the theme folder)

**Interfaces:**
- Consumes: the DocFX `modern` template (DocFX 2.78.4), which exposes Bootstrap 5 CSS variables and `data-bs-theme="light|dark"`; the reference palette from `https://peak.modding-community.com/getting-started/overview/` (source `PEAKModding/PEAKModding.github.io` `src/styles/global.css`)
- Produces: CSS custom properties `--mqd-accent`, `--mqd-accent-low`, `--mqd-accent-high`, `--mqd-text-accent`, `--mqd-hairline`, `--mqd-bg` and `--mqd-content-width` in `main.css`; `scripts/check-docs-theme.sh <site-dir>` (exit 0 when the built site carries the theme)

**Security flag:** `none`

**Does NOT cover:** migrating to Astro/Starlight (the DocFX API reference generation stays); the Obsidian graph/backlinks plugin; a Discord link; a "last updated" line (DocFX has no git date support); dark/light code-block themes beyond a Dracula-like dark and One-Light-like light palette for highlight.js token colors. No framework or template code changes.

Reference values to apply (copied from the wiki's `global.css`): content width `50rem`; dark: bg `#16161f`, text accent `#d27fdf`, hairline `#2d273b`, accent `#93439f`, accent-low `#301a33`, accent-high `#dabede`, grays 1-6 `#eeedf3 #c2c1c9 #8c8998 #585663 #383643 #272531`, black `#1e1c2b`; light: accent `#9545a1`, accent-low `#e4cfe7`, accent-high `#45224a`, grays 1-7 `#272531 #383643 #585663 #8c8998 #c2c1c9 #eeedf3 #f6f6f9`. Layout to match: left sidebar and right "on this page" column each separated by a 1px hairline border, centred content column, site title in the display font `DarumaDrop One` (title only, body stays the system font), footer with an "Improve this page" prompt, GitHub link in the header.

- [x] **Step 1: Write the failing test.** Create `scripts/check-docs-theme.sh <site-dir>` (bash, `FAIL:` lines and exit 1 like `check-template.sh`). Assertions: `<site-dir>/public/main.css` exists and defines each Produces custom property with the reference values above (`#16161f`, `#d27fdf`, `#2d273b`, `#93439f`, `#9545a1`, `50rem`); `<site-dir>/index.html` links `public/main.css`; the font file exists under `public/fonts/` and `main.css` has an `@font-face` for `DarumaDrop One` with a relative `url()`; no `http://` or `https://` URL appears in `main.css` (no external font or asset requests). Build the docs as in `CLAUDE.md` and run it. Expected: FAIL (no `main.css`).
- [x] **Step 2: Check how the `modern` template picks up a custom template folder** in the DocFX 2.78.4 docs (custom `main.css`/`main.js` in a `public/` folder of an extra template listed after `modern`) and use that mechanism; if the folder name or path differs from the Files list above, rename it consistently and say so in the report.
- [x] **Step 3: Write `main.css`.** Map the palette onto the Bootstrap variables per `data-bs-theme` (body background and text, link colour, border colour, primary/accent, sidebar and affix borders), set the content column to `var(--mqd-content-width)`, add the hairline borders, style the navbar title with the display font, and give highlight.js tokens a Dracula-like (dark) and One-Light-like (light) palette. Download the DarumaDrop One woff2 from the fontsource package (`@fontsource/darumadrop-one`, OFL licensed) into `public/fonts/` with its license text; do not link to an external font service.
- [x] **Step 4: Edit `docfx.json` and `toc.yml`.** Add the template folder, the git contribution metadata (repo `https://github.com/OneAutumnMango/MQDFramework`, branch `main`), and a top-level `toc.yml` item `GitHub` with `href: https://github.com/OneAutumnMango/MQDFramework`.
- [x] **Step 5: Verify the build and the check.** `dotnet build MQDFramework.sln -c Release`, `docfx metadata docfx/docfx.json`, `docfx build docfx/docfx.json --warningsAsErrors` (all exit 0), then `bash scripts/check-docs-theme.sh docfx/_site`. Expected: `OK` and exit 0.
- [x] **Step 6: Verify visually in the browser pane.** Serve `docfx/_site` locally (`docfx serve docfx/_site` or `python -m http.server` in that folder), open `index.html` and one how-to page with the built-in browser in dark and light (`resize_window` with `colorScheme`), and open the reference wiki page for comparison. Using `javascript_tool`, confirm computed values: in dark mode `getComputedStyle(document.body).backgroundColor` is `rgb(22, 22, 31)`; the link colour matches the wiki's link colour sampled from the wiki page; the left sidebar and right column have a 1px border. Take one screenshot per theme and describe any visible difference from the wiki in the report. Do not commit or leave the server running.

---

## Self-review notes

- Spec coverage: snapshot tests (Task 6), user props (1), local refs and warning (1), publicize (2), flags (4), Nullable/analyzers/CSharpier/global.json (3), zip-content guard from the failure-mode table (5), docs (8). Phases 2 and 3 are separate plans.
- Names: `GameDir`, `ManagedDir`, `ScriptsDeployDir`, `PluginsDeployDir`, `LocalReferences`, `no-tutorial`, `library`, `publicize` are used identically across tasks.
