using System;
using System.Collections.Generic;
using MQDFramework.Logging;
using MQDFramework.Modding;
using UnityEngine;

namespace MQDFramework.UI
{
    /// <summary>
    /// The built-in "MQDFramework Modules" overlay entry: one check box per module of every registered mod. A click only queues a
    /// request (<see cref="FrameworkPlugin.ToggleQueue"/>); the plugin applies it in its next <c>Update</c>, so the
    /// number of controls does not change in the middle of an IMGUI event.
    /// </summary>
    public static class ModulesPanel
    {
        /// <summary>The name of the overlay entry.</summary>
        public const string ModName = "MQDFramework Modules";

        private static List<ModRow> _rows;

        /// <summary>Registers the modules entry (priority 880). Never throws; a failure is logged.</summary>
        /// <param name="registry">The overlay registry to add the entry to; <c>null</c> is logged and ignored.</param>
        public static void Register(ModUIRegistry registry)
        {
            try
            {
                if (registry == null)
                {
                    throw new ArgumentNullException(nameof(registry));
                }

                registry.RegisterMod(ModName, "Loads and unloads the modules of the registered mods. A change is applied on the next frame.", Draw, 880);
            }
            catch (Exception ex)
            {
                new BepInExLogAdapter(FrameworkPlugin.Log).Error($"Could not register the {ModName} entry: {ex}");
            }
        }

        private static void Draw()
        {
            // The snapshot is taken only on the Layout event and reused by the other events of the frame, so Layout
            // and Repaint draw the same number of controls even if a mod registers or a module changes in between.
            if (Event.current.type == EventType.Layout)
            {
                _rows = Snapshot(FrameworkPlugin.Mods);
            }

            var rows = _rows;
            if (rows == null)
            {
                // The first draw was not a Layout event: draw nothing until the next one.
                return;
            }

            if (rows.Count == 0)
            {
                UIComponents.Label("No mods are registered.", StyleManager.Grey);
                return;
            }

            var queue = FrameworkPlugin.ToggleQueue;
            foreach (var row in rows)
            {
                UIComponents.Label(row.ModName, StyleManager.Accent);
                if (row.Modules.Count == 0)
                {
                    UIComponents.Label("(no modules)", StyleManager.Grey);
                    continue;
                }

                foreach (var module in row.Modules)
                {
                    var wanted = UIComponents.Toggle(module.Name, module.Loaded);
                    if (wanted != module.Loaded && queue != null)
                    {
                        queue.Request(row.ModName, module.Name, wanted);
                    }
                }
            }
        }

        private static List<ModRow> Snapshot(ModManager mods)
        {
            var rows = new List<ModRow>();
            if (mods == null)
            {
                return rows;
            }

            foreach (var entry in mods.GetAllMods())
            {
                var row = new ModRow { ModName = entry.ModName };
                foreach (var name in entry.Modules.GetAllModuleNames())
                {
                    row.Modules.Add(new ModuleRow { Name = name, Loaded = entry.Modules.IsModuleLoaded(name) });
                }

                rows.Add(row);
            }

            return rows;
        }

        private sealed class ModRow
        {
            public string ModName;
            public readonly List<ModuleRow> Modules = new List<ModuleRow>();
        }

        private sealed class ModuleRow
        {
            public string Name;
            public bool Loaded;
        }
    }
}
