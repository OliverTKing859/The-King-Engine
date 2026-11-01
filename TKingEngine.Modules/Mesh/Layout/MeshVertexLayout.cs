using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

namespace TKingEngine.Modules.Mesh.Layout
{
    /// <summary>
    /// Backend-neutral description of a mesh vertex buffer.
    /// </summary>
    internal sealed class MeshVertexLayout : IEquatable<MeshVertexLayout>
    {
        private readonly MeshVertexElement[] _elements;

        public MeshVertexLayout(params MeshVertexElement[] elements)
        {
            ArgumentNullException.ThrowIfNull(elements);
            if (elements.Length == 0)
                throw new ArgumentException("A mesh vertex layout must contain at least one element.", nameof(elements));

            this._elements = [.. elements];
            Validate(this._elements);
            Stride = checked(this._elements.Max(element =>
                element.Offset + GetElementSize(element)));
        }

        public IReadOnlyList<MeshVertexElement> Elements => _elements;

        public int Stride { get; }

        public static MeshVertexLayout CreatePackedFloat32()
            => new(
                new MeshVertexElement("POSITION", 2, MeshVertexElementFormat.Float32, 0, 0),
                new MeshVertexElement("COLOR", 3, MeshVertexElementFormat.Float32, 8, 1));

        public static MeshVertexLayout CreatePositionUv()
            => new(
                new MeshVertexElement("POSITION", 2, MeshVertexElementFormat.Float32, 0, 0),
                new MeshVertexElement("UV", 2, MeshVertexElementFormat.Float32, 8, 1));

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
                    throw new ArgumentException("Vertex element locations must be unique.", nameof(elements));
            }
        }

        private static int GetElementSize(MeshVertexElement element)
            => checked(element.ComponentCount * (element.Format switch
            {
                MeshVertexElementFormat.Float32 or MeshVertexElementFormat.UInt32 => sizeof(uint),
                _ => throw new ArgumentOutOfRangeException(nameof(element.Format), element.Format, "Unsupported vertex element format.")
            }));
    }
}
