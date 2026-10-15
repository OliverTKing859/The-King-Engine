using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Mesh;

using TKingEngine.Graphics.Binding;
using TKingEngine.Graphics.Pipeline;
using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.Device;

using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Modules.Mesh.Domain;
using TKingEngine.Modules.Mesh.Layout;
using TKingEngine.Graphics.Binding.Buffer;

namespace TKingEngine.Modules.Mesh.Manager
{
    /// <summary>
    ///     Verwaltet logische Meshes und deren GPU-Ressourcen über die API-neutrale Graphics-Schicht.
    /// </summary>
    internal sealed class MeshManager : IMeshManager, IInitializable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly        ILogger     logger;
        private static readonly LogCategory LogCategory = LogCategory.Render;
        private static readonly string      LogContext  = nameof(MeshManager);

        private readonly Dictionary<string, MeshData> meshes = new(StringComparer.Ordinal);
        private readonly Dictionary<MeshData, MeshGpuResource> resources = new();

        private Func<GraphicsDevice?>? deviceAccessor;
        private GraphicsDevice?        graphicsDevice;
        private IEngineThreadingContext? threading;

        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public MeshManager(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MESH REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void AttachDeviceAccessor(Func<GraphicsDevice?> deviceAccessor)
        {
            ArgumentNullException.ThrowIfNull(deviceAccessor);

            if (this.deviceAccessor is not null)
                throw new InvalidOperationException("A mesh device accessor is already attached.");

            this.deviceAccessor = deviceAccessor;
        }

        public void BindThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this.threading is not null)
                throw new InvalidOperationException("Mesh threading context is already bound.");

            this.threading = threading;
        }

        public void RequireGameThread()
            => threading?.RequireRole(ThreadRole.Game);

        public void Initialize()
        {
            threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (graphicsDevice is not null)
                return;

            graphicsDevice = deviceAccessor?.Invoke();

            if (graphicsDevice is not null)
            {
                foreach (MeshData mesh in meshes.Values)
                    CreateGpuResource(mesh);
            }
        }

        public MeshData Create(
            string               name,
            ReadOnlyMemory<byte> vertexData,
            ReadOnlyMemory<byte> indexData,
            MeshVertexLayout?    vertexLayout = null
            )
        {
            threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Mesh name cannot be null or whitespace.", nameof(name));

            if (meshes.TryGetValue(name, out MeshData? existingMesh))
                return existingMesh;

            MeshVertexLayout layout = vertexLayout ?? MeshVertexLayout.CreatePackedFloat32();

            if (vertexData.Length % layout.Stride != 0)
                throw new ArgumentException("Mesh vertex data length must be an exact multiple of the vertex layout stride.", nameof(vertexData));

            MeshData mesh = new(name, vertexData, indexData, layout);
            meshes.Add(name, mesh);

            logger.Info(LogCategory, LogContext, $"Mesh '{name}' created.");
            return mesh;
        }

        private void CreateGpuResource(MeshData mesh)
        {
            if (graphicsDevice is null || resources.ContainsKey(mesh))
                return;

            GraphicsBuffer vertexBuffer = graphicsDevice.CreateBuffer(
                new GraphicsBufferDescriptor((ulong)mesh.VertexData.Length, GraphicsBufferKind.Vertex),
                mesh.VertexData.Span
            );

            GraphicsBuffer? indexBuffer = mesh.IndexData.IsEmpty
                ? null
                : graphicsDevice.CreateBuffer(
                    new GraphicsBufferDescriptor((ulong)mesh.IndexData.Length, GraphicsBufferKind.Index),
                    mesh.IndexData.Span
            );

            resources.Add(mesh, new MeshGpuResource(mesh, vertexBuffer, indexBuffer));
        }

        public MeshData? Get(string name)
        {
            threading?.RequireRole(ThreadRole.Game);
            return meshes.TryGetValue(name, out MeshData? mesh) ? mesh : null;
        }

        public MeshData CaptureRenderData(IMesh mesh)
        {
            threading?.RequireRole(ThreadRole.Game);
            ArgumentNullException.ThrowIfNull(mesh);

            if (!meshes.TryGetValue(mesh.Name, out MeshData? meshData))
                throw new InvalidOperationException($"Mesh '{mesh.Name}' is not registered.");

            return meshData;
        }

        public GraphicsBufferBinding CreateBinding(MeshData meshData)
        {
            threading?.RequireRole(ThreadRole.Render);
            ArgumentNullException.ThrowIfNull(meshData);

            CreateGpuResource(meshData);

            if (!resources.TryGetValue(meshData, out MeshGpuResource? resource))
                throw new InvalidOperationException($"Mesh '{meshData.Name}' has no GPU resource.");

            int vertexStrideBytes = meshData.LayoutDefinition.Stride;

            uint vertexCount = checked((uint)(
                meshData.VertexData.Length / vertexStrideBytes));

            uint indexCount = checked((uint)(meshData.IndexData.Length / sizeof(uint)));

            return new GraphicsBufferBinding(
                resource.VertexBuffer,
                resource.IndexBuffer,
                vertexCount,
                indexCount,
                new GraphicsVertexLayout(
                    meshData.LayoutDefinition.Elements,
                    meshData.LayoutDefinition.Stride
                )
            );
        }

        public bool Remove(string name)
        {
            threading?.RequireRole(ThreadRole.Game);
            if (!meshes.Remove(name))
                return false;

            // GPU resources remain render-owned and are retired with the manager.
            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (isDisposed)
                return;

            threading?.RequireRole(ThreadRole.Render);

            graphicsDevice?.WaitIdle();

            foreach (MeshGpuResource resource in resources.Values)
                resource.Dispose();

            resources.Clear();
            meshes.Clear();
            graphicsDevice = null;
            deviceAccessor = null;
            isDisposed     = true;

            logger.Info(LogCategory, LogContext, "Mesh manager disposed.");
        }
    }
}
