namespace TKingEngine.API.Module.Mesh
{
    /// <summary>
    ///     Öffentliche Mesh-Abstraktion für das Game.
    /// </summary>
    public interface IMesh
    {
        string Name { get; }

        ReadOnlyMemory<byte> VertexData { get; }

        ReadOnlyMemory<byte> IndexData { get; }

        IMesh Create(string name, ReadOnlyMemory<byte> vertexData, ReadOnlyMemory<byte> indexData);

        IMesh Create(
            string name,
            ReadOnlyMemory<byte> vertexData,
            ReadOnlyMemory<byte> indexData,
            params MeshVertexElement[] vertexElements);

        IMesh? Get(string name);

        bool Remove(string name);
    }
}
