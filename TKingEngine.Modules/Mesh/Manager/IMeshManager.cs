using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Binding;
using TKingEngine.API.Module.Mesh;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Modules.Mesh.Domain;
using TKingEngine.Modules.Mesh.Layout;

namespace TKingEngine.Modules.Mesh.Manager
{
    internal interface IMeshManager :
        IInitializable,
        IDisposable
    {
        void AttachDeviceAccessor(Func<GraphicsDevice?> deviceAccessor);

        MeshData Create(string name, ReadOnlyMemory<byte> vertexData, ReadOnlyMemory<byte> indexData, MeshVertexLayout? vertexLayout = null);

        MeshData? Get(string name);

        GraphicsBufferBinding CreateBinding(IMesh mesh);

        bool Remove(string name);
    }
}
