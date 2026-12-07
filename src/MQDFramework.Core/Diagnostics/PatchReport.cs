using System.Collections.Generic;

namespace MQDFramework.Diagnostics
{
    /// <summary>The outcome of applying one patch.</summary>
    public sealed class PatchResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="name">Name of the patch.</param>
        /// <param name="applied">Whether the patch was applied successfully.</param>
        /// <param name="error">Failure description, or <c>null</c> on success.</param>
        public PatchResult(string name, bool applied, string error = null)
        {
            Name = name;
            Applied = applied;
            Error = error;
        }

        /// <summary>Name of the patch.</summary>
        public string Name { get; }

        /// <summary>Whether the patch was applied successfully.</summary>
        public bool Applied { get; }

        /// <summary>Failure description, or <c>null</c> on success.</summary>
        public string Error { get; }
    }

    /// <summary>Collects <see cref="PatchResult"/> items for a patching run. Thread-safe.</summary>
    public sealed class PatchReport
    {
        private readonly object _lock = new object();
        private readonly List<PatchResult> _results = new List<PatchResult>();

        /// <summary>A snapshot of the recorded results, in the order they were added.</summary>
        public IReadOnlyList<PatchResult> Results
        {
            get
            {
                lock (_lock)
                {
                    return _results.ToArray();
                }
            }
        }

        /// <summary>Number of results where <see cref="PatchResult.Applied"/> is <c>true</c>.</summary>
        public int AppliedCount
        {
            get { return Count(true); }
        }

        /// <summary>Number of results where <see cref="PatchResult.Applied"/> is <c>false</c>.</summary>
        public int FailedCount
        {
            get { return Count(false); }
        }

        /// <summary>Records a result.</summary>
        /// <param name="r">The result to add; <c>null</c> is ignored.</param>
        public void Add(PatchResult r)
        {
            if (r == null)
            {
                return;
            }

            lock (_lock)
            {
                _results.Add(r);
            }
        }

        private int Count(bool applied)
        {
            lock (_lock)
            {
                var n = 0;
                foreach (var r in _results)
                {
                    if (r.Applied == applied)
                    {
                        n++;
                    }
                }

                return n;
            }
        }
    }
}
