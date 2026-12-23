using System.Runtime.InteropServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;
using TKingEngine.API.Module.Texture;

using TKingEngine.Internal.Core.Overlay;

using TKingEngine.Neutral.Graphics.Binding.Buffer;
using TKingEngine.Neutral.Graphics.Binding.Resource;
using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Pipeline;
using TKingEngine.Neutral.Graphics.Sampler;

namespace TKingEngine.Modules.Renderer.Overlay
{
    /// <summary>
    ///     Owns and manages all GPU resources required for scissored draw rendering
    ///     produced from an <see cref="OverlayFrameSnapshot"/>.
    ///     Responsibilities include the font atlas image lifecycle, per-frame vertex/index
    ///     buffer management, and deferred disposal of retired GPU resources.
    /// </summary>
    /// <remarks>
    ///     Overlay geometry buffers request vertex/index usage, CPU write access, and per-frame
    ///     updates. The backend chooses the appropriate host-visible or upload strategy.
    ///     Buffer pairs are pooled and reused across frames; a new pair is only allocated when
    ///     the pool is empty or existing capacity is insufficient.
    /// </remarks>
    internal sealed class OverlayGpuResources : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // INNER TYPE
        // ════════════════════════════════════════════════════════════════════════════════
        private sealed class OverlayBufferPair : IDisposable
        {
            public  GraphicsBuffer Vertex;
            public  GraphicsBuffer Index;
            public  ulong          VertexCapacityBytes;
            public  ulong          IndexCapacityBytes;
            private bool           _isDisposed;

            public OverlayBufferPair(GraphicsBuffer vertex, GraphicsBuffer index)
            {
                Vertex              = vertex;
                Index               = index;
                VertexCapacityBytes = vertex.Descriptor.SizeInBytes;
                IndexCapacityBytes  = index.Descriptor.SizeInBytes;
            }

            public void Dispose()
            {
                if (_isDisposed)
                    return;

                _isDisposed = true;
                Vertex.Dispose();
                Index.Dispose();
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        private const int   MaxPoolSize                = 4;
        private const ulong InitialVertexCapacityBytes = 128 * 1024;
        private const ulong InitialIndexCapacityBytes  =  64 * 1024;

        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger _logger;

        private GraphicsImage?       _fontImage;
        private GraphicsImageView?   _fontImageView;
        private GraphicsSampler?     _fontSampler;
        private GraphicsResourceSet? _fontResources;
        private ulong                _fontAtlasGeneration;

        private readonly Dictionary<ulong, OverlayBufferPair> _activeFrameBuffers = new();
        private readonly Queue<OverlayBufferPair>             _bufferPool         = new();
        private readonly List<IDisposable>                    _retiredResources   = [];

        private bool _isDisposed;

        private static readonly GraphicsVertexLayout OverlayVertexLayout = new(
            [
                new MeshVertexElement(
                    "Position",
                    2,
                    MeshVertexElementFormat.Float32,
                    0,
                    0
                ),
                new MeshVertexElement(
                    "UV",
                    2,
                    MeshVertexElementFormat.Float32,
                    8,
                    1
                ),
                new MeshVertexElement(
                    "Color",
                    1,
                    MeshVertexElementFormat.UInt32,
                    16,
                    2
                )
            ], 20
        );

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public OverlayGpuResources(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            _logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FONT ATLAS
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsResourceSet EnsureFontResources(GraphicsDevice device, OverlayFrameSnapshot snapshot)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ArgumentNullException.ThrowIfNull(device);
            ArgumentNullException.ThrowIfNull(snapshot);

            if (_fontResources is not null && _fontAtlasGeneration == snapshot.FontAtlasGeneration)
                return _fontResources;

            if (_fontImage is not null)
            {
                _retiredResources.Add(_fontSampler!);
                _retiredResources.Add(_fontImageView!);
                _retiredResources.Add(_fontImage);
            }

            _fontImage = device.CreateImage(
                new GraphicsImageDescriptor(
                    snapshot.FontAtlasWidth,
                    snapshot.FontAtlasHeight,
                    GraphicsImageFormat.Rgba8Unorm,
                    1
                ),
                snapshot.FontAtlasRgba
            );

            _fontImageView = device.CreateImageView(_fontImage, new GraphicsImageViewDescriptor());
            _fontSampler   = device.CreateSampler(new GraphicsSamplerDescriptor(TextureFilter.Linear));

            _fontResources = new GraphicsResourceSet(
                new Dictionary<string, GraphicsTextureResource>(StringComparer.Ordinal)
                {
                    ["Albedo"] = new(_fontImage, _fontImageView, _fontSampler)
                }
            );

            _fontAtlasGeneration = snapshot.FontAtlasGeneration;

            _logger.Trace(LogCategory.Render, nameof(OverlayGpuResources),
                $"Font atlas rebuilt. Generation={_fontAtlasGeneration}"
            );

            return _fontResources;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PER-FRAME GEOMETRY BUFFERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Writes per-frame overlay vertex and index data into reusable host-visible GPU buffers
        ///     and returns the buffer binding for use in scissored draw commands.
        ///     Buffers grow when the current frame's data exceeds the existing capacity.
        ///     No staging transfer or GPU fence wait is performed.
        /// </summary>
        public GraphicsBufferBinding CreateFrameGeometry(
            GraphicsDevice       device,
            OverlayFrameSnapshot snapshot,
            ulong                frameId
            )
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ArgumentNullException.ThrowIfNull(device);
            ArgumentNullException.ThrowIfNull(snapshot);

            ReadOnlySpan<byte> vertexBytes = MemoryMarshal.AsBytes(snapshot.Vertices.Span);
            ReadOnlySpan<byte> indexBytes  = MemoryMarshal.AsBytes(snapshot.Indices.Span);

            ulong requiredVertex = (ulong)vertexBytes.Length;
            ulong requiredIndex  = (ulong)indexBytes.Length;

            ulong allocVertex = Math.Max(requiredVertex, InitialVertexCapacityBytes);
            ulong allocIndex  = Math.Max(requiredIndex, InitialIndexCapacityBytes);

            OverlayBufferPair pair = AcquireBufferPair(
                device,
                allocVertex,
                allocIndex
            );

            if (!vertexBytes.IsEmpty)
                device.WriteBuffer(pair.Vertex, vertexBytes);
            if (!indexBytes.IsEmpty)
                device.WriteBuffer(pair.Index, indexBytes);

            _activeFrameBuffers[frameId] = pair;

            return new GraphicsBufferBinding(
                pair.Vertex,
                pair.Index,
                OverlayVertexLayout
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE RESOLUTION
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsResourceSet? ResolveCommandResources(
            OverlayTextureHandle handle,
            GraphicsResourceSet  fontResources
            )
        {
            if (handle == OverlayTextureHandle.FontAtlas)
                return fontResources;

            _logger.Debug(LogCategory.Render, nameof(OverlayGpuResources),
                $"Overlay draw command references unregistered texture handle {handle.Value}; command skipped."
            );

            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME RETIREMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Returns the buffer pair for a completed frame to the pool for reuse.
        ///     Called from the frame completion handler on the render thread.
        /// </summary>
        public void RetireFrame(ulong frameId)
        {
            if (_activeFrameBuffers.Remove(frameId, out OverlayBufferPair? pair))
            {
                if (_bufferPool.Count < MaxPoolSize)
                    _bufferPool.Enqueue(pair);
                else
                    pair.Dispose();
            }

            if (_retiredResources.Count > 0)
            {
                foreach (IDisposable resource in _retiredResources)
                    resource.Dispose();
                _retiredResources.Clear();
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSAL
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;

            _fontSampler?.Dispose();
            _fontImageView?.Dispose();
            _fontImage?.Dispose();
            _fontResources = null;

            foreach (OverlayBufferPair pair in _activeFrameBuffers.Values)
                pair.Dispose();
            _activeFrameBuffers.Clear();

            while (_bufferPool.TryDequeue(out OverlayBufferPair? pooled))
                pooled.Dispose();

            foreach (IDisposable resource in _retiredResources)
                resource.Dispose();
            _retiredResources.Clear();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private OverlayBufferPair AcquireBufferPair(
            GraphicsDevice device,
            ulong          requiredVertexBytes,
            ulong          requiredIndexBytes
            )
        {
            if (!_bufferPool.TryDequeue(out OverlayBufferPair? pair))
            {
                GraphicsBuffer vertex = device.CreateBuffer(
                    new GraphicsBufferDescriptor(
                        requiredVertexBytes,
                        GraphicsBufferUsage.Vertex,
                        GraphicsBufferCpuAccess.Write,
                        GraphicsBufferUpdateMode.PerFrame,
                        GraphicsBufferMemoryPreference.HostVisiblePreferred
                    )
                );
                GraphicsBuffer index = device.CreateBuffer(
                    new GraphicsBufferDescriptor(
                        requiredIndexBytes,
                        GraphicsBufferUsage.Index,
                        GraphicsBufferCpuAccess.Write,
                        GraphicsBufferUpdateMode.PerFrame,
                        GraphicsBufferMemoryPreference.HostVisiblePreferred
                    )
                );

                return new OverlayBufferPair(vertex, index);
            }

            if (requiredVertexBytes > pair.VertexCapacityBytes)
            {
                pair.Vertex.Dispose();
                pair.Vertex = device.CreateBuffer(
                    new GraphicsBufferDescriptor(
                        requiredVertexBytes,
                        GraphicsBufferUsage.Vertex,
                        GraphicsBufferCpuAccess.Write,
                        GraphicsBufferUpdateMode.PerFrame,
                        GraphicsBufferMemoryPreference.HostVisiblePreferred
                    )
                );
                pair.VertexCapacityBytes = requiredVertexBytes;
            }

            if (requiredIndexBytes > pair.IndexCapacityBytes)
            {
                pair.Index.Dispose();
                pair.Index = device.CreateBuffer(
                    new GraphicsBufferDescriptor(
                        requiredIndexBytes,
                        GraphicsBufferUsage.Index,
                        GraphicsBufferCpuAccess.Write,
                        GraphicsBufferUpdateMode.PerFrame,
                        GraphicsBufferMemoryPreference.HostVisiblePreferred
                    )
                );
                pair.IndexCapacityBytes = requiredIndexBytes;
            }

            return pair;
        }
    }
}
