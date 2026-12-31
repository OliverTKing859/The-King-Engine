namespace TKingEngine.Internal.Mesh.Data
{
    /// <summary>
    ///     Internal logical mesh representation from vertex data, index data, and layout.
    /// </summary>
    public sealed class MeshData
    {

        public string Name { get; }

        public ReadOnlyMemory<byte> VertexData { get; }

        public ReadOnlyMemory<byte> IndexData { get; }

        public uint VertexCount { get; }

        public uint IndexCount { get; }

        public MeshVertexLayout LayoutDefinition { get; }
        public MeshData(
            string               name,
            ReadOnlyMemory<byte> vertexData,
            ReadOnlyMemory<byte> indexData,
            MeshVertexLayout     layout
            )
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "Mesh name cannot be null or whitespace.",
                    nameof(name)
                    );

            if (vertexData.IsEmpty)
                throw new ArgumentException(
                    "Mesh vertex data cannot be empty.",
                    nameof(vertexData)
                    );

            ArgumentNullException.ThrowIfNull(layout);

            Name = name;
            // Mesh creation accepts caller-owned memory; copy it so a later Render
            // consumer sees immutable CPU payload after ownership transfer.
            VertexData       = vertexData.ToArray();
            IndexData        = indexData.ToArray();
            LayoutDefinition = layout;
            VertexCount      = checked((uint)(VertexData.Length / LayoutDefinition.Stride));
            IndexCount       = checked((uint)(IndexData.Length / sizeof(uint)));
        }
    }
}
