namespace TKingEngine.API.Module.Mesh
{
    /// <summary>
    ///     Öffentliche Mesh-Fassade für das Game.
    /// </summary>
    public interface IMeshes
    {
        IMesh Create(string name, ReadOnlyMemory<byte> vertexData, ReadOnlyMemory<byte> indexData);

        IMesh? Get(string name);

        bool Remove(string name);
    }
}
