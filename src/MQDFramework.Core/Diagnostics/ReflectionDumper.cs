using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace MQDFramework.Diagnostics
{
    /// <summary>Limits and filters applied by <see cref="ReflectionDumper"/>.</summary>
    public sealed class ReflectionDumpOptions
    {
        /// <summary>
        /// How many levels of members are expanded; the target is level 0, so an object nested at this level or
        /// deeper is printed as its type name only. Defaults to 2. Values above an internal limit of 64 are clamped.
        /// </summary>
        public int MaxDepth = 2;

        /// <summary>Longest string or text value printed before it is cut and suffixed with <c>...</c>. Defaults to 200.</summary>
        public int MaxValueLength = 200;

        /// <summary>Number of collection items printed before a <c>(N more)</c> line. Defaults to 20.</summary>
        public int MaxCollectionItems = 20;

        /// <summary>Whether non-public fields and properties are included. Defaults to <c>true</c>.</summary>
        public bool IncludeNonPublic = true;
    }

    /// <summary>
    /// Dumps the instance fields and properties of an object as indented text for diagnostics. The first line is
    /// the type name, then one <c>Name = value</c> line per member, indented two spaces per nesting level; lines are
    /// separated by <c>\n</c>. The dump is bounded by <see cref="ReflectionDumpOptions"/> plus a hard cap on
    /// depth (64) and total lines (10000). Cycles print <c>&lt;cycle&gt;</c>, throwing getters print
    /// <c>&lt;throws ExceptionType&gt;</c>, and a failure that cannot be absorbed per member (such as a type that fails to
    /// load) yields the single line <c>(dump failed: ExceptionType: message)</c>. Only instance members are read (no statics, no indexers) and the only
    /// code invoked on the target is property getters, <c>ToString</c> of value types that override it, and
    /// enumeration of collections (<see cref="IEnumerable"/>) to list their first items.
    /// </summary>
    public static class ReflectionDumper
    {
        private const int HardMaxDepth = 64;
        private const int MaxLines = 10000;
        private const int MaxMoreCount = 10000;

        /// <summary>Dumps <paramref name="target"/>.</summary>
        /// <param name="target">Object to dump; <c>null</c> yields the text <c>null</c>.</param>
        /// <param name="options">Limits; <c>null</c> uses the defaults.</param>
        /// <returns>
        /// The dump text, without a trailing newline. Never throws: if inspecting the target fails in a way the
        /// dump cannot absorb, the single line <c>(dump failed: ExceptionType: message)</c> is returned instead.
        /// </returns>
        public static string Dump(object target, ReflectionDumpOptions options = null)
        {
            var session = new Session(options ?? new ReflectionDumpOptions());
            try
            {
                return session.Run(target);
            }
            catch (Exception ex)
            {
                return session.FailureLine(ex);
            }
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public new bool Equals(object x, object y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(object obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }

        private sealed class Session
        {
            private readonly List<string> _lines = new List<string>();
            private readonly HashSet<object> _path = new HashSet<object>(new ReferenceComparer());
            private readonly int _maxDepth;
            private readonly int _maxValueLength;
            private readonly int _maxItems;
            private readonly bool _nonPublic;
            private bool _truncated;

            public Session(ReflectionDumpOptions o)
            {
                _maxDepth = Math.Min(Math.Max(o.MaxDepth, 0), HardMaxDepth);
                _maxValueLength = Math.Max(o.MaxValueLength, 0);
                _maxItems = Math.Max(o.MaxCollectionItems, 0);
                _nonPublic = o.IncludeNonPublic;
            }

            /// <summary>One line naming the exception; reading its message is guarded and the text is escaped and length-limited.</summary>
            public string FailureLine(Exception ex)
            {
                try
                {
                    ex = Unwrap(ex);
                    string message;
                    try
                    {
                        message = ex.Message ?? string.Empty;
                    }
                    catch (Exception)
                    {
                        message = "<message unavailable>";
                    }

                    return "(dump failed: " + ex.GetType().Name + ": " + Limit(message) + ")";
                }
                catch (Exception)
                {
                    return "(dump failed)";
                }
            }

            public string Run(object target)
            {
                if (target == null)
                {
                    return "null";
                }

                if (TryLeaf(target, out string leaf))
                {
                    return leaf;
                }

                Emit(0, null, target);
                if (_truncated)
                {
                    _lines.Add("... (output truncated)");
                }

                return string.Join("\n", _lines);
            }

            private void Line(int depth, string text)
            {
                if (_lines.Count >= MaxLines)
                {
                    _truncated = true;
                    return;
                }

                _lines.Add(new string(' ', depth * 2) + text);
            }

            /// <summary>Writes one value at <paramref name="depth"/>; a null label means the root (type name only).</summary>
            private void Emit(int depth, string label, object value)
            {
                if (_truncated)
                {
                    return;
                }

                string prefix = label == null ? string.Empty : label + " = ";
                if (value == null)
                {
                    Line(depth, prefix + "null");
                    return;
                }

                if (TryLeaf(value, out string leaf))
                {
                    Line(depth, prefix + leaf);
                    return;
                }

                Type type = value.GetType();
                bool isReference = !type.IsValueType;
                if (isReference && _path.Contains(value))
                {
                    Line(depth, prefix + "<cycle>");
                    return;
                }

                Line(depth, prefix + TypeName(type));
                if (depth >= _maxDepth)
                {
                    return;
                }

                if (isReference)
                {
                    _path.Add(value);
                }

                try
                {
                    if (value is IEnumerable sequence)
                    {
                        EmitItems(depth, sequence);
                    }
                    else
                    {
                        EmitMembers(depth, value, type);
                    }
                }
                finally
                {
                    if (isReference)
                    {
                        _path.Remove(value);
                    }
                }
            }

            private void EmitMembers(int depth, object target, Type type)
            {
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
                if (_nonPublic)
                {
                    flags |= BindingFlags.NonPublic;
                }

                var propertyNames = new HashSet<string>();
                for (Type t = type; t != null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
                {
                    foreach (FieldInfo field in t.GetFields(flags))
                    {
                        if (_truncated)
                        {
                            return;
                        }

                        if (field.Name.IndexOf('<') >= 0)
                        {
                            continue; // compiler-generated backing field; the property is listed instead
                        }

                        FieldInfo f = field;
                        EmitMember(depth, f.Name, () => f.GetValue(target));
                    }

                    foreach (PropertyInfo property in t.GetProperties(flags))
                    {
                        if (_truncated)
                        {
                            return;
                        }

                        if (property.GetIndexParameters().Length > 0 || !property.CanRead)
                        {
                            continue;
                        }

                        if (property.GetGetMethod(_nonPublic) == null || !propertyNames.Add(property.Name))
                        {
                            continue;
                        }

                        PropertyInfo p = property;
                        EmitMember(depth, p.Name, () => p.GetValue(target, null));
                    }
                }
            }

            private void EmitMember(int depth, string name, Func<object> read)
            {
                object value;
                try
                {
                    value = read();
                }
                catch (Exception ex)
                {
                    Line(depth + 1, name + " = <throws " + TypeName(Unwrap(ex).GetType()) + ">");
                    return;
                }

                Emit(depth + 1, name, value);
            }

            private void EmitItems(int depth, IEnumerable sequence)
            {
                int itemDepth = depth + 1;
                try
                {
                    var dictionary = sequence as IDictionary;
                    IEnumerator enumerator = dictionary != null ? dictionary.GetEnumerator() : sequence.GetEnumerator();
                    try
                    {
                        int shown = 0;
                        while (shown < _maxItems && !_truncated && enumerator.MoveNext())
                        {
                            object current = enumerator.Current;
                            if (current is DictionaryEntry entry)
                            {
                                Emit(itemDepth, "[" + KeyText(entry.Key) + "]", entry.Value);
                            }
                            else
                            {
                                Emit(itemDepth, "[" + shown.ToString(CultureInfo.InvariantCulture) + "]", current);
                            }

                            shown++;
                        }

                        if (shown >= _maxItems && !_truncated)
                        {
                            EmitMore(itemDepth, sequence, enumerator, shown);
                        }
                    }
                    finally
                    {
                        (enumerator as IDisposable)?.Dispose();
                    }
                }
                catch (Exception ex)
                {
                    Line(itemDepth, "<throws " + TypeName(Unwrap(ex).GetType()) + ">");
                }
            }

            private void EmitMore(int itemDepth, IEnumerable sequence, IEnumerator enumerator, int shown)
            {
                if (sequence is ICollection collection)
                {
                    int more = collection.Count - shown;
                    if (more > 0)
                    {
                        Line(itemDepth, "(" + more.ToString(CultureInfo.InvariantCulture) + " more)");
                    }

                    return;
                }

                int counted = 0;
                while (counted <= MaxMoreCount && enumerator.MoveNext())
                {
                    counted++;
                }

                if (counted > MaxMoreCount)
                {
                    Line(itemDepth, "(" + MaxMoreCount.ToString(CultureInfo.InvariantCulture) + "+ more)");
                }
                else if (counted > 0)
                {
                    Line(itemDepth, "(" + counted.ToString(CultureInfo.InvariantCulture) + " more)");
                }
            }

            private string KeyText(object key)
            {
                if (key == null)
                {
                    return "null";
                }

                return TryLeaf(key, out string text) ? text : TypeName(key.GetType());
            }

            /// <summary>Formats values that are printed inline rather than expanded.</summary>
            private bool TryLeaf(object value, out string text)
            {
                Type type = value.GetType();
                text = null;
                if (value is string s)
                {
                    text = Limit(s);
                    return true;
                }

                if (type.IsPrimitive || type.IsEnum || value is decimal || value is DateTime || value is DateTimeOffset
                    || value is TimeSpan || value is Guid)
                {
                    text = Safe(value);
                    return true;
                }

                if (value is Type t)
                {
                    text = Limit(t.ToString());
                    return true;
                }

                if (value is Delegate || value is MemberInfo || value is Assembly || value is Module)
                {
                    text = TypeName(type);
                    return true;
                }

                if (type.IsValueType)
                {
                    MethodInfo toString = type.GetMethod("ToString", Type.EmptyTypes);
                    if (toString != null && toString.DeclaringType != typeof(ValueType))
                    {
                        text = Safe(value);
                        return true;
                    }
                }

                return false;
            }

            private string Safe(object value)
            {
                try
                {
                    var formattable = value as IFormattable;
                    string result = formattable != null ? formattable.ToString(null, CultureInfo.InvariantCulture) : value.ToString();
                    return Limit(result ?? string.Empty);
                }
                catch (Exception ex)
                {
                    return "<ToString throws " + TypeName(Unwrap(ex).GetType()) + ">";
                }
            }

            private string Limit(string s)
            {
                bool cut = s.Length > _maxValueLength;
                string kept = cut ? s.Substring(0, _maxValueLength) : s;
                var sb = new StringBuilder(kept.Length + 3);
                foreach (char c in kept)
                {
                    if (c == '\r')
                    {
                        sb.Append("\\r");
                    }
                    else if (c == '\n')
                    {
                        sb.Append("\\n");
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }

                if (cut)
                {
                    sb.Append("...");
                }

                return sb.ToString();
            }

            private static Exception Unwrap(Exception ex)
            {
                while (ex is TargetInvocationException && ex.InnerException != null)
                {
                    ex = ex.InnerException;
                }

                return ex;
            }

            private static string TypeName(Type type)
            {
                if (type.IsArray)
                {
                    return TypeName(type.GetElementType()) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
                }

                if (!type.IsGenericType)
                {
                    return type.Name;
                }

                string name = type.Name;
                int tick = name.IndexOf('`');
                if (tick >= 0)
                {
                    name = name.Substring(0, tick);
                }

                return name + "<" + string.Join(", ", type.GetGenericArguments().Select(TypeName)) + ">";
            }
        }
    }
}
