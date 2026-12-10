---
title: Set up hot reload
---

# Set up hot reload

Rebuild a mod and see the change in the running game without restarting it, by loading the mod through the ScriptEngine plugin.

## Prerequisites

- The framework installed in the game (see [Install BepInEx and the framework](install-framework.md)).
- A mod that derives from <xref:MQDFramework.Reload.ReloadableMod> (see [Add a section and widgets to the overlay](add-an-overlay-section.md)). To hot-reload a mod that does not, see [Use a mod without ReloadableMod](#use-a-mod-without-reloadablemod).
- This setup was run with ScriptEngine 11.2: checks M6 and M7 with the sample mod (on a game not named in the record), and two reloads of a mod made from the template on MageQuit (see [Status and known issues](../reference/status-and-known-issues.md)). For what happens during a reload, see [Hot reload](../explanation/hot-reload.md).

## Set up ScriptEngine

1. Download `ScriptEngine_r11.2.zip` from the [BepInEx.Debug releases](https://github.com/BepInEx/BepInEx.Debug/releases) (release `r11.2`) and extract it into the game folder. It contains one file, `BepInEx\plugins\ScriptEngine.dll`. Check that the file is in `BepInEx/plugins`.
2. Put your mod DLL in `BepInEx/scripts`, not in `plugins`. ScriptEngine loads DLLs from `scripts`; a DLL in `plugins` is loaded once by BepInEx and never reloaded. If you installed the mod earlier into `BepInEx\plugins\<Name>` (for example with `PluginsDeployDir`), delete that folder. With both copies present, BepInEx loads both, the stale copy in `plugins` runs first and the reloadable one then takes over its registration.
3. Launch the game once so ScriptEngine writes its config file, then quit. The file is `BepInEx\config\com.bepis.bepinex.scriptengine.cfg` (confirmed on MageQuit with ScriptEngine 11.2 on 2026-12-08).
4. In that file, set `LoadOnStart` to `true` in `[General]` (default `false`; otherwise the scripts are loaded on the first reload).
5. In that file, set `EnableFileSystemWatcher` to `true` in `[AutoReload]` (default `false`). A rebuilt DLL is then applied shortly after the file changes (about 3 seconds with the default `AutoReloadDelay`).
6. If ScriptEngine's `ReloadKey` (default `F6`) clashes with the framework's overlay key, change one of them: set `ReloadKey` to another key such as `F7`, or change `ToggleKey` as described in [Work with settings](work-with-settings.md).
7. Keep `MQDFramework.dll` and `MQDFramework.Core.dll` in `plugins`. They are never reloaded; only your mod's DLL is.
8. Also copy `MQDFramework.dll` and `MQDFramework.Core.dll` into `BepInEx/core`. ScriptEngine reads your mod with Cecil and looks for the assemblies it references only in `BepInEx/scripts`, the game's `Managed` folder and `BepInEx/core`. Without this it cannot see the <xref:MQDFramework.Reload.ReloadableMod> base class, the plugin's `Info` stays `null`, and the first load works but the next reload throws a `NullReferenceException` inside ScriptEngine (see [Troubleshoot problems](troubleshoot.md)). The copies in `core` are used only to resolve types; the running framework is the one in `plugins`. When you deploy the framework with `DeployDir` (see [Deploy the framework automatically](deploy-automatically.md)), the build copies both DLLs into `BepInEx/core` for you if that folder exists next to `DeployDir`, or in the folder set as `BepInExCoreDir`. Otherwise copy them again after you rebuild the framework.
9. Put the `.pdb` next to your mod's DLL in `scripts`. ScriptEngine 11.2 refuses a DLL without a symbol file (`SymbolsNotFoundException`). The template's and the sample's builds copy it for you.

## Deploy a mod made from the template

1. Create the `BepInEx/scripts` folder in the game folder if it does not exist. The build copies the DLL only into an existing folder and otherwise skips the copy silently.
2. In the mod's root folder (next to `<Name>.sln`), build with `ScriptsDeployDir` set to that folder. Replace the path with your own:

   ```powershell
   dotnet build -c Release -p:ScriptsDeployDir="C:\Games\MyGame\BepInEx\scripts"
   ```

   To keep the path out of the command, copy `Config.Build.user.props.template` in the same folder to `Config.Build.user.props`, which is gitignored, and set the property there (edit or delete the file's other properties):

   ```powershell
   Copy-Item Config.Build.user.props.template Config.Build.user.props
   ```

   ```xml
   <Project>
     <PropertyGroup>
       <ScriptsDeployDir>C:\Games\MyGame\BepInEx\scripts</ScriptsDeployDir>
     </PropertyGroup>
   </Project>
   ```

   Set only one of `ScriptsDeployDir` and `PluginsDeployDir`; see [Mod template reference](../reference/mod-template.md#run-it-in-a-game). With both set the build warns `Both ScriptsDeployDir and PluginsDeployDir are set; BepInEx will load the mod twice. Set only one.` If `GameDir` in the file is wrong or the folder does not exist, the build warns `GameDir is set but no *_Data/Managed folder was found under it` and uses the Unity stubs: edit the path or delete the `GameDir` property.

   Check: the build output contains `[<Name>] Deployed to` followed by the scripts folder, and the folder holds `<Name>.dll` and `<Name>.pdb`.
3. Start the game, open the overlay and expand the mod's section. It shows the label `<Name> v1.0.0`.
4. In `Plugin.cs`, change the label text in `DrawUI` and run the build command again.
5. Wait about 3 seconds. The log shows ScriptEngine's lines `Unloading old plugin instances` and `Reloaded all plugins!`, then the mod's `loading.` and `ready.` lines once. The overlay still has exactly one section for the mod and shows the new label. The section starts collapsed after a reload: expand it again.

This is the path that was run for a template mod: two rebuilds, one section each time, no errors in the log.

## Deploy the sample mod (framework developers)

These steps use the framework repository's own sample.

1. Create the `BepInEx/scripts` folder in the game folder if it does not exist. The build copies the DLL only into an existing folder and otherwise skips the copy silently.
2. In `Directory.Build.props.user`, set `ScriptsDeployDir` to that folder. Create the file as described in [Deploy the framework automatically](deploy-automatically.md).
3. Build the sample with `dotnet build samples/SampleMod -c Release`. Each build copies `SampleMod.dll` and `SampleMod.pdb` there.
4. Start the game, open the overlay and expand the "Sample Mod" section. It shows the label "Sample build 1".
5. In `samples/SampleMod/SampleModPlugin.cs`, change `"Sample build 1"` in `DrawUI` to `"Sample build 2"` and run the build command again.
6. Wait for ScriptEngine to apply the new DLL. The section "Sample Mod" now shows "Sample build 2" without a restart.

To make your own mod survive reloads without leftovers, see [Make a mod reload-safe](make-a-mod-reload-safe.md). If you see duplicates or a "mod name already registered by another mod" error after a reload, see [Troubleshoot problems](troubleshoot.md).

## Use a mod without ReloadableMod

A plain `BaseUnityPlugin` can use the framework's registries directly, but it must unregister everything itself.

1. Read `FrameworkPlugin.Mods` (<xref:MQDFramework.Modding.ModManager>) and `FrameworkPlugin.UIRegistry` (<xref:MQDFramework.UI.ModUIRegistry>), both static properties of <xref:MQDFramework.FrameworkPlugin>.
2. Check both for `null` before use. They are `null` when the framework failed to initialize.
3. Call `UIRegistry.RegisterMod` inside a `try`/`catch` and log the exception, so that an exception does not escape `Awake`. When it throws is listed in [Overlay and UI](../reference/overlay-and-ui.md).
4. Call `Mods.RegisterMod` with your name and your plugin GUID to get a <xref:MQDFramework.Modding.ModuleManager> for your modules.
5. In `OnDestroy`, call `UIRegistry.UnregisterMod` and `Mods.UnregisterMod` with your name (what `UnregisterMod` does is in [Modules and mods](../reference/modules-and-mods.md)).
6. Remove everything else the mod created, as listed in [Make a mod reload-safe](make-a-mod-reload-safe.md).

## Next steps

- Make sure a reload leaves nothing behind: [Make a mod reload-safe](make-a-mod-reload-safe.md).
- Fix a reload that fails: [Troubleshoot problems](troubleshoot.md).
