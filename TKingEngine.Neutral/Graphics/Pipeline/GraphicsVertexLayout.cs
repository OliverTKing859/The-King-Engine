using TKingEngine.API.Module.Mesh.Element;

namespace TKingEngine.Neutral.Graphics.Pipeline
{
    /// <summary>Identifies whether a vertex buffer advances per vertex or per instance.</summary>
    public enum GraphicsVertexInputRate
    {
        Vertex,
        Instance
    }

    /// <summary>
    ///     Describes a backend-neutral vertex input layout consumed by a graphics pipeline.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Instances are immutable.  The hash code is computed once at construction
    ///         and cached so that repeated dictionary lookups in the pipeline cache
    ///         (one per draw command) incur only a single field read.
    ///     </para>
    ///     <para>
    ///         The constructor validates that every element fits within the declared
    ///         stride: <c>element.Offset + element.SizeInBytes ≤ Stride</c>.
    ///         This is a backend-level invariant required by graphics APIs such as Vulkan.
    ///     </para>
    /// </remarks>
    public sealed class GraphicsVertexLayout : IEquatable<GraphicsVertexLayout>
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly MeshVertexElement[] _elements;
        private readonly int                 _cachedHashCode;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IReadOnlyList<MeshVertexElement> Elements => _elements;

        /// <summary>
        ///     Byte distance between consecutive vertices in the buffer.
        /// </summary>
        public int Stride { get; }

        /// <summary>Input advancement rate for this vertex buffer binding.</summary>
        public GraphicsVertexInputRate InputRate { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsVertexLayout(
            IReadOnlyList<MeshVertexElement> elements,
            int                              stride,
            GraphicsVertexInputRate          inputRate = GraphicsVertexInputRate.Vertex
            )
        {
            ArgumentNullException.ThrowIfNull(elements);

            if (elements.Count == 0)
                throw new ArgumentException("A graphics vertex layout must contain elements.", nameof(elements)
                );

            if (stride <= 0)
                throw new ArgumentOutOfRangeException(nameof(stride)
                );

            this._elements = [.. elements];

            // Validate that every element fits within the declared stride.
            // This is a backend invariant: Vulkan requires element. offset < stride.
            foreach (MeshVertexElement element in this._elements)
            {
                int end = checked(element.Offset + element.GetSizeInBytes());

                if (end > stride)
                    throw new ArgumentException(
                        $"Element '{element.Semantic}' spans bytes [{element.Offset}, {end}) " +
                        $"which exceeds stride {stride}.",
                        nameof(elements)
                        );
            }

            Stride          = stride;
            InputRate       = inputRate;
            _cachedHashCode = ComputeHashCode();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALUE COMPARISON
        // ════════════════════════════════════════════════════════════════════════════════
        public bool Equals(GraphicsVertexLayout? other)
            => other is not null
                && Stride    == other.Stride
                && InputRate == other.InputRate
                && _elements.SequenceEqual(other._elements);

        public override bool Equals(object? obj)
            => obj is GraphicsVertexLayout other && Equals(other);

        public override int GetHashCode() => _cachedHashCode;

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        private int ComputeHashCode()
        {
            HashCode hash = new();

            hash.Add(Stride);
            hash.Add(InputRate);

            foreach (MeshVertexElement element in _elements)
                hash.Add(element);

            return hash.ToHashCode();
        }
    }
}
