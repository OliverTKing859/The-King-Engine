using System.Collections.Frozen;

namespace TKingEngine.Graphics.Binding.Resource
{
    /// <summary>
    ///     Represents a backend-neutral GPU resource layout definition.
    /// </summary>
    internal sealed class GraphicsResourceLayout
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

            Slots = slots.ToFrozenSet(StringComparer.Ordinal);
        }
    }
}
