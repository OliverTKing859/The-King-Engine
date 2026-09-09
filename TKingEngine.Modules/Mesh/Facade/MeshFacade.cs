using TKingEngine.API.Module.Mesh;
using TKingEngine.Modules.Mesh.Manager;

namespace TKingEngine.Modules.Mesh.Facade
{
    /// <summary>
    ///     Öffentliche Verbindung zwischen Game und internem Mesh-System.
    /// </summary>
    internal sealed class MeshFacade : IMeshFacade, IMeshes
    {
        private readonly IMeshManager manager;

        public MeshFacade(IMeshManager manager)
        {
            ArgumentNullException.ThrowIfNull(manager);
            this.manager = manager;
        }

        public IMesh Create(string name, ReadOnlyMemory<byte> vertexData, ReadOnlyMemory<byte> indexData)
            => manager.Create(name, vertexData, indexData);

        public IMesh? Get(string name)
            => manager.Get(name);

        public bool Remove(string name)
            => manager.Remove(name);

        public void Dispose()
            => manager.Dispose();
    }
}
