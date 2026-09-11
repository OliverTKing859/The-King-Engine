namespace TKingEngine.Modules.Mesh.Domain
{
    /// <summary>
    ///     Beschreibt das Vertex-Layout eines internen Meshes ohne Backend-Bezug.
    /// </summary>
    internal sealed class MeshVertexLayout : IEquatable<MeshVertexLayout>
    {
        private readonly MeshVertexElement[] elements;

        public MeshVertexLayout(params MeshVertexElement[] elements)
        {
            ArgumentNullException.ThrowIfNull(elements);
            this.elements = elements.Length == 0
                ? throw new ArgumentException("A mesh vertex layout must contain at least one element.", nameof(elements))
                : [.. elements];
        }

        public ReadOnlyMemory<MeshVertexElement> Elements => elements;

        public static MeshVertexLayout CreatePackedFloat32()
            => new(
                new MeshVertexElement("POSITION", 2, MeshVertexElementFormat.Float32, 0),
                new MeshVertexElement("COLOR", 3, MeshVertexElementFormat.Float32, 2));

        public bool Equals(MeshVertexLayout? other)
        {
            if (ReferenceEquals(this, other))
                return true;

            if (other is null || elements.Length != other.elements.Length)
                return false;

            for (int i = 0; i < elements.Length; i++)
            {
                if (elements[i] != other.elements[i])
                    return false;
            }

            return true;
        }

        public override bool Equals(object? obj)
            => obj is MeshVertexLayout other && Equals(other);

        public override int GetHashCode()
        {
            HashCode hash = new();

            foreach (MeshVertexElement element in elements)
                hash.Add(element);

            return hash.ToHashCode();
        }
    }
}
