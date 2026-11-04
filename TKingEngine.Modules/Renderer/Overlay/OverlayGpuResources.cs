using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Overlay;

using TKingEngine.Graphics.Binding.Buffer;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Pipeline;
using TKingEngine.Graphics.Resources;

using System.Runtime.InteropServices;

namespace TKingEngine.Modules.Renderer.Overlay
{
    /// <summary>
    ///     Owns and manages all GPU resources required for scissored draw rendering
    ///     produced from an <see cref="OverlayFrameSnapshot"/>.
    ///     Responsibilities include the font atlas image lifecycle, per-frame vertex/index
    ///     buffer allocation, and deferred disposal of retired GPU resources.
    /// </summary>
    internal sealed class OverlayGpuResources : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger _logger;

        private GraphicsImage?       _fontImage;
        private GraphicsImageView?   _fontImageView;
        private GraphicsSampler?     _fontSampler;
        private GraphicsResourceSet? _fontResources;
        private ulong                _fontAtlasGeneration;

        private readonly Dictionary<ulong, (GraphicsBuffer Vertex, GraphicsBuffer Index)> _frameBuffers = new();
        private readonly List<IDisposable> _retiredResources = [];

        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // OVERLAY VERTEX LAYOUT
        // ════════════════════════════════════════════════════════════════════════════════
        // Layout matches the packed overlay vertex structure: Position(2f) + UV(2f) + Color(u32) = 20 bytes.
        private static readonly GraphicsVertexLayout OverlayVertexLayout = new(
            [
                new MeshVertexElement("Position", 2, MeshVertexElementFormat.Float32,  0, 0),
                new MeshVertexElement("UV",       2, MeshVertexElementFormat.Float32,  8, 1),
                new MeshVertexElement("Color",    1, MeshVertexElementFormat.UInt32,  16, 2)
            ], 20);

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
        /// <summary>
        ///     Returns the current font atlas resource set, creating or recreating it
        ///     when the atlas generation has changed.
        /// </summary>
        public GraphicsResourceSet EnsureFontResources(GraphicsDevice device, OverlayFrameSnapshot snapshot)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ArgumentNullException.ThrowIfNull(device);
            ArgumentNullException.ThrowIfNull(snapshot);

            if (_fontResources is not null && _fontAtlasGeneration == snapshot.FontAtlasGeneration)
                return _fontResources;

            if (_fontImage is not null)
            {
                // Retire the old GPU resources; they cannot be destroyed until the GPU
                // finishes the last frame that referenced them.
                _retiredResources.Add(_fontSampler!);
                _retiredResources.Add(_fontImageView!);
                _retiredResources.Add(_fontImage);
            }

            _fontImage = device.CreateImage(
                new GraphicsImageDescriptor(
                    snapshot.FontAtlasWidth,
                    snapshot.FontAtlasHeight,
                    GraphicsImageFormat.Rgba8Unorm,
                    1),
                snapshot.FontAtlasRgba);

            _fontImageView = device.CreateImageView(new GraphicsImageViewDescriptor(_fontImage));

            _fontSampler = device.CreateSampler(new GraphicsSamplerDescriptor(TextureFilter.Linear));

            _fontResources = new GraphicsResourceSet(
                new Dictionary<string, GraphicsTextureResource>(StringComparer.Ordinal)
                {
                    ["Albedo"] = new(_fontImage, _fontImageView, _fontSampler)
                });

            _fontAtlasGeneration = snapshot.FontAtlasGeneration;

            _logger.Trace(LogCategory.Render, nameof(OverlayGpuResources),
                $"Font atlas rebuilt. Generation={_fontAtlasGeneration}");

            return _fontResources;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PER-FRAME GEOMETRY BUFFERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Uploads per-frame overlay vertex and index data to GPU buffers and returns
        ///     the buffer binding for use in scissored draw commands.
        /// </summary>
        public GraphicsBufferBinding CreateFrameGeometry(
            GraphicsDevice      device,
            OverlayFrameSnapshot snapshot,
            ulong                frameId)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ArgumentNullException.ThrowIfNull(device);
            ArgumentNullException.ThrowIfNull(snapshot);

            byte[] vertexBytes = MemoryMarshal.AsBytes(snapshot.Vertices.ToArray().AsSpan()).ToArray();
            byte[] indexBytes  = MemoryMarshal.AsBytes(snapshot.Indices.ToArray().AsSpan()).ToArray();

            GraphicsBuffer vertexBuffer = device.CreateBuffer(
                new GraphicsBufferDescriptor((ulong)vertexBytes.Length, GraphicsBufferKind.Vertex),
                vertexBytes);

            GraphicsBuffer indexBuffer = device.CreateBuffer(
                new GraphicsBufferDescriptor((ulong)indexBytes.Length, GraphicsBufferKind.Index),
                indexBytes);

            _frameBuffers[frameId] = (vertexBuffer, indexBuffer);

            return new GraphicsBufferBinding(vertexBuffer, indexBuffer, OverlayVertexLayout);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE RESOLUTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Resolves the resource set for a single overlay draw command.
        ///     Returns <c>null</c> for unrecognised texture handles; the caller should
        ///     skip the corresponding draw command.
        /// </summary>
        public GraphicsResourceSet? ResolveCommandResources(
            OverlayTextureHandle handle,
            GraphicsResourceSet  fontResources)
        {
            if (handle == OverlayTextureHandle.FontAtlas)
                return fontResources;

            _logger.Debug(LogCategory.Render, nameof(OverlayGpuResources),
                $"Overlay draw command references unregistered texture handle {handle.Value}; command skipped.");
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME RETIREMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Releases GPU buffers associated with a completed frame.
        ///     Called from the frame completion handler on the render thread.
        /// </summary>
        public void RetireFrame(ulong frameId)
        {
            if (_frameBuffers.Remove(frameId, out var buffers))
            {
                buffers.Vertex.Dispose();
                buffers.Index.Dispose();
            }

            // Flush any retired font-atlas resources accumulated during atlas regeneration.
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

            foreach (var (vertex, index) in _frameBuffers.Values)
            {
                vertex.Dispose();
                index.Dispose();
            }
            _frameBuffers.Clear();

            foreach (IDisposable resource in _retiredResources)
                resource.Dispose();
            _retiredResources.Clear();
        }
    }
}
