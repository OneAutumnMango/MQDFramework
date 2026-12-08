using System;
using MQDFramework.Modding;
using UnityEngine;

namespace MQDFramework.Helpers
{
    /// <summary>Access to the running game build and a warn-only check of what a mod expects.</summary>
    public static class GameVersion
    {
        private static GameVersionChecker _checker;

        /// <summary>Gets the running game's build version (<c>Application.version</c>), or <c>null</c> when it cannot be read.</summary>
        public static string Current
        {
            get
            {
                try
                {
                    return Application.version;
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        /// <summary>Gets the Unity engine version (<c>Application.unityVersion</c>), or <c>null</c> when it cannot be read.</summary>
        public static string Unity
        {
            get
            {
                try
                {
                    return Application.unityVersion;
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// Compares the build a mod expects with the running one and logs one warning per mod and expected build on a
        /// mismatch or unknown build. It only reports and never blocks a mod, and it never throws.
        /// </summary>
        /// <param name="modName">The mod's name, used in the warning.</param>
        /// <param name="expected">The game build the mod was made for; must not be null or empty.</param>
        /// <returns>The comparison result; <see cref="GameVersionResult.Unknown"/> when it could not be determined, including on invalid input.</returns>
        public static GameVersionResult Check(string modName, string expected)
        {
            try
            {
                var checker = _checker;
                if (checker == null)
                {
                    if (FrameworkPlugin.Log == null)
                    {
                        return GameVersionResult.Unknown;
                    }

                    checker = new GameVersionChecker(new BepInExLogAdapter(FrameworkPlugin.Log), Current);
                    _checker = checker;
                }

                return checker.Check(modName, expected);
            }
            catch (Exception ex)
            {
                try
                {
                    FrameworkPlugin.Log?.LogError($"Game version check for '{modName}' failed: {ex}");
                }
                catch (Exception)
                {
                    // Logging must never make the check throw.
                }

                return GameVersionResult.Unknown;
            }
        }
    }
}
