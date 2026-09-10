using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Mesh;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Modules.Mesh.Domain;

namespace TKingEngine.Modules.Mesh.Manager
{
    /// <summary>
    ///     Verwaltet logische Meshes und deren GPU-Ressourcen über die API-neutrale Graphics-Schicht.
    /// </summary>
    internal sealed class MeshManager : IMeshManager, IInitializable
    {
        private readonly ILogger logger;
        private static readonly LogCategory LogCategory = LogCategory.Render;
        private static readonly string LogContext = nameof(MeshManager);
        private readonly Dictionary<string, MeshData> meshes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, MeshGpuResource> resources = new(StringComparer.Ordinal);

        private Func<GraphicsDevice?>? deviceAccessor;
        private GraphicsDevice? graphicsDevice;
        private bool isDisposed;

        public MeshManager(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            this.logger = logger;
        }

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
        }

        public MeshData Create(string name, ReadOnlyMemory<byte> vertexData, ReadOnlyMemory<byte> indexData)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Mesh name cannot be null or whitespace.", nameof(name));

            if (meshes.TryGetValue(name, out MeshData? existingMesh))
                return existingMesh;

            MeshData mesh = new(name, vertexData, indexData, MeshVertexLayout.CreatePackedFloat32());
            meshes.Add(name, mesh);

            if (graphicsDevice is not null)
            {
                GraphicsBuffer vertexBuffer = graphicsDevice.CreateBuffer(
                    new GraphicsBufferDescriptor((ulong)mesh.VertexData.Length, GraphicsBufferKind.Vertex),
                    mesh.VertexData.Span);

                GraphicsBuffer? indexBuffer = mesh.IndexData.IsEmpty
                    ? null
                    : graphicsDevice.CreateBuffer(
                        new GraphicsBufferDescriptor((ulong)mesh.IndexData.Length, GraphicsBufferKind.Index),
                        mesh.IndexData.Span);

                resources.Add(name, new MeshGpuResource(mesh, vertexBuffer, indexBuffer));
            }

            logger.Info(LogCategory, LogContext, $"Mesh '{name}' created.");
            return mesh;
        }

        public MeshData? Get(string name)
            => meshes.TryGetValue(name, out MeshData? mesh) ? mesh : null;

        public bool Remove(string name)
        {
            if (!meshes.Remove(name))
                return false;

            if (resources.Remove(name, out MeshGpuResource? resource))
                resource.Dispose();

            return true;
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            foreach (MeshGpuResource resource in resources.Values)
                resource.Dispose();

            resources.Clear();
            meshes.Clear();
            graphicsDevice = null;
            deviceAccessor = null;
            isDisposed = true;

            logger.Info(LogCategory, LogContext, "Mesh manager disposed.");
        }
    }
}
