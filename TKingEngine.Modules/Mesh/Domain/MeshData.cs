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
            // Mesh creation accepts caller-owned memory; copy it so a later Render
            // consumer sees immutable CPU payload after ownership transfer.
            VertexData = vertexData.ToArray();
            IndexData = indexData.ToArray();
            LayoutDefinition = layout;
            VertexCount = checked((uint)(VertexData.Length / LayoutDefinition.Stride));
            IndexCount = checked((uint)(IndexData.Length / sizeof(uint)));
        }

        public string Name { get; }

        public ReadOnlyMemory<byte> VertexData { get; }

        public ReadOnlyMemory<byte> IndexData { get; }

        public uint VertexCount { get; }

        public uint IndexCount { get; }

        internal MeshVertexLayout LayoutDefinition { get; }
    }
}
