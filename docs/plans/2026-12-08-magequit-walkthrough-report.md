# MageQuit walkthrough report (Task 5): MQDTemplate and the new docs in the real game

Date: 2026-12-08. Worker: game worker (subagent). Nothing in either repo was edited, committed or pushed.

## Summary

| Step | Result |
| --- | --- |
| 1. Game copy | PASS (the copy runs; no fallback to the real install was needed) |
| 2. Install framework 0.1.1, template, scaffold, build, deploy | PASS (with defects D1-D6) |
| 3. Launch and verify (log lines, F6 overlay) | PASS |
| 4. M11 game version check | PASS (matching value: no warning; `0.0.0`: exactly one warning naming both values) |
| 5. Hot reload (ScriptEngine r11.2) | PASS (two rebuilds, one MageProbe section each time, no exceptions) |
| 6. Clean up | PASS (game killed by PID; real install never touched) |
| Extra: M1 | PASS |
| Extra: M2 | PASS (with a note, D12) |
| Extra: M8 step 4 "Dump overlay settings" | PASS: it worked and logged the settings values |
| Extra: ambiguous `mqd-mod` short name | CONFIRMED (D2) |

Doc and template defects: 14 (see the list near the end).

## Environment (measured)

- Game: MageQuit, Unity 2018.4.0f1 (BepInEx log: `Running under Unity v2018.4.0.11993000`), BepInEx 5.4.23.4 already installed in the game folder.
- Real `Application.version` string, as logged by the framework: `Game version 1.0.0.42, Unity 2018.4.0f1`. The game's own main-menu UI shows `2.4.7` at the bottom left. The two differ (see D9).
- Copy: `C:\Users\david\AppData\Local\Temp\claude\s\429617598870\scratchpad\MageQuitCopy` (robocopy, 2931 files, 1.043 GB). `steam_appid.txt` is present (contains `572220`). Launched from the copy with Steam running; the process path was the copy's `MageQuit.exe`; no Steam check blocked it. The copy was started windowed-flag style (`-screen-fullscreen 0 -screen-width 1280 -screen-height 720`) but the game ignored the size and ran at 1920x1080 on a left-hand monitor at screen (-1920,246). No registry or graphics settings were changed.
- Framework release zip: `https://github.com/OneAutumnMango/MQDFramework/releases/download/0.1.1/MQDFramework-0.1.1-BepInEx.zip`, 35744 bytes, SHA-256 `37bbb60aaf265bb2ec52f7fadae53463bf654762383d4de0fec15f68caa4d09e`. Downloaded into `...\scratchpad\dl-framework` (new, empty). Contents listed before extracting: `BepInEx/plugins/MQDFramework/LICENSE` (1082), `.../MQDFramework.Core.dll` (30720), `.../MQDFramework.dll` (41472), plus the folder entries. Only those files, no game files. The DLLs the template build downloaded (SHA-256 `f08223f7...` for `MQDFramework.dll`, `638379c2...` for `MQDFramework.Core.dll`) are byte-identical to the ones in the zip.
- ScriptEngine: release `r11.2` of BepInEx.Debug, asset `ScriptEngine_r11.2.zip`, 12858 bytes, SHA-256 `6092e582b3f79c518a549503e5f13d65c5d74f0d6381366dd444e592cde13233`. Downloaded into `...\scratchpad\dl-scriptengine` (new, empty). Contents listed before extracting: one entry, `BepInEx\plugins\ScriptEngine.dll` (23552). The running plugin reported `Script Engine 11.2`.
- Template: installed from the local folder `C:\msys64\home\david\mqd_modding\MQDTemplate` (the uncommitted working tree, see D1) with `--debug:custom-hive`, so the user's own template list was never changed (checked afterwards: the real list still shows only `MQDAPI Mod`).
- Scaffold: `dotnet new mqd-mod --name MageProbe --guid com.mqdwalkthrough.mageprobe --modDescription "Walkthrough probe mod."`. .NET SDK 9.0.301.

## Step 1: game copy (PASS)

Copied the 1.1 GB folder. `MageQuit.exe` from the copy ran (log written to the copy's `BepInEx\LogOutput.log`). The real install's BepInEx is switched off (`doorstop_config.ini.stop`); in the copy I renamed it to `doorstop_config.ini` (see D5). The real install was not touched at all: no file in it is newer than the start of the session, its `BepInEx\plugins` list is unchanged (BloodElement, ExampleMod, LastManStanding, MageKit, MageQuitModFramework, MageQuitStatScraper, MorePlayers, PlayerStats, XPMultiplier, icons) and its `doorstop_config.ini.stop` is still named `.stop`. So no backup or restore of the real install was needed. The copy kept the user's other mods (9 other plugins) and they were left in place to check the load order.

## Step 2: follow the docs literally (PASS, with defects)

- `install-framework.md` "Install the framework from a release": got the zip (the doc only points to the `package.sh` row in Repository layout for the file name, D4), listed it, extracted into the game folder with `Expand-Archive`. Both `MQDFramework.dll` and `MQDFramework.Core.dll` are in `BepInEx\plugins\MQDFramework\`.
- `mod-from-template.md` step 1 (install): `dotnet new install` of the folder, output lists `MQDFramework Mod` with short name `mqd-mod`; `dotnet new list mqd-mod` shows it. PASS in an isolated hive.
- Step 2 (create): the scaffold has `MageProbe.sln`, `MageProbe\MageProbe.csproj`, `Plugin.cs`, `Patches\ExampleModule.cs`, `scripts`, plus `.github\workflows\ci.yml` and `release.yml`, `nuget.config`, `.gitignore`, `.gitattributes`. `grep -r "MyMod\|com.author"` finds nothing. The GUID and description were applied. The `.github\modernize` folder that sits in the template folder is not scaffolded (excluded). PASS.
- Step 3 (build): `dotnet build -c Release` printed the four `Downloading from ...0.1.1/...` lines, `MageProbe -> ...\MageProbe\bin\Release\net472\MageProbe.dll`, `0 Warning(s)`, `0 Error(s)`. The framework DLLs landed in `MageProbe\libs\0.1.1\` (the tutorial says "a `libs` folder"). PASS.
- Step 4 (deploy): `dotnet build -c Release -p:PluginsDeployDir="...\BepInEx\plugins"` printed `[MageProbe] Deployed to ...\BepInEx\plugins\MageProbe`; `MageProbe.dll` is there. PASS.

## Step 3: launch and verify (PASS)

Log lines from `BepInEx\LogOutput.log` (copy saved at `...\scratchpad\work\log-run1.log`):

```
[Info   :   BepInEx] Loading [MQDFramework 0.1.1]
[Info   :MQDFramework] MQDFramework 0.1.1 loaded
[Info   :MQDFramework] Game version 1.0.0.42, Unity 2018.4.0f1
[Info   :   BepInEx] Loading [MageProbe 1.0.0]
[Info   : MageProbe] MageProbe v1.0.0 loading.
[Info   : MageProbe] MageProbe v1.0.0 ready.
[Message:   BepInEx] Chainloader startup complete
```

- No `[Error`, `[Warning` or exception lines anywhere in the log; the 9 existing MageQuit mods (MageQuit Mod Framework 1.3.0, Example Spell Mod, Blood Element, MageKit, More Players, PlayerStats, MageQuit Stat Scraper, XPMultiplier, Last Man Standing) all loaded before MQDFramework without any line naming them as failing.
- F6 (VK 0x75, sent with `um win drive`) opened the "MQDFramework" window with four sections: MageProbe, Installed Plugins, MQDFramework Tools, Log. Expanded, the MageProbe section shows the description "Walkthrough probe mod.", the label "MageProbe v1.0.0" and the "Log a message" button, exactly as the tutorial's step 5 says. Clicking the button added `[Info   : MageProbe] Button clicked.` to the log.
- Screenshot of the overlay (cropped to the overlay; the full frame also shows the user's Steam profile, so only the crop is kept in the project scratch): `C:\msys64\home\david\mqd_modding\MQDFramework\.superpowers\sdd\2026-12-08-adopter-docs-and-template-ci\task5-overlay-mageprobe-expanded.png`

## Extra: M1 (PASS)

Followed run-manual-checks.md M1 literally: launched the game, opened `LogOutput.log`: it contains `MQDFramework 0.1.1 loaded` (the version in `[BepInPlugin]`), and no `[Error` lines from MQDFramework. The Prepare section was not followed literally (it assumes the framework source and `Directory.Build.props.user`; I used the release zip, see D10).

## Extra: M2 (PASS)

1. F6 toggled the overlay (opened with F6; a second F6 hides it, used again for later runs).
2. Dragged the window by the title bar from (270,29) to (900,400) in the game's client area; it moved to about (650,391).
3. Closed the game with the game's own Quit menu item (a normal quit) and relaunched. The config file then had `WindowX = 650`, `WindowY = 391` (before the quit it still said 20/20), and after the relaunch F6 opened the window at that position. Screenshot: `...\task5-m2-overlay-restored-position.png`.

Note: the position is written only when the overlay is hidden, or the game quits normally, or the overlay is destroyed (`OverlayWindow.Toggle`, `OnApplicationQuit`, `OnDestroy`). Killing the process with the overlay open loses the new position. M2 does not say so (D12).

## Step 4: M11 game version check (PASS)

`ExpectedGameVersion` in the scaffolded `Plugin.cs` was changed, the mod rebuilt with `-p:PluginsDeployDir` and the game relaunched each time (logs saved under `...\scratchpad\work\log-m11-*.log`):

| `ExpectedGameVersion` | Result in `LogOutput.log` |
| --- | --- |
| `1.0.0.42` (the observed `Application.version`) | No warning. Lines: `MQDFramework 0.1.1 loaded`, `Game version 1.0.0.42, Unity 2018.4.0f1`, `MageProbe v1.0.0 loading.`, `MageProbe v1.0.0 ready.` |
| `0.0.0` | Exactly one warning: `[Warning:MQDFramework] Mod 'MageProbe' expects game version '0.0.0' but the running build is '1.0.0.42'; it may not work on this build.` (1 match for "expects"; the mod went on to `ready.`) |
| `0.0.0-nomatch`, with `GameVersion.Check` called twice in a row (M11 step 2 as written) | Exactly one warning of the same form; the second call logged nothing. |

The "no warning" case relies on the same code path that produced the warning in the other two runs; I confirmed the source line read `ExpectedGameVersion = "1.0.0.42"` before that build, but not the compiled constant (the DLL stores it as UTF-16 so a plain `grep` of the DLL found nothing).

## Extra: M8 step 4 "Dump overlay settings" (PASS)

Expanded "MQDFramework Tools" (it lists "Dump scene (text)", "Dump scene (JSON)", "Dump overlay settings"), clicked "Dump overlay settings". About one second later the log had no new line, and a few seconds after that it showed (the log file is flushed late; the line was not there at the 1 s mark):

```
[Info   :MQDFramework] Overlay settings:
FrameworkSettings
  ToggleKey = F6
  WindowX = 20
  WindowY = 20
  WindowWidth = 500
  MaxWindowHeight = 800
  LogBufferSize = 1000
  MinLogLevel = Info
  EnableSelfTest = False
```

So `ReflectionDumper` ran on the framework's own settings in a real game and logged every field; this settles that step. Two things to note for the status page: the dump shows `WindowX = 20`/`WindowY = 20` although the window had already been moved to about (650,391) in the same session, because `FrameworkPlugin.Settings` is updated only on hide/quit (see M2 note). That is not a `ReflectionDumper` defect. And this run covers only the framework's own settings, not game objects or the limits (still no in-game result). Screenshot of the Tools section: `...\task5-overlay-tools-dump-settings.png`. The scene dump buttons were not clicked in this walkthrough (M8 steps 1-3 not run).

## Step 5: hot reload (PASS)

Followed `set-up-hot-reload.md` literally with ScriptEngine r11.2:

1. `ScriptEngine.dll` into `BepInEx\plugins` (from the zip; D7).
2. Created `BepInEx\scripts`; deployed with `-p:ScriptsDeployDir="...\BepInEx\scripts"` (from the template README; the how-to page only describes the sample, D6). The build copied `MageProbe.dll` and `MageProbe.pdb` there.
3. Launched once: ScriptEngine wrote `BepInEx\config\com.bepis.bepinex.scriptengine.cfg` (the file name the doc says is unconfirmed; D8).
4-5. Set `LoadOnStart = true` in `[General]` and `EnableFileSystemWatcher = true` in `[AutoReload]`.
6. Set `ReloadKey = F7` (it defaulted to `F6`, the overlay key).
7-8. Kept the framework DLLs in `plugins` and copied both into `BepInEx\core`.
9. The `.pdb` sits next to the DLL.

Observation on the first launch: I had left the earlier `plugins\MageProbe` copy in place, because neither the tutorial nor the how-to says to remove it. Result: the plugin loaded twice, the stale `plugins` build ran first (and printed its old warning) and then the `scripts` build logged `'MageProbe' took over the registration of an earlier build of this plugin; its modules were unloaded.` No error, but the stale copy ran (D3). Saved as `...\work\log-hr-duplicate.log`. I then deleted `plugins\MageProbe` in the copy and relaunched.

Clean run (`log-hr-final.log`): `MageProbe v1.0.0 loading.` / `ready.` once after startup. Then, with the game running, I edited the label in `DrawUI` and rebuilt twice:

- Build 2 (label `... build 2`): `[Info :Script Engine] File MageProbe.dll changed. Delayed recompiling...`, `Unloading old plugin instances`, `Loading com.mqdwalkthrough.mageprobe`, `Reloaded all plugins!`, then `MageProbe v1.0.0 loading.` / `ready.`. The overlay then showed exactly one MageProbe section, with "MageProbe v1.0.0 build 2".
- Build 3 (label `... build 3`): the same four ScriptEngine lines and one `loading.`/`ready.`; the overlay showed one MageProbe section, "MageProbe v1.0.0 build 3".
- No `[Error`, `Exception` or `NullReferenceException` line in the whole log. The reload took about 3 seconds after the build, matching the doc.
- After a reload the section starts collapsed (I had to expand it again); the old window position stayed.

Screenshots: `...\task5-hotreload-build1.png`, `...\task5-hotreload-build2.png`, `...\task5-hotreload-build3.png` (all in `C:\msys64\home\david\mqd_modding\MQDFramework\.superpowers\sdd\2026-12-08-adopter-docs-and-template-ci\`).

Not verified: the "new instance added first" reload order, and more than two reloads (M7 was not run).

## Step 6: clean up (PASS)

Every game process I started was killed by exact PID (28800, 18440, 26256, 7704, 28832, 12884 and finally 30228); `tasklist` shows no `MageQuit.exe`. Steam was not touched. The real install was never modified (no file newer than 21:00, plugins list unchanged, `.stop` file still named `.stop`), so no restore or diff was needed. The user's real `dotnet new` template list is unchanged (only `MQDAPI Mod`). The copy and all scratch stay in `C:\Users\david\AppData\Local\Temp\claude\s\429617598870\scratchpad` (the copy is left in its final hot-reload state: BepInEx on, ScriptEngine r11.2, MageProbe in `scripts`).

## Extra: ambiguous `mqd-mod` short name (confirmed)

In a second isolated hive (`--debug:custom-hive`) I installed both `C:\msys64\home\david\mqd_modding\MQDTemplate` and the user's `C:\msys64\home\david\MQD\MQD-template`. `dotnet new list mqd-mod` shows both (`MQDAPI Mod` and `MQDFramework Mod`, short name `mqd-mod`), and `dotnet new mqd-mod --name AmbigTest` fails with:

```
Unable to resolve the template, the following installed templates are conflicting:
Identity ... MQDModding.ModTemplate / MQDModding.MQDFrameworkModTemplate ... mqd-mod ...
Uninstall the template packages containing the templates to keep only one template from the list or add the template options which differentiate the template to run.
For details on the exit code, refer to https://aka.ms/templating-exit-codes#103
```

The template README has a paragraph that describes this and says to uninstall the other one. `tutorials/mod-from-template.md` (step 1 and 2) says nothing about it, and its check "`dotnet new list mqd-mod` shows it too" would show two rows for such an adopter. See D2.

## Doc and template defects

Strict list: each item is a point where an adopter would be stuck, misled or have to guess. Severity in brackets.

1. **D1 (high until pushed): the remote template is not the template that was tested.** `git ls-remote https://github.com/OneAutumnMango/MQDTemplate.git` answers (the repo exists) with HEAD `b89cfc3933f6...`, the same commit as the local HEAD, while the CI files, `scripts/plugin-version.sh`, `scripts/check-tag-version.sh`, `scripts/check-template.sh`, the `.template.config/template.json` change and the README change are uncommitted in the working tree. `tutorials/mod-from-template.md` step 1 (`git clone https://github.com/OneAutumnMango/MQDTemplate.git`) therefore gives an adopter the old template, without `ci.yml`/`release.yml`, while the tutorial and `set-up-ci-for-your-mod.md` describe them. I installed from the local folder, so the clone path itself (clone, then `dotnet new install .\MQDTemplate`) was not run. Fix: push the template changes before the docs go live, then re-run step 1 from a real clone.
2. **D2 (medium): short-name collision is not in the tutorial.** `tutorials/mod-from-template.md` steps 1-2 should include the README's note on the "conflicting templates" error (exit code 103) and `dotnet new uninstall <path>` (a user with the older `MQDAPI Mod` template, same short name `mqd-mod`, hits it; I confirmed it). Better fix in the template: give it a distinct short name (for example `mqdfw-mod`) in `.template.config/template.json`, and change the docs to match. Also the tutorial's check "`dotnet new list mqd-mod` shows it too" should say "shows one row".
3. **D3 (medium): hot-reload page does not say to remove the earlier plugin install.** The tutorial's step 4 installs `plugins\CoolMod\CoolMod.dll`; `how-to/set-up-hot-reload.md` then says to put the DLL in `scripts` but never says to delete `BepInEx\plugins\CoolMod`. With both present the stale copy runs first and the reloadable one takes over its registration (observed). Fix: add a step "Delete `BepInEx\plugins\<Name>` if you deployed it with `PluginsDeployDir`", or say that `ScriptsDeployDir` replaces `PluginsDeployDir`.
4. **D4 (medium): `install-framework.md` does not name the release zip or link to the release page.** "Install the framework from a release" step 1 only says to download "the BepInEx zip from the project's releases" and sends the reader to the `package.sh` row of Repository layout for the name. Fix: give `MQDFramework-0.1.1-BepInEx.zip` and the URL `https://github.com/OneAutumnMango/MQDFramework/releases/tag/0.1.1` directly, and say that the zip holds `BepInEx/plugins/MQDFramework/` with the two DLLs and `LICENSE` (the LICENSE is inside that folder, not at the zip root), so a Windows adopter can extract it with `Expand-Archive`. The page also has no PowerShell block for any step, although the docs style requires PowerShell code blocks for adopter steps.
5. **D5 (low to medium): `install-framework.md` does not mention `doorstop_config.ini.stop`.** In this game BepInEx was installed but switched off by that file name; the only mentions are `run-manual-checks.md` (Prepare step 2) and `troubleshoot.md`. Step 4 of "Install BepInEx" points to Troubleshoot, which covers it, so it is findable but one hop away. Fix: one sentence in "Install BepInEx" step 3-4, or in Prerequisites, and note that an existing BepInEx install need not be repeated.
6. **D6 (high for template users): `how-to/set-up-hot-reload.md` is written only for the framework's `SampleMod`.** Its "Deploy the sample mod to the scripts folder" section uses `Directory.Build.props.user`, `ScriptsDeployDir` there, `dotnet build samples/SampleMod -c Release` and `samples/SampleMod/SampleModPlugin.cs`, none of which exist for a template adopter. The page never mentions the template. What works for the template is `dotnet build -p:ScriptsDeployDir="...\BepInEx\scripts"` or a gitignored `<Name>\<Name>.csproj.user` (README). The tutorial's step 6 links here as "Rebuild without restarting the game". Fix: add a "With the template" subsection (the `-p:ScriptsDeployDir` command, edit `DrawUI`, rebuild, expect the same log lines) and keep the sample steps for framework developers.
7. **D7 (low): ScriptEngine download.** The hot-reload page says "Download `ScriptEngine.dll` from the BepInEx.Debug releases". The release has no `ScriptEngine.dll`; it has `ScriptEngine_r11.2.zip` (12858 bytes) with the single entry `BepInEx\plugins\ScriptEngine.dll` (backslash separators). Fix: name the asset and say to extract it into the game folder (or copy the DLL into `BepInEx\plugins`).
8. **D8 (low): ScriptEngine config file name now known.** Step 3 says "The file name has not been confirmed on a real install". It is `BepInEx\config\com.bepis.bepinex.scriptengine.cfg`, written by "Script Engine v11.2"; the setting names and sections the doc gives are right (`[General] LoadOnStart`, `[AutoReload] EnableFileSystemWatcher`, `[General] ReloadKey`; defaults false, false, F6; `AutoReloadDelay` 3). Fix: name the file, drop "not confirmed", and say it was confirmed on MageQuit with ScriptEngine 11.2.
9. **D9 (medium): `ExpectedGameVersion` guidance does not warn that the UI version can differ.** The template README says "Set to the game's `Application.version` once known", but nothing tells the adopter where to read it. In MageQuit `Application.version` is `1.0.0.42` while the main menu shows `2.4.7`; an adopter copying the UI number gets a warning on every start. Fix: in the tutorial and README say to copy the value from the `Game version <x>` line in `LogOutput.log` (the line shown in M1/M11), and note that it may differ from the version the game displays. The tutorial does not mention `ExpectedGameVersion` at all.
10. **D10 (low): `run-manual-checks.md` prerequisites duplicated and framework-source-centric.** Lines 27 and 28 of the Prerequisites list the same thing twice ("A game with BepInEx 5 installed ... "). The Prepare section assumes the framework source, `Directory.Build.props.user` and `DeployDir`, so an adopter who installed the release zip (or the template user checking only M1, M2 or M11) cannot follow it literally; M1/M2/M11 only need the release zip. Fix: split "Prepare the game" into "with a release" and "from source", or note that steps 1 and 6 are for source builds only.
11. **D11 (low): M11 steps assume a hand-written test mod.** Step 2 says "From a test mod, call `GameVersion.Check("Test", "0.0.0-nomatch")` twice". A template adopter can do the same by setting `ExpectedGameVersion` in `Plugin.cs` (what I did). Fix: say so, and note the template calls `Check` once so the "second call logs nothing" part needs a second call.
12. **D12 (low): M2 does not say how the game must be closed.** The position is saved only when the overlay is hidden, or on a normal quit (`OverlayWindow.Toggle`/`OnApplicationQuit`/`OnDestroy`); a killed process loses it, and `Dump overlay settings` still reports the old `WindowX`/`WindowY` until then. Fix: M2 step 3 "Quit the game from its menu (do not kill it)".
13. **D13 (low): tutorial paths.** `mod-from-template.md` step 3 says the build finishes with `bin\Release\net472\CoolMod.dll`; in the scaffold the full path is `CoolMod\CoolMod\bin\Release\net472\CoolMod.dll` (project folder inside the solution folder) and the DLLs download into `CoolMod\libs\0.1.1\` (solution-level `libs`, one level above the project). The text "built in `bin\Release\net472`" in the intro is ambiguous for the same reason. Fix: use `CoolMod\CoolMod\bin\Release\net472\` and `CoolMod\libs\0.1.1\`.
14. **D14 (low): `status-and-known-issues.md` is now out of date** (not a defect of the walkthrough but a consequence): M11 can be marked PASS (one game: MageQuit, Unity 2018.4.0f1, `Application.version` `1.0.0.42`), and the M8 text about "Dump overlay settings" can say it was run and logged all nine settings values; the "ScriptEngine config file name" caveat in `set-up-hot-reload.md` can be removed (D8). M12 was not run (the "Installed Plugins" entry only showed collapsed in the screenshots; not expanded or refreshed).

## Not verified / pending

- `git clone` of the template from GitHub (D1): the remote does not yet hold the tested changes.
- M3-M10, M12 not run. M8 steps 1-3 (scene dumps) not run. The reload order "new added first" and five repeated reloads (M7) not run.
- The CI workflows (`ci.yml`, `release.yml`) and `scripts/package.sh` were not exercised here (no GitHub, no Git Bash packaging step) except that the scaffold contains them.
- Only one game (MageQuit) and one Unity version.

## Changed outside the task

- Nothing in the repos, nothing in the real MageQuit install, nothing in the real `dotnet new` hive, no registry or graphics settings.
- Scratch only (all under the session scratchpad): the game copy, `hive` and `hive2` (isolated template hives; `hive2` also holds the user's `MQDAPI` template as a read-only install by path), `work\MageProbe` (the scaffolded mod), `work\AmbigTest` (empty failed scaffold), helper scripts in `tools\` and a stub `PIL` package in `stubs\` (the `um` CLI would not start without numpy and Pillow; I did not install anything).
- Screenshot method: `um win shot` could not capture (the available ffmpeg has no `gfxcapture` filter, and `um win setup` would have downloaded one), so I captured the game's client rectangle with `CopyFromScreen` after focusing the game. One early capture grabbed the Claude window instead because the game was behind it; I deleted that file. Full-frame captures (which show the user's Steam name in the menu) are only in the scratchpad `work\` folder; the project-scratch screenshots are overlay crops.
- Anything surprising: the user was typing at times (idle was 9 s at one launch); I only sent input when `idle` was above about 45 s, with short sessions. The game log is flushed late (the "Overlay settings" lines appeared a few seconds after the click). The real install's BepInEx is disabled by `.stop`.

## Screenshots (all under `C:\msys64\home\david\mqd_modding\MQDFramework\.superpowers\sdd\2026-12-08-adopter-docs-and-template-ci\`)

- `task5-overlay-mageprobe-expanded.png` (step 3: MageProbe section expanded)
- `task5-overlay-tools-dump-settings.png` (Tools section)
- `task5-m2-overlay-restored-position.png` (M2: window restored at the saved position)
- `task5-hotreload-build1.png`, `task5-hotreload-build2.png`, `task5-hotreload-build3.png` (step 5)

## State left

Game not running; no helpers running. Copy at `C:\Users\david\AppData\Local\Temp\claude\s\429617598870\scratchpad\MageQuitCopy` with: BepInEx 5.4.23.4 (on), MQDFramework 0.1.1 (`MQDFramework.dll` `f08223f7...`, `MQDFramework.Core.dll` `638379c2...`, also in `BepInEx\core`), ScriptEngine 11.2 with `LoadOnStart=true`, `EnableFileSystemWatcher=true`, `ReloadKey=F7`, MageProbe (build 3) in `BepInEx\scripts`. Logs of each run are in `...\scratchpad\work\log-*.log`.
