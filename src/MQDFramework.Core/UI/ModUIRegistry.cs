using System;
using System.Collections.Generic;

namespace MQDFramework.UI
{
    /// <summary>Holds the overlay sections registered by mods, sorted for display.</summary>
    public sealed class ModUIRegistry
    {
        private readonly Dictionary<string, ModUIEntry> _entries = new Dictionary<string, ModUIEntry>(StringComparer.Ordinal);
        private IReadOnlyList<ModUIEntry> _sorted;

        // Sort keys of the entries in _sorted as they were when it was built; a public setter can change them later.
        private SortKey[] _keys;

        /// <summary>
        /// Registers a mod section. Registering an existing name updates its description, draw callback
        /// and priority in place and keeps <see cref="ModUIEntry.IsExpanded"/> and <see cref="ModUIEntry.IsEnabled"/>.
        /// </summary>
        /// <param name="modName">Unique mod name; must not be null or empty.</param>
        /// <param name="description">Short description of the mod.</param>
        /// <param name="draw">Callback that draws the mod's controls; must not be null.</param>
        /// <param name="priority">Sort order; lower values are listed first.</param>
        public void RegisterMod(string modName, string description, Action draw, int priority = 100)
        {
            if (string.IsNullOrEmpty(modName))
            {
                throw new ArgumentException("Mod name must not be null or empty.", nameof(modName));
            }

            if (draw == null)
            {
                throw new ArgumentNullException(nameof(draw));
            }

            if (!_entries.TryGetValue(modName, out var entry))
            {
                entry = new ModUIEntry { ModName = modName };
                _entries.Add(modName, entry);
            }

            entry.Description = description;
            entry.Draw = draw;
            entry.Priority = priority;
            _sorted = null;
        }

        /// <summary>Removes a mod section.</summary>
        /// <param name="modName">The mod name.</param>
        /// <returns><c>true</c> if it was registered; otherwise <c>false</c>.</returns>
        public bool UnregisterMod(string modName)
        {
            if (modName == null || !_entries.Remove(modName))
            {
                return false;
            }

            _sorted = null;
            return true;
        }

        /// <summary>
        /// Gets all sections sorted by priority ascending, then by name (ordinal). The order follows the entries' current
        /// <see cref="ModUIEntry.Priority"/> and <see cref="ModUIEntry.ModName"/>, even when they were changed after registration.
        /// </summary>
        /// <returns>A snapshot list; later registry changes do not alter a list already returned.</returns>
        public IReadOnlyList<ModUIEntry> GetAllMods()
        {
            if (_sorted == null || KeysChanged())
            {
                var list = new List<ModUIEntry>(_entries.Values);
                list.Sort(Compare);
                var keys = new SortKey[list.Count];
                for (int i = 0; i < list.Count; i++)
                {
                    keys[i] = new SortKey(list[i]);
                }

                _keys = keys;
                _sorted = list;
            }

            return _sorted;
        }

        /// <summary>Looks up a section by mod name.</summary>
        /// <param name="modName">The mod name.</param>
        /// <param name="entry">The entry, or <c>null</c> if not registered.</param>
        /// <returns><c>true</c> if found.</returns>
        public bool TryGetMod(string modName, out ModUIEntry entry)
        {
            if (modName == null)
            {
                entry = null;
                return false;
            }

            return _entries.TryGetValue(modName, out entry);
        }

        /// <summary>Removes every section.</summary>
        public void Clear()
        {
            _entries.Clear();
            _sorted = null;
        }

        private bool KeysChanged()
        {
            for (int i = 0; i < _sorted.Count; i++)
            {
                if (!_keys[i].Matches(_sorted[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static int Compare(ModUIEntry a, ModUIEntry b)
        {
            int byPriority = a.Priority.CompareTo(b.Priority);
            return byPriority != 0 ? byPriority : string.CompareOrdinal(a.ModName, b.ModName);
        }

        private struct SortKey
        {
            private readonly int _priority;
            private readonly string _name;

            public SortKey(ModUIEntry entry)
            {
                _priority = entry.Priority;
                _name = entry.ModName;
            }

            public bool Matches(ModUIEntry entry)
            {
                return _priority == entry.Priority && string.Equals(_name, entry.ModName, StringComparison.Ordinal);
            }
        }
    }
}
