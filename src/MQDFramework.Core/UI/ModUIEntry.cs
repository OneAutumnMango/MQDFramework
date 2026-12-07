using System;

namespace MQDFramework.UI
{
    /// <summary>A mod's section in the framework overlay window.</summary>
    public sealed class ModUIEntry
    {
        /// <summary>Unique display name of the mod; the registry key.</summary>
        public string ModName { get; set; }

        /// <summary>Short description shown under the mod's header.</summary>
        public string Description { get; set; }

        /// <summary>Callback that draws the mod's controls while the section is expanded.</summary>
        public Action Draw { get; set; }

        /// <summary>Whether the section is currently expanded in the overlay.</summary>
        public bool IsExpanded { get; set; }

        /// <summary>Sort order in the overlay; lower values are listed first.</summary>
        public int Priority { get; set; } = 100;

        /// <summary>Whether the section is drawn at all; preserved across re-registration.</summary>
        public bool IsEnabled { get; set; } = true;
    }
}
