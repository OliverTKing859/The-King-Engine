using System.Collections.ObjectModel;

namespace TKingEngine.Internal.Shader.Reflection;

/// <summary>Read-only set view over a collection, preserving insertion order.</summary>
public sealed class ReadOnlySet<T> : ReadOnlyCollection<T>, IReadOnlySet<T>
    where T : notnull
{
    private readonly HashSet<T> _set;

    public ReadOnlySet(IEnumerable<T> values)
        : base((values ?? throw new ArgumentNullException(nameof(values))).Distinct().ToList())
        => _set = new HashSet<T>(Items);

    public new bool Contains(T item) => _set.Contains(item);
    public bool IsProperSubsetOf(IEnumerable<T> other) => _set.IsProperSubsetOf(other);
    public bool IsProperSupersetOf(IEnumerable<T> other) => _set.IsProperSupersetOf(other);
    public bool IsSubsetOf(IEnumerable<T> other) => _set.IsSubsetOf(other);
    public bool IsSupersetOf(IEnumerable<T> other) => _set.IsSupersetOf(other);
    public bool Overlaps(IEnumerable<T> other) => _set.Overlaps(other);
    public bool SetEquals(IEnumerable<T> other) => _set.SetEquals(other);
}