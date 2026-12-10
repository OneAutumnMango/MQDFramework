using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using MQDFramework.Config;
using MQDFramework.Logging;
using Xunit;

namespace MQDFramework.Tests.Config
{
    /// <summary>Runs <see cref="ConfigBinder"/> against a real BepInEx <see cref="ConfigFile"/> on a temp path (no Unity needed).</summary>
    public sealed class ConfigBinderTests : IDisposable
    {
        private readonly string _dir;
        private readonly string _path;

        public ConfigBinderTests()
        {
            _dir = Path.Combine(Path.GetTempPath(), "mqd-configbinder-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _path = Path.Combine(_dir, "test.cfg");
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(_dir, true);
            }
            catch (IOException)
            {
            }
        }

        [Fact]
        public void Bind_NewFile_ReturnsDefaults()
        {
            var s = ConfigBinder.Bind(new ConfigFile(_path, true));
            var d = new FrameworkSettings();

            Assert.Equal(d.ToggleKey, s.ToggleKey);
            Assert.Equal(d.WindowX, s.WindowX);
            Assert.Equal(d.WindowY, s.WindowY);
            Assert.Equal(d.WindowWidth, s.WindowWidth);
            Assert.Equal(d.MaxWindowHeight, s.MaxWindowHeight);
            Assert.Equal(d.LogBufferSize, s.LogBufferSize);
            Assert.Equal(d.MinLogLevel, s.MinLogLevel);
            Assert.Equal(d.EnableSelfTest, s.EnableSelfTest);
            Assert.Equal(d.WindowX, ConfigBinder.WindowXEntry.Value);
            Assert.Equal(d.WindowY, ConfigBinder.WindowYEntry.Value);
        }

        [Fact]
        public void Bind_ExistingValues_AreRead()
        {
            File.WriteAllText(
                _path,
                "[Overlay]\nToggleKey = F9\nWindowX = 33\nWindowY = 44\nWindowWidth = 640\nMaxWindowHeight = 700\n\n" +
                "[Logging]\nLogBufferSize = 50\nMinLogLevel = Error\n\n[Debug]\nEnableSelfTest = true\n");

            var s = ConfigBinder.Bind(new ConfigFile(_path, true));

            Assert.Equal("F9", s.ToggleKey);
            Assert.Equal(33f, s.WindowX);
            Assert.Equal(44f, s.WindowY);
            Assert.Equal(640f, s.WindowWidth);
            Assert.Equal(700f, s.MaxWindowHeight);
            Assert.Equal(50, s.LogBufferSize);
            Assert.Equal(LogLevel.Error, s.MinLogLevel);
            Assert.True(s.EnableSelfTest);
            Assert.Equal(33f, ConfigBinder.WindowXEntry.Value);
            Assert.Equal(44f, ConfigBinder.WindowYEntry.Value);
        }

        [Fact]
        public void Bind_StyleDefaults()
        {
            var s = ConfigBinder.Bind(new ConfigFile(_path, true));

            Assert.Equal(0, s.FontSize);
            Assert.Equal("#FFD740", s.AccentColor);
            Assert.Equal("#FFD740", ConfigBinder.RawAccentColor);
        }

        [Fact]
        public void Bind_StyleValues_AreRead()
        {
            File.WriteAllText(_path, "[Style]\nFontSize = 20\nAccentColor = #00ff80\n");

            var s = ConfigBinder.Bind(new ConfigFile(_path, true));

            Assert.Equal(20, s.FontSize);
            Assert.Equal("#00ff80", s.AccentColor);
        }

        [Fact]
        public void Bind_InvalidAccentColor_NormalizedToDefault()
        {
            File.WriteAllText(_path, "[Style]\nFontSize = 99\nAccentColor = not-a-colour\n");

            var s = ConfigBinder.Bind(new ConfigFile(_path, true));

            Assert.Equal("#FFD740", s.AccentColor);
            Assert.Equal("not-a-colour", ConfigBinder.RawAccentColor);
            Assert.Equal(32, s.FontSize);
        }

        [Fact]
        public void Bind_ResizeEntries_AreExposedAndWritable()
        {
            var file = new ConfigFile(_path, true);
            var s = ConfigBinder.Bind(file);

            Assert.Equal(s.WindowWidth, ConfigBinder.WindowWidthEntry.Value);
            Assert.Equal(s.MaxWindowHeight, ConfigBinder.MaxWindowHeightEntry.Value);

            ConfigBinder.WindowWidthEntry.Value = 640f;
            ConfigBinder.MaxWindowHeightEntry.Value = 480f;
            file.Save();

            var reread = ConfigBinder.Bind(new ConfigFile(_path, true));
            Assert.Equal(640f, reread.WindowWidth);
            Assert.Equal(480f, reread.MaxWindowHeight);
        }

        [Fact]
        public void Bind_BelowMinimumWidth_IsNormalizedTo200()
        {
            File.WriteAllText(_path, "[Overlay]\nWindowWidth = 50\nMaxWindowHeight = 10\n");

            var s = ConfigBinder.Bind(new ConfigFile(_path, true));

            Assert.Equal(200f, s.WindowWidth);
            Assert.Equal(200f, s.MaxWindowHeight);
        }

        [Fact]
        public void Bind_WritesDocumentedKeys()
        {
            var file = new ConfigFile(_path, true);
            ConfigBinder.Bind(file);
            file.Save();

            var lines = File.ReadAllLines(_path);
            var keys = typeof(FrameworkSettings).GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => f.Name).ToList();

            foreach (var header in new[] { "[Overlay]", "[Logging]", "[Debug]", "[Style]" })
            {
                Assert.Contains(header, lines);
            }

            Assert.NotEmpty(keys);
            foreach (var key in keys)
            {
                Assert.True(lines.Any(l => l.StartsWith(key + " = ", StringComparison.Ordinal)), "Saved config has no entry for " + key);
            }
        }
    }
}
