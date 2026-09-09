using TKingEngine.API.Module.Mesh;
using TKingEngine.Graphics.Device;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Mesh.Manager
{
    internal interface IMeshManager :
        IInitializable,
        IDisposable
    {
        void AttachDeviceAccessor(Func<GraphicsDevice?> deviceAccessor);

        IMesh Create(string name, ReadOnlyMemory<byte> vertexData, ReadOnlyMemory<byte> indexData);

        IMesh? Get(string name);

        bool Remove(string name);
    }
}
