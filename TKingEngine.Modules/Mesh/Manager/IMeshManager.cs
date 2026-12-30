using TKingEngine.API.Module.Mesh;

using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Mesh.Data;

using TKingEngine.Neutral.Graphics.Binding.Buffer;
using TKingEngine.Neutral.Graphics.Device;

namespace TKingEngine.Modules.Mesh.Manager
{
    internal interface IMeshManager :
        IInitializable,
        IDisposable
    {
        bool RequiresRenderDisposal { get; }

        void AttachDeviceAccessor(Func<GraphicsDevice?> deviceAccessor);

        void BindThreadingContext(IEngineThreadingContext threading);

        void RequireGameThread();

        MeshData Create(
            string               name,
            ReadOnlyMemory<byte> vertexData,
            ReadOnlyMemory<byte> indexData,
            MeshVertexLayout?    vertexLayout = null
            );

        MeshData? Get(string name);

        MeshData CaptureRenderData(IMesh mesh);

        GraphicsBufferBinding CreateBinding(MeshData meshData);

        bool Remove(string name);
    }
}
