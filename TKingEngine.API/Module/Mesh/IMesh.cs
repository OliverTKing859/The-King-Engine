using TKingEngine.API.Module.Mesh.Element;

namespace TKingEngine.API.Module.Mesh
{
    /// <summary>
    ///     Public mesh abstraction for the game.
    /// </summary>
    public interface IMesh
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // MESH DATA
        // ════════════════════════════════════════════════════════════════════════════════
        string Name { get; }

        ReadOnlyMemory<byte> VertexData { get; }

        ReadOnlyMemory<byte> IndexData  { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // MESH MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        IMesh Create(
            string               name,
            ReadOnlyMemory<byte> vertexData,
            ReadOnlyMemory<byte> indexData
            );

        IMesh Create(
            string                     name,
            ReadOnlyMemory<byte>       vertexData,
            ReadOnlyMemory<byte>       indexData,
            params MeshVertexElement[] vertexElements
            );

        IMesh? Get(string name);

        bool Remove(string name);
    }
}
