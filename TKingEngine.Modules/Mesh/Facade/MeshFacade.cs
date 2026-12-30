using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Mesh.Element;

using TKingEngine.Internal.Mesh.Data;

using TKingEngine.Modules.Mesh.Manager;

namespace TKingEngine.Modules.Mesh.Facade
{
    /// <summary>
    ///     Öffentliche Verbindung zwischen Game und internem Mesh-System.
    /// </summary>
    internal sealed class MeshFacade : IMesh
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IMeshManager _manager;
        private readonly MeshData?    _data;

        // ════════════════════════════════════════════════════════════════════════════════
        // MESH ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        public string Name => RequireData().Name;

        public ReadOnlyMemory<byte> VertexData => RequireData().VertexData;

        public ReadOnlyMemory<byte> IndexData  => RequireData().IndexData;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public MeshFacade(IMeshManager manager, MeshData? data = null)
        {
            ArgumentNullException.ThrowIfNull(manager);

            this._manager = manager;
            this._data    = data;
        }

        public IMesh Create(
            string               name,
            ReadOnlyMemory<byte> vertexData,
            ReadOnlyMemory<byte> indexData
            )
            => new MeshFacade(_manager, _manager.Create(
                name,
                vertexData,
                indexData
                )
            );

        public IMesh Create(
            string                     name,
            ReadOnlyMemory<byte>       vertexData,
            ReadOnlyMemory<byte>       indexData,
            params MeshVertexElement[] vertexElements
            )
            => new MeshFacade(
                _manager,
                _manager.Create(
                    name,
                    vertexData,
                    indexData,
                    new MeshVertexLayout(vertexElements)
                    )
                );

        public IMesh? Get(string name)
            => _manager.Get(name) is MeshData mesh ? new MeshFacade(_manager, mesh) : null;

        public bool Remove(string name)
            => _manager.Remove(name);

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private MeshData RequireData()
        {
            _manager.RequireGameThread();

            return _data ?? throw new InvalidOperationException(
                "This mesh facade is a manager facade and not a mesh resource."
                );
        }
    }
}
