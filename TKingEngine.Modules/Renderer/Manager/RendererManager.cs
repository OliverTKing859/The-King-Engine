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
using TKingEngine.Graphics.Binding;

using TKingEngine.Mathematics.Albredo;
using System.Collections.ObjectModel;
using TKingEngine.Modules.Renderer.Queue;
using TKingEngine.Modules.Renderer.Submission;
using TKingEngine.Modules.Renderer.Pass.Context;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Renderer.Manager
{
    /// <summary>
    ///     Temporary render-loop adapter for the current graphics runtime path.
    /// </summary>
    /// <remarks>
    ///     Projects engine frame snapshots into the existing graphics frame contract.
    ///     This type is not the long-term renderer architecture and retains the legacy frame bridge only until command submission replaces it.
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
        private RenderFrameQueue? frames;

        private IEngineThreadingContext? threading;
        private Func<IMesh, MeshData>? meshDataCapture;
        private Func<MeshData, GraphicsBinding>? meshBindingFactory;
        private Func<ITexture, TextureRenderData>? textureDataCapture;
        private Func<IReadOnlyDictionary<string, TextureRenderData>, GraphicsResourceSet?>? materialResourceSetFactory;

        private bool isDisposed;
        private int renderObserved;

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
        }

        public void AttachThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this.threading is not null)
                throw new InvalidOperationException("A renderer threading context is already attached.");

            this.threading = threading;
            frames = new RenderFrameQueue(threading);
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
                material.Shader.Path,
                new ReadOnlyDictionary<string, TextureRenderData>(textureSnapshots),
                model);

            pendingSubmissions.Add(submission);
        }

        public void PrepareFrame(FrameContext frameContext)
        {
            threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentNullException.ThrowIfNull(frameContext);

            RenderSubmission[] frameSubmissions = pendingSubmissions
                .Select(submission => submission with { FrameId = frameContext.FrameId })
                .ToArray();
            pendingSubmissions.Clear();

            RenderFrame frame = new(
                FrameContextSnapshot.Capture(frameContext),
                frameSubmissions);

            FrameQueueWriteResult result = (frames
                ?? throw new InvalidOperationException("The render frame boundary is not attached."))
                .Write(frame);

            if (result == FrameQueueWriteResult.Stopping)
                throw new InvalidOperationException("The render frame boundary is stopping.");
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

        public void AttachMeshBindingFactory(Func<MeshData, GraphicsBinding> bindingFactory)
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
        public void Render(FrameContext frameContext)
        {
            threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (Interlocked.Exchange(ref renderObserved, 1) == 0)
                logger.Info(LogCategory.Render, nameof(RendererManager), "First RenderManager frame observed.");

            IGraphicsManager graphics = this.graphics
                ?? throw new InvalidOperationException("The renderer has no graphics manager.");

            if (meshBindingFactory is null)
                throw new InvalidOperationException("The renderer has no mesh binding factory.");

            RenderFrameQueue frames = this.frames
                ?? throw new InvalidOperationException("The render frame boundary is not attached.");

            if (!frames.TryRead(out RenderFrame? frame) || frame is null)
                throw new InvalidOperationException("The render frame boundary has no frame for the current render callback.");

            if (frame.FrameId != frameContext.FrameId)
                throw new InvalidOperationException(
                    $"Render frame identity mismatch. Expected {frameContext.FrameId}, received {frame.FrameId}.");

            FrameContext renderContext = frame.Context.CreateRenderContext();

            foreach (RenderSubmission submission in frame.Submissions)
            {
                if (submission.FrameId != frame.FrameId)
                    throw new InvalidOperationException(
                        $"Render submission identity mismatch. Expected {frame.FrameId}, received {submission.FrameId}.");

                GraphicsBinding binding = meshBindingFactory(submission.Mesh);

                if (submission.Textures.Count > 0)
                {
                    GraphicsResourceSet resourceSet = (materialResourceSetFactory
                        ?? throw new InvalidOperationException("A material resource set factory is not attached."))(submission.Textures)
                        ?? throw new InvalidOperationException("Material textures produced no graphics resource set.");

                    if (binding is GraphicsBufferBinding bufferBinding)
                        binding = bufferBinding with { Resources = resourceSet };
                }

                if (binding is GraphicsBufferBinding shaderBinding)
                    binding = shaderBinding with { ShaderPath = submission.ShaderPath };

                queue.Enqueue(binding, submission.Model);
            }

            var presenter = graphics.TryGetPresenter()
                ?? throw new InvalidOperationException("The renderer has no graphics presenter.");

            using GraphicsCommandEncoder commands = graphics.CreateCommandEncoder();

            using GraphicsRenderEncoder render = commands.BeginRender(presenter);

            RenderPassContext pass = new(renderContext, presenter, commands, render);

            foreach (RenderObject renderObject in queue.Objects)
            {
                GraphicsBufferBinding binding = renderObject.Binding as GraphicsBufferBinding
                    ?? throw new InvalidOperationException("The render object has no graphics buffer binding.");

                pass.Render.Draw(new GraphicsDrawCommand(
                    binding.VertexCount,
                    binding.IndexCount,
                    binding,
                    renderObject.Model,
                    renderContext.View,
                    renderContext.Projection,
                    renderContext.ViewProjection)
                );
            }

            render.Dispose();

            graphics.Submit(commands.Finish());

            queue.Clear();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (isDisposed)
                return;

            frames?.Complete();
            frames?.DiscardPending();
            pendingSubmissions.Clear();
            queue.Clear();
            graphics   = null;
            isDisposed = true;

            logger.Info(
                LogCategory.Render,
                nameof(RendererManager),
                "Renderer manager disposed."
            );
        }

    }
}
