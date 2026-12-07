using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using MQDFramework.Config;
using Xunit;

namespace MQDFramework.Tests.Docs
{
    /// <summary>Keeps the table in docfx/articles/configuration.md in step with <see cref="FrameworkSettings"/>.</summary>
    public class ConfigurationDocsTests
    {
        private static readonly string[] ArticleParts = { "docfx", "articles", "configuration.md" };

        [Fact]
        public void Every_FrameworkSettings_member_has_a_row()
        {
            var rows = ReadRows();
            var missing = SettingMembers().Select(m => m.Name).Where(name => !rows.ContainsKey(name)).ToList();

            Assert.True(missing.Count == 0, "configuration.md has no table row for: " + string.Join(", ", missing));
        }

        [Fact]
        public void Documented_default_matches_FrameworkSettings_default()
        {
            var rows = ReadRows();
            var defaults = new FrameworkSettings();
            var mismatches = new List<string>();

            foreach (var member in SettingMembers())
            {
                List<string> cells;
                if (!rows.TryGetValue(member.Name, out cells) || cells.Count < 2)
                {
                    mismatches.Add(member.Name + ": no row with a default cell");
                    continue;
                }

                var expected = "`" + Format(member.Read(defaults)) + "`";
                if (cells[1] != expected)
                {
                    mismatches.Add(member.Name + ": documented " + cells[1] + " but the default is " + expected);
                }
            }

            Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
        }

        private static string Format(object value)
        {
            var formattable = value as IFormattable;
            if (formattable != null)
            {
                return formattable.ToString(null, CultureInfo.InvariantCulture);
            }

            if (value is bool)
            {
                return (bool)value ? "true" : "false";
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static List<SettingMember> SettingMembers()
        {
            var result = new List<SettingMember>();
            foreach (var field in typeof(FrameworkSettings).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var f = field;
                result.Add(new SettingMember(f.Name, instance => f.GetValue(instance)));
            }

            foreach (var property in typeof(FrameworkSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var p = property;
                if (p.CanRead && p.GetIndexParameters().Length == 0)
                {
                    result.Add(new SettingMember(p.Name, instance => p.GetValue(instance, null)));
                }
            }

            return result;
        }

        /// <summary>Maps each documented setting name to the trimmed cells of its table row (the name cell is first, then the default).</summary>
        private static Dictionary<string, List<string>> ReadRows()
        {
            var path = Path.Combine(FindRepoRoot(), Path.Combine(ArticleParts));
            Assert.True(File.Exists(path), "Missing " + path);

            var rows = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var line in File.ReadAllLines(path))
            {
                var trimmed = line.Trim();
                if (!trimmed.StartsWith("| `", StringComparison.Ordinal))
                {
                    continue;
                }

                var cells = trimmed.Trim('|').Split('|').Select(c => c.Trim()).ToList();
                var name = cells[0];
                if (name.Length > 2 && name[0] == '`' && name[name.Length - 1] == '`')
                {
                    rows[name.Substring(1, name.Length - 2)] = cells;
                }
            }

            return rows;
        }

        private static string FindRepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "MQDFramework.sln")))
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }

            throw new InvalidOperationException("MQDFramework.sln not found above " + AppContext.BaseDirectory);
        }

        private sealed class SettingMember
        {
            private readonly Func<object, object> _read;

            public SettingMember(string name, Func<object, object> read)
            {
                Name = name;
                _read = read;
            }

            public string Name { get; }

            public object Read(object instance)
            {
                return _read(instance);
            }
        }
    }
}
