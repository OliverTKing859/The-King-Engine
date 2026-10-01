using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.Modules.Mesh.Domain;
using TKingEngine.Modules.Mesh.Layout;
using TKingEngine.Modules.Mesh.Manager;

namespace TKingEngine.Modules.Mesh.Facade
{
    /// <summary>
    ///     Öffentliche Verbindung zwischen Game und internem Mesh-System.
    /// </summary>
    internal sealed class MeshFacade : IMesh, IDisposable
    {
        private readonly IMeshManager manager;
        private readonly MeshData?    data;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public MeshFacade(IMeshManager manager, MeshData? data = null)
        {
            ArgumentNullException.ThrowIfNull(manager);

            this.manager = manager;
            this.data    = data;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MESH ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        public string Name => RequireData().Name;

        public ReadOnlyMemory<byte> VertexData => RequireData().VertexData;

        public ReadOnlyMemory<byte> IndexData  => RequireData().IndexData;

        public IMesh Create(string name, ReadOnlyMemory<byte> vertexData, ReadOnlyMemory<byte> indexData)
            => new MeshFacade(manager, manager.Create(name, vertexData, indexData));

        public IMesh Create(
            string name,
            ReadOnlyMemory<byte>       vertexData,
            ReadOnlyMemory<byte>       indexData,
            params MeshVertexElement[] vertexElements)
            => new MeshFacade(
                manager,
                manager.Create(name, vertexData, indexData, new MeshVertexLayout(vertexElements))
            );

        public IMesh? Get(string name)
            => manager.Get(name) is MeshData mesh ? new MeshFacade(manager, mesh) : null;

        public bool Remove(string name)
            => manager.Remove(name);

        public void Dispose()
            => manager.Dispose();

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private MeshData RequireData()
        {
            manager.RequireGameThread();
            return data ?? throw new InvalidOperationException("This mesh facade is a manager facade and not a mesh resource.");
        }
    }
}
