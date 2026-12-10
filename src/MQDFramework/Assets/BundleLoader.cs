using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using MQDFramework.Logging;
using UnityEngine;

namespace MQDFramework.Assets
{
    /// <summary>
    /// Loads Unity asset bundles from files, streams and embedded resources and unloads them again when a mod is
    /// reloaded. Normally used through <c>ReloadableMod.Bundles</c>, which unloads every bundle on destroy.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every <c>Load*</c> method logs problems and returns <c>null</c> instead of throwing, so a missing or broken bundle
    /// never stops a mod's <c>Awake</c>. Check the result for <c>null</c> before using it.
    /// </para>
    /// <para>
    /// Objects loaded from a bundle are destroyed when the bundle is unloaded with <c>Unload(true)</c> (the default of
    /// <see cref="UnloadAll"/>), which is what happens when the owning mod is destroyed. Do not keep references to such
    /// assets in state that outlives the mod.
    /// </para>
    /// <para>
    /// A stream given to <see cref="LoadFromStream"/> belongs to the loader from then on: Unity reads from it for as long as
    /// the bundle is loaded, so it is disposed only when the bundle is unloaded, or immediately when the load fails. Do not
    /// dispose it yourself.
    /// </para>
    /// <para>
    /// Unity refuses to load the same bundle twice. If an older build of the same plugin (same owner GUID, a lower
    /// generation) still holds a bundle that this loader loads from the same file or embedded resource, that older bundle
    /// is unloaded first and this build takes it over; the older build's later <see cref="UnloadAll"/> leaves it alone. If a
    /// newer build (a higher generation) already holds the bundle, the load is refused with an error and nothing changes.
    /// A bundle is identified by the owner GUID plus the full file path, or for an embedded bundle the resource name. The
    /// assembly name is deliberately not part of the identity: ScriptEngine renames every reloaded assembly, so it differs
    /// between builds and would stop a reloaded build from recognising the bundle of the build it replaces. Bundles
    /// loaded with <see cref="LoadFromStream"/> have no source name and are never taken over.
    /// </para>
    /// <para>
    /// Not covered: async loading, downloading, dependency manifests, scenes in bundles, and any check of the bundle
    /// format or Unity version. Loading bundles has not been verified in a real game yet.
    /// </para>
    /// </remarks>
    public sealed class BundleLoader
    {
        // Lives in the framework assembly, which ScriptEngine never reloads, so it survives mod reloads.
        // Maps "{ownerGuid}|{sourceKey}" to what currently holds that bundle.
        private static readonly Dictionary<string, Held> HeldBundles = new Dictionary<string, Held>(StringComparer.Ordinal);
        private static readonly object HeldLock = new object();

        private readonly string _ownerGuid;
        private readonly int _generation;
        private readonly ILog _log;
        private readonly List<Held> _tracked = new List<Held>();

        /// <summary>Creates a loader.</summary>
        /// <param name="ownerGuid">GUID of the plugin that owns the bundles; used to recognise an older build of the same plugin.</param>
        /// <param name="generation">The generation of the build that owns this loader; it rises with each build of the same plugin, and a higher generation takes over the bundles of a lower one.</param>
        /// <param name="log">Where problems are reported; may be <c>null</c> to log nothing.</param>
        public BundleLoader(string ownerGuid, int generation, ILog log)
        {
            _ownerGuid = ownerGuid ?? string.Empty;
            _generation = generation;
            _log = log ?? NullLog.Instance;
        }

        /// <summary>Gets the number of bundles this loader currently tracks.</summary>
        public int Count
        {
            get { return _tracked.Count; }
        }

        /// <summary>Loads a bundle from a file. Problems are logged and <c>null</c> is returned.</summary>
        /// <param name="path">Path of the bundle file. Must not be null or empty.</param>
        /// <returns>The loaded bundle, or <c>null</c> when the path is invalid, the file is missing or Unity cannot load it.</returns>
        public AssetBundle LoadFromFile(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path))
                {
                    LogError("LoadFromFile needs a non-empty path; nothing was loaded.");
                    return null;
                }

                var full = Path.GetFullPath(path);
                if (!File.Exists(full))
                {
                    LogError($"Asset bundle file not found: {full}");
                    return null;
                }

                return LoadCore("file:" + full, full, null, () => AssetBundle.LoadFromFile(full));
            }
            catch (Exception ex)
            {
                LogError($"Could not load asset bundle file '{path}': {ex}");
                return null;
            }
        }

        /// <summary>
        /// Loads a bundle from a stream. The loader takes ownership of the stream: it is disposed when the bundle is
        /// unloaded, or at once when loading fails. Problems are logged and <c>null</c> is returned.
        /// </summary>
        /// <param name="stream">A readable, seekable stream that holds the bundle. Must not be null.</param>
        /// <returns>The loaded bundle, or <c>null</c> when the stream is null or Unity cannot load it.</returns>
        public AssetBundle LoadFromStream(Stream stream)
        {
            if (stream == null)
            {
                LogError("LoadFromStream needs a stream; nothing was loaded.");
                return null;
            }

            return LoadCore(null, "stream", stream, () => AssetBundle.LoadFromStream(stream));
        }

        /// <summary>
        /// Loads a bundle that is embedded in an assembly as a manifest resource. The stream is owned by the loader (see
        /// <see cref="LoadFromStream"/>). Problems are logged and <c>null</c> is returned; a missing resource is reported
        /// together with the names of the resources the assembly does contain.
        /// </summary>
        /// <param name="assembly">The assembly that contains the resource. Must not be null.</param>
        /// <param name="resourceName">Full manifest resource name. Must not be null or empty.</param>
        /// <returns>The loaded bundle, or <c>null</c> on any problem.</returns>
        public AssetBundle LoadEmbedded(Assembly assembly, string resourceName)
        {
            Stream stream = null;
            try
            {
                if (assembly == null)
                {
                    LogError("LoadEmbedded needs an assembly; nothing was loaded.");
                    return null;
                }

                if (string.IsNullOrEmpty(resourceName))
                {
                    LogError("LoadEmbedded needs a non-empty resource name; nothing was loaded.");
                    return null;
                }

                var assemblyName = assembly.GetName().Name;
                stream = assembly.GetManifestResourceStream(resourceName);
                if (stream == null)
                {
                    LogError($"Embedded resource '{resourceName}' not found in assembly '{assemblyName}'. Resources: {DescribeResources(assembly)}");
                    return null;
                }

                if (!stream.CanSeek)
                {
                    // Unity needs a seekable stream; the copy replaces the original, which is released here.
                    var copy = new MemoryStream();
                    try
                    {
                        stream.CopyTo(copy);
                        copy.Position = 0;
                    }
                    catch (Exception)
                    {
                        DisposeStream(copy, resourceName);
                        throw;
                    }

                    DisposeStream(stream, resourceName);
                    stream = copy;
                }

                // From here the stream belongs to LoadCore, which disposes it on every failure.
                var owned = stream;
                stream = null;
                return LoadCore("embedded:" + resourceName, resourceName, owned, () => AssetBundle.LoadFromStream(owned));
            }
            catch (Exception ex)
            {
                LogError($"Could not load embedded asset bundle '{resourceName}': {ex}");
                DisposeStream(stream, resourceName);
                return null;
            }
        }

        /// <summary>
        /// Loads an asset from a bundle by name. Problems are logged and <c>null</c> is returned. A missing asset is
        /// reported with up to 10 of the names the bundle contains.
        /// </summary>
        /// <typeparam name="T">The expected asset type.</typeparam>
        /// <param name="bundle">The bundle to read from. Must not be null.</param>
        /// <param name="assetName">Asset name or path inside the bundle. Must not be null or empty.</param>
        /// <returns>The asset, or <c>null</c> when it is missing, has another type or loading fails.</returns>
        public T LoadAsset<T>(AssetBundle bundle, string assetName)
            where T : UnityEngine.Object
        {
            try
            {
                if (bundle == null)
                {
                    LogError($"LoadAsset needs a loaded bundle; asset '{assetName}' was not loaded.");
                    return null;
                }

                if (string.IsNullOrEmpty(assetName))
                {
                    LogError($"LoadAsset needs a non-empty asset name; nothing was loaded from bundle '{bundle.name}'.");
                    return null;
                }

                var asset = bundle.LoadAsset<T>(assetName);
                if (asset != null)
                {
                    return asset;
                }

                // Tell a wrong type from a missing name by asking for the asset without a type.
                var untyped = bundle.LoadAsset(assetName);
                if (untyped != null)
                {
                    LogError($"Asset '{assetName}' in bundle '{bundle.name}' is a {untyped.GetType().Name}, not a {typeof(T).Name}.");
                }
                else
                {
                    LogError($"Asset '{assetName}' not found in bundle '{bundle.name}'. Assets: {DescribeAssets(bundle)}");
                }

                return null;
            }
            catch (Exception ex)
            {
                LogError($"Could not load asset '{assetName}' from a bundle: {ex}");
                return null;
            }
        }

        /// <summary>
        /// Unloads every bundle this loader tracks and disposes their streams. A failure on one bundle is logged and does
        /// not stop the others. Bundles that Unity already destroyed, or that a newer build took over, are not unloaded.
        /// Safe to call more than once.
        /// </summary>
        /// <param name="unloadAllLoadedObjects">
        /// When true (the default) the assets loaded from the bundles are destroyed too; when false they stay alive but
        /// can no longer be reloaded from the bundle.
        /// </param>
        /// <returns>The number of bundles that were unloaded.</returns>
        public int UnloadAll(bool unloadAllLoadedObjects = true)
        {
            var snapshot = _tracked.ToArray();
            _tracked.Clear();

            var unloaded = 0;
            foreach (var held in snapshot)
            {
                if (Discard(held, unloadAllLoadedObjects))
                {
                    unloaded++;
                }
            }

            return unloaded;
        }

        // Shared by every Load* method. sourceKey is null for a bundle without a stable source (LoadFromStream), which
        // is never taken over. A passed-in stream is disposed unless the bundle ends up tracked.
        private AssetBundle LoadCore(string sourceKey, string display, Stream stream, Func<AssetBundle> load)
        {
            AssetBundle bundle = null;
            var tracked = false;
            try
            {
                var key = sourceKey == null ? null : _ownerGuid + "|" + sourceKey;
                if (key != null && !ClaimKey(key, display))
                {
                    return null;
                }

                bundle = load();
                if (bundle == null)
                {
                    LogError($"Unity could not load asset bundle '{display}' (it may be corrupt, built for another Unity version, or already loaded).");
                    return null;
                }

                var held = new Held(this, key, display, bundle, stream);
                _tracked.Add(held);
                if (key != null)
                {
                    lock (HeldLock)
                    {
                        HeldBundles[key] = held;
                    }
                }

                tracked = true;
                return bundle;
            }
            catch (Exception ex)
            {
                LogError($"Could not load asset bundle '{display}': {ex}");
                return null;
            }
            finally
            {
                if (!tracked)
                {
                    if (bundle != null)
                    {
                        TryUnload(bundle, display);
                    }

                    DisposeStream(stream, display);
                }
            }
        }

        // Decides what happens when the key is already held. Returns true when loading may go ahead.
        private bool ClaimKey(string key, string display)
        {
            Held existing;
            lock (HeldLock)
            {
                HeldBundles.TryGetValue(key, out existing);
            }

            if (existing == null)
            {
                return true;
            }

            if (existing.Bundle == null)
            {
                // Destroyed behind our back (Unity null); only the bookkeeping is left to clear.
                existing.Loader.Discard(existing, true);
                return true;
            }

            if (ReferenceEquals(existing.Loader, this))
            {
                LogError($"Asset bundle '{display}' is already loaded by this loader; unload it first or reuse the loaded bundle.");
                return false;
            }

            if (existing.Loader._generation == _generation)
            {
                LogError($"Asset bundle '{display}' is already loaded by another BundleLoader of this plugin build; nothing was loaded.");
                return false;
            }

            if (existing.Loader._generation > _generation)
            {
                LogError($"Asset bundle '{display}' is already held by a newer build (generation {existing.Loader._generation}) of this mod; this older build (generation {_generation}) did not load it.");
                return false;
            }

            // An older build of the same plugin (same owner GUID) that has not been cleaned up yet.
            var olderGeneration = existing.Loader._generation;
            existing.Loader.Discard(existing, true);
            LogInfo($"Asset bundle '{display}' of an earlier build (generation {olderGeneration}) of this plugin was unloaded; generation {_generation} took it over.");
            return true;
        }

        // Unloads one tracked bundle and disposes its stream, each in its own try/catch, then forgets it everywhere.
        // Returns true when the bundle was actually unloaded. Used for this loader's entries and for takeovers.
        private bool Discard(Held held, bool unloadAllLoadedObjects)
        {
            var unloaded = false;
            try
            {
                // Unity-destroyed bundles compare equal to null and must not be touched.
                if (held.Bundle != null)
                {
                    held.Bundle.Unload(unloadAllLoadedObjects);
                    unloaded = true;
                }
            }
            catch (Exception ex)
            {
                LogError($"Could not unload asset bundle '{held.Display}': {ex}");
            }

            DisposeStream(held.Stream, held.Display);

            held.Loader._tracked.Remove(held);
            if (held.Key != null)
            {
                lock (HeldLock)
                {
                    Held current;
                    if (HeldBundles.TryGetValue(held.Key, out current) && ReferenceEquals(current, held))
                    {
                        HeldBundles.Remove(held.Key);
                    }
                }
            }

            return unloaded;
        }

        private void TryUnload(AssetBundle bundle, string display)
        {
            try
            {
                bundle.Unload(true);
            }
            catch (Exception ex)
            {
                LogError($"Could not unload asset bundle '{display}' after a failed load: {ex}");
            }
        }

        private void DisposeStream(Stream stream, string display)
        {
            if (stream == null)
            {
                return;
            }

            try
            {
                stream.Dispose();
            }
            catch (Exception ex)
            {
                LogError($"Could not dispose the stream of asset bundle '{display}': {ex}");
            }
        }

        private static string DescribeResources(Assembly assembly)
        {
            try
            {
                var names = assembly.GetManifestResourceNames();
                return names.Length == 0 ? "(none)" : string.Join(", ", names);
            }
            catch (Exception ex)
            {
                return "(could not list: " + ex.Message + ")";
            }
        }

        private static string DescribeAssets(AssetBundle bundle)
        {
            try
            {
                const int Limit = 10;
                var names = bundle.GetAllAssetNames();
                if (names == null || names.Length == 0)
                {
                    return "(none)";
                }

                var shown = string.Join(", ", names, 0, Math.Min(names.Length, Limit));
                return names.Length > Limit ? shown + $" (and {names.Length - Limit} more)" : shown;
            }
            catch (Exception ex)
            {
                return "(could not list: " + ex.Message + ")";
            }
        }

        // The log is a caller-supplied interface; a throwing sink must not break the never-throws promise.
        private void LogError(string message)
        {
            try
            {
                _log.Error(message);
            }
            catch (Exception)
            {
                // Swallowed on purpose.
            }
        }

        private void LogInfo(string message)
        {
            try
            {
                _log.Info(message);
            }
            catch (Exception)
            {
                // Swallowed on purpose.
            }
        }

        private sealed class Held
        {
            internal Held(BundleLoader loader, string key, string display, AssetBundle bundle, Stream stream)
            {
                Loader = loader;
                Key = key;
                Display = display;
                Bundle = bundle;
                Stream = stream;
            }

            internal BundleLoader Loader { get; }

            // "{ownerGuid}|{sourceKey}" in the static map, or null when the bundle has no stable source.
            internal string Key { get; }

            internal string Display { get; }

            internal AssetBundle Bundle { get; }

            internal Stream Stream { get; }
        }
    }
}
