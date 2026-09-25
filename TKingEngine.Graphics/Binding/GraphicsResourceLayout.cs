using System.Collections;
using System.Collections.ObjectModel;

namespace TKingEngine.Graphics.Binding
{
    /// <summary>
    ///     Represents a backend-neutral GPU resource layout definition.
    /// </summary>
    internal sealed class GraphicsResourceLayout : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IReadOnlySet<string> Slots { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsResourceLayout(IEnumerable<string> slots)
        {
            ArgumentNullException.ThrowIfNull(slots);

            Slots = new ReadOnlySet<string>(new HashSet<string>(slots, StringComparer.Ordinal));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LAYOUT LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        { }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER TYPES
        // ════════════════════════════════════════════════════════════════════════════════
        private sealed class ReadOnlySet<T>(HashSet<T> values) : IReadOnlySet<T> where T : notnull
        {
            public int  Count => values.Count;

            public bool Contains(T item) => values.Contains(item);

            public IEnumerator<T> GetEnumerator()  => values.GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public bool IsProperSubsetOf(IEnumerable<T> other)   => values.IsProperSubsetOf(other);
            public bool IsProperSupersetOf(IEnumerable<T> other) => values.IsProperSupersetOf(other);

            public bool IsSubsetOf(IEnumerable<T> other)   => values.IsSubsetOf(other);
            public bool IsSupersetOf(IEnumerable<T> other) => values.IsSupersetOf(other);

            public bool Overlaps(IEnumerable<T> other)  => values.Overlaps(other);
            public bool SetEquals(IEnumerable<T> other) => values.SetEquals(other);
        }
    }
}
