using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Mesh;

using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Mesh.Data;

using TKingEngine.Neutral.Graphics.Binding.Buffer;
using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Device;

namespace TKingEngine.Modules.Mesh.Manager
{
    /// <summary>
    ///     Manages logical meshes and their GPU resources through the API-neutral graphics layer.
    /// </summary>
    internal sealed class MeshManager : IMeshManager, IInitializable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Render;
        private static readonly string      LogContext  = nameof(MeshManager);

        private readonly Dictionary<string, MeshData>          _meshes = new(StringComparer.Ordinal);
        private readonly Dictionary<MeshData, MeshGpuResource> _resources = new();

        private Func<GraphicsDevice?>?   _deviceAccessor;
        private GraphicsDevice?          _graphicsDevice;
        private IEngineThreadingContext? _threading;

        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public bool RequiresRenderDisposal => _graphicsDevice is not null || _resources.Count > 0;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public MeshManager(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this._logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MESH REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void AttachDeviceAccessor(Func<GraphicsDevice?> deviceAccessor)
        {
            ArgumentNullException.ThrowIfNull(deviceAccessor);

            if (this._deviceAccessor is not null)
                throw new InvalidOperationException(
                    "A mesh device accessor is already attached."
                    );

            this._deviceAccessor = deviceAccessor;
        }

        public void BindThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this._threading is not null)
                throw new InvalidOperationException(
                    "Mesh threading context is already bound."
                    );

            this._threading = threading;
        }

        public void RequireGameThread()
            => _threading?.RequireRole(ThreadRole.Game);

        public void Initialize()
        {
            _threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (_graphicsDevice is not null)
                return;

            _graphicsDevice = _deviceAccessor?.Invoke();

            if (_graphicsDevice is not null)
            {
                foreach (MeshData mesh in _meshes.Values)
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
            _threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "Mesh name cannot be null or whitespace.",
                    nameof(name)
                    );

            if (_meshes.TryGetValue(name, out MeshData? existingMesh))
                return existingMesh;

            MeshVertexLayout layout = vertexLayout ?? MeshVertexLayout.CreatePackedFloat32();

            if (vertexData.Length % layout.Stride != 0)
                throw new ArgumentException(
                    "Mesh vertex data length must be an exact multiple of the vertex layout stride.",
                    nameof(vertexData)
                    );

            MeshData mesh = new(name, vertexData, indexData, layout);
            _meshes.Add(name, mesh);

            _logger.Info(
                LogCategory,
                LogContext,
                $"Mesh '{name}' created."
                );

            return mesh;
        }

        public MeshData? Get(string name)
        {
            _threading?.RequireRole(ThreadRole.Game);

            return _meshes.TryGetValue(name, out MeshData? mesh) ? mesh : null;
        }

        public MeshData CaptureRenderData(IMesh mesh)
        {
            _threading?.RequireRole(ThreadRole.Game);
            ArgumentNullException.ThrowIfNull(mesh);

            if (!_meshes.TryGetValue(mesh.Name, out MeshData? meshData))
                throw new InvalidOperationException(
                    $"Mesh '{mesh.Name}' is not registered."
                    );

            return meshData;
        }

        public GraphicsBufferBinding CreateBinding(MeshData meshData)
        {
            _threading?.RequireRole(ThreadRole.Render);
            ArgumentNullException.ThrowIfNull(meshData);

            CreateGpuResource(meshData);

            if (!_resources.TryGetValue(meshData, out MeshGpuResource? resource))
                throw new InvalidOperationException(
                    $"Mesh '{meshData.Name}' has no GPU resource."
                    );

            return resource.Binding;
        }

        public bool Remove(string name)
        {
            _threading?.RequireRole(ThreadRole.Game);
            if (!_meshes.Remove(name))
                return false;

            // ═══ GPU resources remain render-owned and are retired with the manager.
            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (_isDisposed)
                return;

            if (RequiresRenderDisposal)
                _threading?.RequireRole(ThreadRole.Render);

            _graphicsDevice?.WaitIdle();

            foreach (MeshGpuResource resource in _resources.Values)
                resource.Dispose();

            _resources.Clear();
            _meshes.Clear();
            _graphicsDevice = null;
            _deviceAccessor = null;
            _isDisposed     = true;

            _logger.Info(
                LogCategory,
                LogContext,
                "Mesh manager disposed."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private void CreateGpuResource(MeshData mesh)
        {
            if (_graphicsDevice is null || _resources.ContainsKey(mesh))
                return;

            GraphicsBuffer vertexBuffer = _graphicsDevice.CreateBuffer(
                new GraphicsBufferDescriptor(
                    (ulong)mesh.VertexData.Length,
                    GraphicsBufferUsage.Vertex | GraphicsBufferUsage.TransferDestination,
                    GraphicsBufferCpuAccess.None,
                    GraphicsBufferUpdateMode.Static,
                    GraphicsBufferMemoryPreference.DeviceLocalPreferred
                    ),
                mesh.VertexData.Span
                );

            GraphicsBuffer? indexBuffer = mesh.IndexData.IsEmpty
                ? null
                : _graphicsDevice.CreateBuffer(
                    new GraphicsBufferDescriptor(
                        (ulong)mesh.IndexData.Length,
                        GraphicsBufferUsage.Index | GraphicsBufferUsage.TransferDestination,
                        GraphicsBufferCpuAccess.None,
                        GraphicsBufferUpdateMode.Static,
                        GraphicsBufferMemoryPreference.DeviceLocalPreferred
                        ),
                    mesh.IndexData.Span
                    );

            _resources.Add(mesh, new MeshGpuResource(
                mesh,
                vertexBuffer,
                indexBuffer
                )
            );
        }
    }
}
