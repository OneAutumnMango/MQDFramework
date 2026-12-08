using System;
using System.Collections.Generic;
using System.Linq;

namespace MQDFramework.Diagnostics
{
    /// <summary>Identifying details of one loaded plugin, as shown by <see cref="PluginListFormatter"/>.</summary>
    public sealed class PluginSummary
    {
        /// <summary>Creates a summary. A null argument is treated as an empty string.</summary>
        /// <param name="name">The plugin's display name.</param>
        /// <param name="version">The plugin's version text.</param>
        /// <param name="guid">The plugin's unique identifier.</param>
        public PluginSummary(string name, string version, string guid)
        {
            Name = name ?? string.Empty;
            Version = version ?? string.Empty;
            Guid = guid ?? string.Empty;
        }

        /// <summary>The plugin's display name; never null.</summary>
        public string Name { get; }

        /// <summary>The plugin's version text; never null.</summary>
        public string Version { get; }

        /// <summary>The plugin's unique identifier; never null.</summary>
        public string Guid { get; }
    }

    /// <summary>Formats a list of loaded plugins as sorted, human-readable lines for a startup log or report.</summary>
    public static class PluginListFormatter
    {
        /// <summary>
        /// Formats one line per plugin: <c>Name vVersion (guid)</c>. A plugin with an empty name is shown under its
        /// guid; an empty version omits the <c>v</c> part and an empty guid omits the parenthesised part.
        /// Lines are ordered by name ignoring case, then by guid ordinally; null entries are skipped.
        /// </summary>
        /// <param name="plugins">The plugins to format; may be null.</param>
        /// <returns>The formatted lines; empty when there are no plugins.</returns>
        public static IReadOnlyList<string> Format(IEnumerable<PluginSummary> plugins)
        {
            if (plugins == null)
            {
                return new string[0];
            }

            return plugins
                .Where(p => p != null)
                .OrderBy(EffectiveName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(p => p.Guid, StringComparer.Ordinal)
                .Select(FormatLine)
                .ToList();
        }

        private static string EffectiveName(PluginSummary p)
        {
            return p.Name.Length > 0 ? p.Name : p.Guid;
        }

        private static string FormatLine(PluginSummary p)
        {
            var line = EffectiveName(p);
            if (p.Version.Length > 0)
            {
                line += " v" + p.Version;
            }

            if (p.Guid.Length > 0)
            {
                line += " (" + p.Guid + ")";
            }

            return line;
        }
    }
}
