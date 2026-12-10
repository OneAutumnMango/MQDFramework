---
title: Load asset bundles
---

# Load asset bundles

Load a Unity asset bundle from a mod, use an asset from it, and have the framework unload the bundle when the mod is reloaded.

Loading bundles through the framework has been compile-verified and reviewed but not run in a game: manual check M13 is `NOT RUN` (see [Status and known issues](../reference/status-and-known-issues.md)). Treat everything on this page about runtime behaviour as intended behaviour until M13 is recorded.

## Prerequisites

- A mod that derives from <xref:MQDFramework.Reload.ReloadableMod> (see [Add a section and widgets to the overlay](add-an-overlay-section.md)). Its `Bundles` property (<xref:MQDFramework.Reload.ReloadableMod.Bundles>) is a <xref:MQDFramework.Assets.BundleLoader> that unloads every bundle it loaded when the plugin is destroyed. A mod that does not derive from `ReloadableMod` can create a `BundleLoader` itself, but must call `UnloadAll` itself.
- The Unity editor in the same version as the game. A bundle built with another Unity version may fail to load. The framework is built for Unity 2018.4 (see [Compatibility](../reference/compatibility.md)); read your game's real version from the `Game version <x>, Unity <y>` line in `BepInEx/LogOutput.log`.

## Build a bundle in the Unity editor

1. In a Unity project of the game's Unity version, select an asset (for example a prefab) and set its asset bundle name in the Inspector, for example `my.bundle`.
2. Add an editor script under an `Editor` folder that builds the bundles for 64-bit Windows:

   ```csharp
   using System.IO;
   using UnityEditor;

   public static class BuildBundles
   {
       [MenuItem("Assets/Build bundles")]
       public static void Build()
       {
           Directory.CreateDirectory("Build");
           BuildPipeline.BuildAssetBundles("Build", BuildAssetBundleOptions.None, BuildTarget.StandaloneWindows64);
       }
   }
   ```

3. Run the menu item. The `Build` folder now contains `my.bundle` (and a manifest file you do not need to ship).
4. Note the asset's name or path inside the bundle, for example `Assets/MyMod/Thing.prefab`. You need it in step 4 of the next section.

Check: `my.bundle` exists in the `Build` folder.

## Load a bundle from a file next to the plugin

1. Copy `my.bundle` next to your mod's DLL (for hot reload, into `BepInEx/scripts`; see [Set up hot reload](set-up-hot-reload.md)).
2. In `Awake`, build the path from the plugin's location. `Info.Location` is the path of the plugin DLL:

   ```csharp
   var directory = Path.GetDirectoryName(Info.Location);
   var bundle = Bundles.LoadFromFile(Path.Combine(directory, "my.bundle"));
   ```

3. Check the result for `null`. Every `Load*` method logs the problem and returns `null` instead of throwing, so a missing or broken bundle never stops `Awake`:

   ```csharp
   if (bundle == null)
   {
       return;
   }
   ```

4. Load an asset by name with `LoadAsset<T>` and use it. The bundle loader logs a missing asset (with up to 10 asset names the bundle does contain) or a wrong type and returns `null`:

   ```csharp
   var owned = CreateOwnedObject("MyMod.Things");
   var prefab = Bundles.LoadAsset<GameObject>(bundle, "Assets/MyMod/Thing.prefab");
   if (prefab != null)
   {
       var instance = Instantiate(prefab, owned.transform);
   }
   ```

5. If you instantiate objects from the bundle, create them so the framework can destroy them on reload, for example by making the instance a child of an object from `CreateOwnedObject`, or destroy it in `OnBeforeCleanup`.

Check: the game runs with no error line from your mod in `BepInEx/LogOutput.log`, and the asset is in the scene.

## Load a bundle embedded in the DLL

Use this to ship the bundle inside the mod DLL, so there is one file to deploy.

1. In the mod's `.csproj`, embed the file with an explicit resource name:

   ```xml
   <ItemGroup>
     <EmbeddedResource Include="Assets\my.bundle" LogicalName="MyMod.Assets.my.bundle" />
   </ItemGroup>
   ```

2. Load it with that resource name:

   ```csharp
   var bundle = Bundles.LoadEmbedded(Assembly.GetExecutingAssembly(), "MyMod.Assets.my.bundle");
   ```

3. If the name is wrong, the log lists the resource names the assembly does contain.

Check: the bundle loads (not `null`) and `LoadAsset<T>` finds the asset.

## What cleanup does

When the plugin is destroyed, `ReloadableMod` runs its cleanup steps in this order (see [Modules and mods](../reference/modules-and-mods.md#cleanup)): the owned objects are passed to `Destroy` (Unity removes them at the end of the frame), then the bundles are unloaded with `Unload(true)`, then the content ids of this build are removed, and then the mod is unregistered.

`Unload(true)` also destroys every asset that was loaded from the bundle. Do not keep references to loaded assets in static fields or in framework or game structures across a reload; after a reload they are destroyed objects.

## What happens when a bundle is loaded again after a reload

Unity refuses to load the same bundle twice, and with hot reload the new build may load it before the old build is destroyed. <xref:MQDFramework.Assets.BundleLoader> therefore recognises a bundle held by an older build of the same mod and takes it over.

- **Identity.** A bundle is identified by the plugin GUID plus the full file path (`LoadFromFile`) or the resource name (`LoadEmbedded`). The assembly name is deliberately not part of it: hot-reload hosts such as ScriptEngine typically rename each reloaded assembly, so the name would differ between builds.
- **Takeover.** If an older build of the same mod still holds the bundle, it is unloaded with `Unload(true)` and the new build loads it. The log shows `Asset bundle '<source>' of an earlier build (generation <n>) of this plugin was unloaded; generation <m> took it over.` The old build's later cleanup leaves the bundle alone. This line appears only when the new build loads before the old build is destroyed; its absence is normal when the old build was destroyed first.
- **Newer holder.** If a newer build already holds the bundle, the load fails: you get `null` and an error line saying the bundle is held by a newer build.
- **Same build.** A second load of the same source in the same build is refused with an error, because Unity would refuse it too. Load once and reuse the result.
- **Streams.** A bundle loaded with `LoadFromStream` has no identity and is never taken over. A hot-reloading mod should prefer `LoadFromFile` or `LoadEmbedded`. The loader owns a stream you pass to `LoadFromStream`: do not dispose it yourself.

Not covered: async loading, downloading, dependency manifests and scenes in bundles.

## Troubleshooting

- **`Asset bundle file not found: <path>`.** The file is not where `Info.Location` points. Check the folder; for hot reload the bundle must be next to the DLL in `BepInEx/scripts`.
- **`Embedded resource '<name>' not found in assembly '<assembly>'`.** The name must match the resource name exactly; the message lists the names that exist. Use `LogicalName` in the csproj as shown above.
- **`Unity could not load asset bundle '<source>'`.** The bundle is corrupt, was built with another Unity version or build target, or is already loaded by something else. Rebuild it with the game's Unity version for `StandaloneWindows64`.
- **`Asset '<name>' not found in bundle`.** The message lists up to 10 asset names in the bundle; use one of them, with the path as the bundle stores it.
- **A reload logs an error that the bundle is held by a newer build.** An older build tried to load it after a newer one had taken it. Load bundles from `Awake`, not from a callback that can run on an old build.
- **The rebuilt bundle file cannot be copied over.** Unity may keep a loaded bundle file open. Whether it does while the game runs, and whether the rebuild's copy step can replace it, is recorded with M13 (see [Run the manual in-game checks](run-manual-checks.md#m13-asset-bundle-and-content-registry)). Until then, treat it as unknown.

## Next steps

- Claim ids for the content a bundle provides: [Use the content registry](use-the-content-registry.md).
- Make the rest of the mod reload-safe: [Make a mod reload-safe](make-a-mod-reload-safe.md).
