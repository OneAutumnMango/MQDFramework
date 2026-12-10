using System;
using System.Collections.Generic;

namespace MQDFramework.Content
{
    /// <summary>Outcome of <see cref="ContentRegistry.Register"/>.</summary>
    public enum ContentRegistration
    {
        /// <summary>The id was free; a new entry was created.</summary>
        Registered,

        /// <summary>The same owner already registered the id at the same generation; nothing changed.</summary>
        AlreadyRegistered,

        /// <summary>The same owner held the id at a lower generation; the entry now belongs to the new, higher generation.</summary>
        Replaced,

        /// <summary>A different owner already holds the id; nothing changed.</summary>
        OwnedByOther,

        /// <summary>The same owner already holds the id at a newer (higher) generation; nothing changed.</summary>
        HeldByNewerGeneration,
    }

    /// <summary>
    /// Tracks which mod registered which content id, so mods cannot clash on ids and a reload can clean up exactly what a mod added.
    /// An id is an opaque, case-sensitive string compared ordinally; the recommended convention is <c>kind:name</c>, for example <c>weapon:sword</c>.
    /// Not thread-safe: use from the main thread only, like <see cref="Modding.ModManager"/>.
    /// </summary>
    public sealed class ContentRegistry
    {
        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);

        /// <summary>Number of registered content ids.</summary>
        public int Count => _entries.Count;

        /// <summary>Registers a content id for an owner.</summary>
        /// <remarks>
        /// The same owner registering the same id again at the same generation changes nothing; at a higher generation it takes the
        /// entry over; at a lower generation it is refused, so a stale older build cannot take an entry back from a newer one.
        /// Another owner never takes an id over.
        /// </remarks>
        /// <param name="contentId">The content id. Must not be null or empty.</param>
        /// <param name="ownerGuid">The owning mod's GUID. Must not be null or empty.</param>
        /// <param name="generation">
        /// Reload generation of the owner. A re-registration by the same owner at a higher generation takes the entry over
        /// (<see cref="ContentRegistration.Replaced"/>), so cleanup of the old generation cannot remove it; one at a lower
        /// generation is refused (<see cref="ContentRegistration.HeldByNewerGeneration"/>).
        /// </param>
        /// <returns>What happened; see <see cref="ContentRegistration"/>.</returns>
        /// <exception cref="ArgumentException"><paramref name="contentId"/> or <paramref name="ownerGuid"/> is null or empty.</exception>
        public ContentRegistration Register(string contentId, string ownerGuid, int generation = 0)
        {
            if (string.IsNullOrEmpty(contentId))
            {
                throw new ArgumentException("Content id must not be null or empty.", nameof(contentId));
            }

            if (string.IsNullOrEmpty(ownerGuid))
            {
                throw new ArgumentException("Owner GUID must not be null or empty.", nameof(ownerGuid));
            }

            if (!_entries.TryGetValue(contentId, out var entry))
            {
                _entries[contentId] = new Entry(ownerGuid, generation);
                return ContentRegistration.Registered;
            }

            if (!string.Equals(entry.Owner, ownerGuid, StringComparison.Ordinal))
            {
                return ContentRegistration.OwnedByOther;
            }

            if (entry.Generation == generation)
            {
                return ContentRegistration.AlreadyRegistered;
            }

            if (generation < entry.Generation)
            {
                return ContentRegistration.HeldByNewerGeneration;
            }

            entry.Generation = generation;
            return ContentRegistration.Replaced;
        }

        /// <summary>Finds the owner of a content id.</summary>
        /// <param name="contentId">The content id. Null or empty returns false.</param>
        /// <param name="ownerGuid">The owner's GUID, or null when the id is not registered.</param>
        /// <returns>True when the id is registered.</returns>
        public bool TryGetOwner(string contentId, out string ownerGuid)
        {
            if (!string.IsNullOrEmpty(contentId) && _entries.TryGetValue(contentId, out var entry))
            {
                ownerGuid = entry.Owner;
                return true;
            }

            ownerGuid = null;
            return false;
        }

        /// <summary>Lists the content ids an owner holds.</summary>
        /// <param name="ownerGuid">The owner's GUID.</param>
        /// <returns>A new list sorted by ordinal comparison; empty (never null) for an unknown or null owner.</returns>
        public IReadOnlyList<string> GetContent(string ownerGuid)
        {
            var ids = new List<string>();
            if (!string.IsNullOrEmpty(ownerGuid))
            {
                foreach (var pair in _entries)
                {
                    if (string.Equals(pair.Value.Owner, ownerGuid, StringComparison.Ordinal))
                    {
                        ids.Add(pair.Key);
                    }
                }
            }

            ids.Sort(string.CompareOrdinal);
            return ids;
        }

        /// <summary>Removes one content id, only when the owner and generation both match.</summary>
        /// <param name="contentId">The content id.</param>
        /// <param name="ownerGuid">The owner's GUID.</param>
        /// <param name="generation">The generation the owner registered the id at.</param>
        /// <returns>True when the entry was removed.</returns>
        public bool Unregister(string contentId, string ownerGuid, int generation = 0)
        {
            if (string.IsNullOrEmpty(contentId)
                || !_entries.TryGetValue(contentId, out var entry)
                || !string.Equals(entry.Owner, ownerGuid, StringComparison.Ordinal)
                || entry.Generation != generation)
            {
                return false;
            }

            _entries.Remove(contentId);
            return true;
        }

        /// <summary>Removes every content id an owner holds, whatever its generation.</summary>
        /// <param name="ownerGuid">The owner's GUID.</param>
        /// <returns>The number of entries removed.</returns>
        public int RemoveOwner(string ownerGuid)
        {
            return RemoveWhere(ownerGuid, null);
        }

        /// <summary>Removes the content ids an owner registered at one generation, leaving entries a newer generation took over.</summary>
        /// <param name="ownerGuid">The owner's GUID.</param>
        /// <param name="generation">The generation to clean up.</param>
        /// <returns>The number of entries removed.</returns>
        public int RemoveGeneration(string ownerGuid, int generation)
        {
            return RemoveWhere(ownerGuid, generation);
        }

        /// <summary>Removes every entry.</summary>
        public void Clear()
        {
            _entries.Clear();
        }

        private int RemoveWhere(string ownerGuid, int? generation)
        {
            if (string.IsNullOrEmpty(ownerGuid))
            {
                return 0;
            }

            var doomed = new List<string>();
            foreach (var pair in _entries)
            {
                if (string.Equals(pair.Value.Owner, ownerGuid, StringComparison.Ordinal)
                    && (!generation.HasValue || pair.Value.Generation == generation.Value))
                {
                    doomed.Add(pair.Key);
                }
            }

            foreach (var id in doomed)
            {
                _entries.Remove(id);
            }

            return doomed.Count;
        }

        private sealed class Entry
        {
            public Entry(string owner, int generation)
            {
                Owner = owner;
                Generation = generation;
            }

            public string Owner { get; }

            public int Generation { get; set; }
        }
    }
}
