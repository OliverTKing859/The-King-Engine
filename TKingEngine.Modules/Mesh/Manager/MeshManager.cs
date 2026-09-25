using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Mesh;

using TKingEngine.Graphics.Binding;
using TKingEngine.Graphics.Pipeline;
using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.Device;

using TKingEngine.Internal.Core.Lifecycle.Cycles;

using TKingEngine.Modules.Mesh.Domain;
using TKingEngine.Modules.Mesh.Layout;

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
        private readonly Dictionary<string, MeshGpuResource> resources = new(StringComparer.Ordinal);

        private Func<GraphicsDevice?>? deviceAccessor;
        private GraphicsDevice?        graphicsDevice;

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

        public void Initialize()
        {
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

            if (graphicsDevice is not null)
                CreateGpuResource(mesh);

            logger.Info(LogCategory, LogContext, $"Mesh '{name}' created.");
            return mesh;
        }

        private void CreateGpuResource(MeshData mesh)
        {
            if (graphicsDevice is null || resources.ContainsKey(mesh.Name))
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

            resources.Add(mesh.Name, new MeshGpuResource(mesh, vertexBuffer, indexBuffer));
        }

        public MeshData? Get(string name)
            => meshes.TryGetValue(name, out MeshData? mesh) ? mesh : null;

        public GraphicsBufferBinding CreateBinding(IMesh mesh)
        {
            ArgumentNullException.ThrowIfNull(mesh);

            if (!meshes.TryGetValue(mesh.Name, out MeshData? meshData))
                throw new InvalidOperationException($"Mesh '{mesh.Name}' is not registered.");

            if (!resources.TryGetValue(mesh.Name, out MeshGpuResource? resource))
                throw new InvalidOperationException($"Mesh '{mesh.Name}' has no GPU resource.");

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
            if (!meshes.Remove(name))
                return false;

            if (resources.Remove(name, out MeshGpuResource? resource))
            {
                graphicsDevice?.WaitIdle();
                resource.Dispose();
            }

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (isDisposed)
                return;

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
