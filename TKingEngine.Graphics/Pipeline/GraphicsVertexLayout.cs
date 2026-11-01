using TKingEngine.API.Module.Mesh.Element;

namespace TKingEngine.Graphics.Pipeline
{
    /// <summary>
    ///     Describes a backend-neutral vertex input layout consumed by a graphics pipeline.
    /// </summary>
    internal sealed class GraphicsVertexLayout : IEquatable<GraphicsVertexLayout>
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly MeshVertexElement[]    _elements;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IReadOnlyList<MeshVertexElement> Elements => _elements;

        public int Stride { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsVertexLayout(IReadOnlyList<MeshVertexElement> elements, int stride)
        {
            ArgumentNullException.ThrowIfNull(elements);

            if (elements.Count == 0)
                throw new ArgumentException("A graphics vertex layout must contain elements.", nameof(elements));

            if (stride <= 0)
                throw new ArgumentOutOfRangeException(nameof(stride));

            this._elements = [.. elements];

            Stride = stride;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALUE COMPARISON
        // ════════════════════════════════════════════════════════════════════════════════
        public bool Equals(GraphicsVertexLayout? other)
            => other is not null && Stride == other.Stride && _elements.SequenceEqual(other._elements);

        public override bool Equals(object? obj)
            => obj is GraphicsVertexLayout other && Equals(other);

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.Add(Stride);

            foreach (MeshVertexElement element in _elements)
                hash.Add(element);

            return hash.ToHashCode();
        }
    }
}
