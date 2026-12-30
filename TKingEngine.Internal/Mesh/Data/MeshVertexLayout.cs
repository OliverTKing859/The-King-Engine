using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

namespace TKingEngine.Internal.Mesh.Data
{
    /// <summary>
    ///     Backend-neutral description of a mesh vertex buffer layout.
    /// </summary>
    /// <remarks>
    ///     Stride may be calculated automatically from element geometry or supplied
    ///     explicitly to accommodate trailing alignment padding.
    ///     <para>
    ///         Automatic stride equals <c>max(element.Offset + element.SizeInBytes)</c>
    ///         over all elements — the end address of the furthest-reaching attribute.
    ///         This is correct for packed, non-padded layouts.
    ///     </para>
    ///     <para>
    ///         Use the explicit-stride constructor when the vertex format requires
    ///         trailing padding beyond the last attribute (e.g. for cache-line or
    ///         GPU alignment requirements).  The explicit stride must be ≥ the
    ///         automatically computed stride so that all elements remain within bounds.
    ///     </para>
    /// </remarks>
    public sealed class MeshVertexLayout : IEquatable<MeshVertexLayout>
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════

        private readonly MeshVertexElement[] _elements;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        public IReadOnlyList<MeshVertexElement> Elements => _elements;

        /// <summary>
        ///     Byte distance between the start of consecutive vertices in the buffer.
        /// </summary>
        public int Stride { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Creates a vertex layout whose stride is automatically computed from
        ///     the element geometry as <c>max(element.Offset + element.SizeInBytes)</c>.
        /// </summary>
        public MeshVertexLayout(params MeshVertexElement[] elements)
        {
            ArgumentNullException.ThrowIfNull(elements);
            if (elements.Length == 0)
                throw new ArgumentException(
                    "A mesh vertex layout must contain at least one element.",
                    nameof(elements)
                    );

            this._elements = [.. elements];
            Validate(this._elements);
            Stride = ComputeStride(this._elements);
        }

        /// <summary>
        ///     Creates a vertex layout with an explicit stride, allowing trailing
        ///     padding beyond the last attribute.
        /// </summary>
        /// <param name="explicitStride">
        ///     Explicit byte stride per vertex.  Must be ≥ the stride computed from
        ///     element geometry so that all attributes remain within the vertex bounds.
        /// </param>
        /// <param name="elements">Vertex attribute descriptors.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        ///     Thrown when <paramref name="explicitStride"/> is ≤ 0 or less than the
        ///     stride computed from the elements.
        /// </exception>
        public MeshVertexLayout(int explicitStride, params MeshVertexElement[] elements)
        {
            ArgumentNullException.ThrowIfNull(elements);
            if (elements.Length == 0)
                throw new ArgumentException(
                    "A mesh vertex layout must contain at least one element.",
                    nameof(elements)
                    );

            if (explicitStride <= 0)
                throw new ArgumentOutOfRangeException(nameof(explicitStride),
                    "Vertex stride must be greater than zero."
                );

            this._elements = [.. elements];
            Validate(this._elements);

            int autoStride = ComputeStride(this._elements);
            if (explicitStride < autoStride)
                throw new ArgumentOutOfRangeException(nameof(explicitStride),
                    $"Explicit stride {explicitStride} is less than the minimum stride {autoStride} " +
                    "required to contain all vertex elements."
                );

            Stride = explicitStride;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FACTORY METHODS
        // ════════════════════════════════════════════════════════════════════════════════

        public static MeshVertexLayout CreatePackedFloat32()
            => new(
                new MeshVertexElement(
                    "POSITION",
                    2,
                    MeshVertexElementFormat.Float32,
                    0,
                    0
                    ),
                new MeshVertexElement(
                    "COLOR",
                    3,
                    MeshVertexElementFormat.Float32,
                    8,
                    1
                    )
                );

        public static MeshVertexLayout CreatePositionUv()
            => new(
                new MeshVertexElement(
                    "POSITION",
                    2,
                    MeshVertexElementFormat.Float32,
                    0,
                    0
                    ),
                new MeshVertexElement(
                    "UV",
                    2,
                    MeshVertexElementFormat.Float32,
                    8,
                    1
                    )
                );

        // ════════════════════════════════════════════════════════════════════════════════
        // EQUALITY
        // ════════════════════════════════════════════════════════════════════════════════

        public bool Equals(MeshVertexLayout? other)
        {
            if (ReferenceEquals(this, other))
                return true;

            if (other is null || _elements.Length != other._elements.Length)
                return false;

            for (int i = 0; i < _elements.Length; i++)
            {
                if (_elements[i] != other._elements[i])
                    return false;
            }

            return true;
        }

        public override bool Equals(object? obj)
            => obj is MeshVertexLayout other && Equals(other);

        public override int GetHashCode()
        {
            HashCode hash = new();
            foreach (MeshVertexElement element in _elements)
                hash.Add(element);

            return hash.ToHashCode();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════

        private static int ComputeStride(MeshVertexElement[] elements)
            => checked(elements.Max(e => e.Offset + e.GetSizeInBytes()));

        private static void Validate(IEnumerable<MeshVertexElement> elements)
        {
            HashSet<uint> locations = [];
            foreach (MeshVertexElement element in elements)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(element.Semantic);
                if (element.ComponentCount is < 1 or > 4)
                    throw new ArgumentOutOfRangeException(nameof(element.ComponentCount));

                if (element.Offset < 0)
                    throw new ArgumentOutOfRangeException(nameof(element.Offset));

                if (!locations.Add(element.Location))
                    throw new ArgumentException(
                        "Vertex element locations must be unique.",
                        nameof(elements)
                        );
            }
        }
    }
}
