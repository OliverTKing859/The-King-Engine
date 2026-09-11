using TKingEngine.API.Module.Mesh;
using TKingEngine.Modules.Mesh.Layout;

namespace TKingEngine.Modules.Mesh.Domain
{
    /// <summary>
    ///     Interne logische Mesh-Repräsentation aus Vertexdaten, Indexdaten und Layout.
    /// </summary>
    internal sealed class MeshData
    {
        public MeshData(
            string name,
            ReadOnlyMemory<byte> vertexData,
            ReadOnlyMemory<byte> indexData,
            MeshVertexLayout layout)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Mesh name cannot be null or whitespace.", nameof(name));

            if (vertexData.IsEmpty)
                throw new ArgumentException("Mesh vertex data cannot be empty.", nameof(vertexData));

            ArgumentNullException.ThrowIfNull(layout);

            Name = name;
            VertexData = vertexData;
            IndexData = indexData;
            LayoutDefinition = layout;
        }

        public string Name { get; }

        public ReadOnlyMemory<byte> VertexData { get; }

        public ReadOnlyMemory<byte> IndexData { get; }

        internal MeshVertexLayout LayoutDefinition { get; }
    }
}
