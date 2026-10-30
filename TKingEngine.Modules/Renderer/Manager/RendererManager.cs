using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Texture;

using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Modules.Mesh.Domain;
using TKingEngine.Modules.Texture.Domain;

using TKingEngine.Modules.Graphics.Manager;

using TKingEngine.Graphics.Commands;

using TKingEngine.Mathematics.Albredo;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using TKingEngine.Modules.Renderer.Queue;
using TKingEngine.Modules.Renderer.Submission;
using TKingEngine.Modules.Renderer.Pass.Context;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.Pipeline;
using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Graphics.Binding.Buffer;
using TKingEngine.Graphics.Commands.Encoder;
using TKingEngine.Graphics.Commands.Overlay;
using TKingEngine.Graphics.Commands.Encoder.Render;
using TKingEngine.Graphics.Commands.Draw;

namespace TKingEngine.Modules.Renderer.Manager
{
    /// <summary>
    ///     Render-loop adapter connecting engine frame snapshots to the graphics frame contract.
    /// </summary>
    /// <remarks>
    ///     Projects engine frame snapshots into the graphics frame contract.
    /// </remarks>
        internal sealed class RendererManager : IRendererManager
        {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger logger;

        private IGraphicsManager?    graphics;
        private readonly RenderQueue queue = new();
        private readonly List<RenderSubmission> pendingSubmissions = [];
        private RenderFrame? latestFrame;
        private readonly Dictionary<ulong, RenderFrame> inFlightFrames = new();

        private IEngineThreadingContext? threading;
        private IEngineDiagnosticsSink? diagnostics;
        private IOverlayFrameSource? overlaySource;
        private GraphicsImage? overlayFontImage;
        private GraphicsImageView? overlayFontImageView;
        private GraphicsSampler? overlayFontSampler;
        private GraphicsResourceSet? overlayFontResources;
        private ulong overlayFontGeneration;
        private readonly Dictionary<ulong, (GraphicsBuffer Vertex, GraphicsBuffer Index)> overlayFrameBuffers = new();
        private readonly List<IDisposable> retiredOverlayResources = [];
        private Func<IMesh, MeshData>? meshDataCapture;
        private Func<MeshData, GraphicsBufferBinding>? meshBindingFactory;
        private Func<ITexture, TextureRenderData>? textureDataCapture;
        private Func<IReadOnlyDictionary<string, TextureRenderData>, GraphicsResourceSet?>? materialResourceSetFactory;

        private bool isDisposed;
        private int isShuttingDown;
        private int renderObserved;
        private long createdFrameCount;
        private long retiredFrameCount;
        private ulong renderFrameId;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public RendererManager(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDERER CONFIGURATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void Attach(IGraphicsManager graphics)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentNullException.ThrowIfNull(graphics);

            if (this.graphics is not null)
                throw new InvalidOperationException("Graphics is already attached to the renderer.");

            this.graphics = graphics;
            graphics.BindFrameCompletionHandler(RetireFrame);
        }

        public void AttachThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this.threading is not null)
                throw new InvalidOperationException("A renderer threading context is already attached.");

            this.threading = threading;
        }

        public void AttachDiagnosticsSink(IEngineDiagnosticsSink sink)
        {
            ArgumentNullException.ThrowIfNull(sink);

            if (diagnostics is not null)
                throw new InvalidOperationException("A renderer diagnostics sink is already attached.");

            diagnostics = sink;
        }

        public void AttachOverlayFrameSource(IOverlayFrameSource source)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (overlaySource is not null)
                throw new InvalidOperationException("An overlay frame source is already attached.");

            overlaySource = source;
        }

        public void Enqueue(IMesh mesh, IMaterial material, Mat4x4<float> model)
        {
            threading?.RequireRole(ThreadRole.Game);
            ArgumentNullException.ThrowIfNull(mesh);
            ArgumentNullException.ThrowIfNull(material);

            MeshData meshData = (meshDataCapture
                ?? throw new InvalidOperationException("A mesh snapshot factory is not attached."))(mesh);
            var textureSnapshots = new Dictionary<string, TextureRenderData>(StringComparer.Ordinal);
            Func<ITexture, TextureRenderData> captureTexture = textureDataCapture
                ?? throw new InvalidOperationException("A texture snapshot factory is not attached.");

            foreach ((string slot, ITexture texture) in material.Textures)
                textureSnapshots.Add(slot, captureTexture(texture));

            RenderSubmission submission = new(
                meshData,
                new GraphicsShaderPipelineDescription(material.Shader.Path),
                new ReadOnlyDictionary<string, TextureRenderData>(textureSnapshots),
                model);

            pendingSubmissions.Add(submission);
        }

        public void PrepareFrame(FrameContext frameContext)
        {
            threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentNullException.ThrowIfNull(frameContext);

            if (Volatile.Read(ref isShuttingDown) != 0 || threading?.CancellationToken.IsCancellationRequested == true)
            {
                pendingSubmissions.Clear();
                logger.Debug(LogCategory.Render, nameof(RendererManager),
                    "Render Frame: Stopping; pending Game submissions were released.");
                return;
            }

            RenderSubmission[] frameSubmissions = pendingSubmissions
                .Select(submission => submission with { UpdateSequence = frameContext.UpdateSequence })
                .ToArray();
            pendingSubmissions.Clear();

            RenderFrame frame = new(
                FrameContextSnapshot.Capture(frameContext),
                frameSubmissions);
            Volatile.Write(ref latestFrame, frame);
            Interlocked.Increment(ref createdFrameCount);
        }

        public void AttachMaterialResourceSetFactory(
            Func<IReadOnlyDictionary<string, TextureRenderData>, GraphicsResourceSet?> factory)
        {
            ArgumentNullException.ThrowIfNull(factory);

            if (materialResourceSetFactory is not null)
                throw new InvalidOperationException("A material resource set factory is already attached.");

            materialResourceSetFactory = factory;
        }

        public void AttachMeshDataCapture(Func<IMesh, MeshData> capture)
        {
            ArgumentNullException.ThrowIfNull(capture);

            if (meshDataCapture is not null)
                throw new InvalidOperationException("A mesh snapshot factory is already attached.");

            meshDataCapture = capture;
        }

        public void AttachMeshBindingFactory(Func<MeshData, GraphicsBufferBinding> bindingFactory)
        {
            ArgumentNullException.ThrowIfNull(bindingFactory);

            if (meshBindingFactory is not null)
                throw new InvalidOperationException("A mesh binding factory is already attached.");

            meshBindingFactory = bindingFactory;
        }

        public void AttachTextureDataCapture(Func<ITexture, TextureRenderData> capture)
        {
            ArgumentNullException.ThrowIfNull(capture);

            if (textureDataCapture is not null)
                throw new InvalidOperationException("A texture snapshot factory is already attached.");

            textureDataCapture = capture;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME RENDERING
        // ════════════════════════════════════════════════════════════════════════════════
        public void Render()
        {
            threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(isDisposed, this);
            long executeStart = Stopwatch.GetTimestamp();

            if (Interlocked.Exchange(ref renderObserved, 1) == 0)
                logger.Trace(LogCategory.Render, nameof(RendererManager), "First RenderManager frame observed.");

            IGraphicsManager graphics = this.graphics
                ?? throw new InvalidOperationException("The renderer has no graphics manager.");

            if (meshBindingFactory is null)
                throw new InvalidOperationException("The renderer has no mesh binding factory.");

            RenderFrame? preparedFrame = Volatile.Read(ref latestFrame);
            if (preparedFrame is null)
            {
                logger.Debug(LogCategory.Render, nameof(RendererManager),
                    "Render Frame: No complete frame is currently available; render dispatch skipped.");
                return;
            }

            // Build a render-owned envelope for this opportunity. The Game-owned
            // latest snapshot is never mutated by the Render thread.
            RenderFrame frame = new(preparedFrame.Context, preparedFrame.Submissions)
            {
                RenderFrameId = ++renderFrameId
            };
            frame.SetState(RenderFrameState.Acquired);
            FrameContext renderContext = frame.Context.CreateRenderContext();
            frame.MarkRecording();
            frame.SetState(RenderFrameState.Recording);

            foreach (RenderSubmission submission in frame.Submissions)
            {
                if (submission.UpdateSequence != frame.UpdateSequence)
                    throw new InvalidOperationException(
                        $"Render submission identity mismatch. Expected {frame.UpdateSequence}, received {submission.UpdateSequence}.");

                GraphicsBufferBinding geometry = meshBindingFactory(submission.Mesh);
                GraphicsResourceSet? resources = null;

                if (submission.Textures.Count > 0)
                {
                    resources = (materialResourceSetFactory
                        ?? throw new InvalidOperationException("A material resource set factory is not attached."))(submission.Textures)
                        ?? throw new InvalidOperationException("Material textures produced no graphics resource set.");
                }

                queue.Enqueue(
                    geometry,
                    submission.Mesh.VertexCount,
                    submission.Mesh.IndexCount,
                    resources,
                    submission.Pipeline,
                    submission.Model);
            }

            var presenter = graphics.TryGetPresenter()
                ?? throw new InvalidOperationException("The renderer has no graphics presenter.");

            using GraphicsCommandEncoder commands = graphics.CreateCommandEncoder();

            using GraphicsRenderEncoder render = commands.BeginRender(presenter);

            RenderPassContext pass = new(renderContext, presenter, commands, render);

            foreach (RenderObject renderObject in queue.Objects)
            {
                pass.Render.Draw(new GraphicsDrawCommand(
                    renderObject.VertexCount,
                    renderObject.IndexCount,
                    renderObject.Geometry,
                    renderObject.Resources,
                    renderObject.Pipeline,
                    renderObject.Model,
                    renderContext.View,
                    renderContext.Projection)
                );
            }

            AppendOverlayCommands(frame, graphics, render);

            // Explicitly end the render section so the encoder transitions from Recording
            // to Ready before Finish() is called below. The using declaration on render
            // ensures cleanup on exception paths.
            render.Dispose();

            frame.SetState(RenderFrameState.Submitted);
            graphics.Submit(commands.Finish(frame.RenderFrameId));
            frame.MarkSubmitted();
            frame.SetState(RenderFrameState.InFlight);
            inFlightFrames.Add(frame.RenderFrameId, frame);
            int queueDepth = queue.Objects.Count;
            queue.Clear();
            diagnostics?.PublishRender(
                checked((long)frame.RenderFrameId),
                Stopwatch.GetElapsedTime(frame.CreatedTimestamp).TotalMilliseconds,
                Stopwatch.GetElapsedTime(executeStart).TotalMilliseconds,
                queueDepth,
                inFlightFrames.Count,
                frame.Context.Width,
                frame.Context.Height);
        }

        private void AppendOverlayCommands(RenderFrame frame, IGraphicsManager graphics, GraphicsRenderEncoder render)
        {
            OverlayFrameSnapshot? snapshot = overlaySource?.CurrentFrame;
            if (snapshot is null || snapshot.Commands.Count == 0 || snapshot.Vertices.Count == 0)
                return;

            GraphicsDevice device = graphics.TryGetDevice()
                ?? throw new InvalidOperationException("The overlay renderer requires an initialized graphics device.");
            EnsureOverlayFontResources(device, snapshot);

            byte[] vertexBytes = MemoryMarshal.AsBytes(snapshot.Vertices.ToArray().AsSpan()).ToArray();
            byte[] indexBytes = MemoryMarshal.AsBytes(snapshot.Indices.ToArray().AsSpan()).ToArray();
            GraphicsBuffer vertexBuffer = device.CreateBuffer(
                new GraphicsBufferDescriptor((ulong)vertexBytes.Length, GraphicsBufferKind.Vertex), vertexBytes);
            GraphicsBuffer indexBuffer = device.CreateBuffer(
                new GraphicsBufferDescriptor((ulong)indexBytes.Length, GraphicsBufferKind.Index), indexBytes);
            overlayFrameBuffers[frame.RenderFrameId] = (vertexBuffer, indexBuffer);
            GraphicsResourceSet fontResources = overlayFontResources
                ?? throw new InvalidOperationException("The overlay renderer requires initialized font resources.");

            GraphicsVertexLayout layout = new(
                [
                    new MeshVertexElement("Position", 2, MeshVertexElementFormat.Float32, 0, 0),
                    new MeshVertexElement("UV", 2, MeshVertexElementFormat.Float32, 8, 1),
                    new MeshVertexElement("Color", 1, MeshVertexElementFormat.UInt32, 16, 2)
                ], 20);
            GraphicsBufferBinding binding = new(vertexBuffer, indexBuffer, layout);
            GraphicsOverlayPipelineDescription pipeline = new("engine://shaders/imgui/imgui.vert");

            foreach (OverlayDrawCommand command in snapshot.Commands)
            {
                int x = Math.Max(0, (int)MathF.Floor(command.ClipRect.Left));
                int y = Math.Max(0, (int)MathF.Floor(command.ClipRect.Top));
                int right = Math.Min((int)snapshot.Width, (int)MathF.Ceiling(command.ClipRect.Right));
                int bottom = Math.Min((int)snapshot.Height, (int)MathF.Ceiling(command.ClipRect.Bottom));
                if (right <= x || bottom <= y)
                    continue;

                // Resolve the resource set for this specific draw command.
                // FontAtlas is the default; other handles are currently unsupported
                // and their commands are skipped rather than rendered incorrectly.
                GraphicsResourceSet? commandResources = ResolveOverlayCommandResources(
                    command.Texture, fontResources);
                if (commandResources is null)
                    continue;

                render.DrawOverlay(new GraphicsOverlayDrawCommand(
                    binding,
                    commandResources,
                    pipeline,
                    new GraphicsOverlayCommand(
                        checked((uint)command.ElementCount),
                        checked((uint)command.IndexOffset),
                        command.VertexOffset,
                        new GraphicsScissor(x, y, checked((uint)(right - x)), checked((uint)(bottom - y))),
                        GraphicsIndexFormat.UInt16)));
            }
        }

        /// <summary>
        ///     Resolves the graphics resource set for a single overlay draw command.
        ///     Returns the font-atlas resources for the standard font-atlas handle.
        ///     Returns <c>null</c> for unrecognized handles, causing the command to be skipped.
        /// </summary>
        private GraphicsResourceSet? ResolveOverlayCommandResources(
            OverlayTextureHandle handle,
            GraphicsResourceSet fontResources)
        {
            if (handle == OverlayTextureHandle.FontAtlas)
                return fontResources;

            // Non-font-atlas handles are not yet supported. Returning null causes the
            // caller to skip the command rather than rendering with the wrong texture.
            // When overlay texture registration is added, this method will consult
            // the registered texture table before falling back to null.
            logger.Debug(LogCategory.Render, nameof(RendererManager),
                $"Overlay draw command references unregistered texture handle {handle.Value}; command skipped.");
            return null;
        }

        private void EnsureOverlayFontResources(GraphicsDevice device, OverlayFrameSnapshot snapshot)
        {
            if (overlayFontResources is not null && overlayFontGeneration == snapshot.FontAtlasGeneration)
                return;

            if (overlayFontImage is not null)
            {
                retiredOverlayResources.Add(overlayFontSampler!);
                retiredOverlayResources.Add(overlayFontImageView!);
                retiredOverlayResources.Add(overlayFontImage);
            }

            overlayFontImage = device.CreateImage(new GraphicsImageDescriptor(
                snapshot.FontAtlasWidth, snapshot.FontAtlasHeight, GraphicsImageFormat.Rgba8Unorm, 1),
                snapshot.FontAtlasRgba);
            overlayFontImageView = device.CreateImageView(new GraphicsImageViewDescriptor(overlayFontImage));
            overlayFontSampler = device.CreateSampler(new GraphicsSamplerDescriptor(
                TKingEngine.API.Module.Texture.TextureFilter.Linear));
            overlayFontResources = new GraphicsResourceSet(
                new Dictionary<string, GraphicsTextureResource>(StringComparer.Ordinal)
                {
                    ["Albedo"] = new(overlayFontImage, overlayFontImageView, overlayFontSampler)
                });
            overlayFontGeneration = snapshot.FontAtlasGeneration;
        }

        private void RetireFrame(ulong frameId)
        {
            if (inFlightFrames.Remove(frameId, out RenderFrame? frame))
            {
                Interlocked.Increment(ref retiredFrameCount);
                frame.SetState(RenderFrameState.Retired);
            }
            if (overlayFrameBuffers.Remove(frameId, out var overlayBuffers))
            {
                overlayBuffers.Vertex.Dispose();
                overlayBuffers.Index.Dispose();
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Shutdown()
        {
            if (Interlocked.Exchange(ref isShuttingDown, 1) != 0)
                return;

        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            pendingSubmissions.Clear();
            Volatile.Write(ref latestFrame, null);
            graphics?.TryGetDevice()?.WaitIdle();
            foreach (RenderFrame frame in inFlightFrames.Values)
                frame.SetState(RenderFrameState.Retired);
            inFlightFrames.Clear();
            queue.Clear();
            overlayFontSampler?.Dispose();
            overlayFontImageView?.Dispose();
            overlayFontImage?.Dispose();
            foreach (var (vertex, index) in overlayFrameBuffers.Values)
            {
                vertex.Dispose();
                index.Dispose();
            }
            overlayFrameBuffers.Clear();
            foreach (IDisposable resource in retiredOverlayResources)
                resource.Dispose();
            retiredOverlayResources.Clear();
            graphics   = null;
            isDisposed = true;

            logger.Trace(
                LogCategory.Render,
                nameof(RendererManager),
                $"Renderer manager disposed | CreatedFrameCount={Volatile.Read(ref createdFrameCount)} | " +
                $"RetiredFrameCount={Volatile.Read(ref retiredFrameCount)} | PendingFrameCount={inFlightFrames.Count}"
            );
        }

    }
}
