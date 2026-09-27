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
using System.Diagnostics;
using TKingEngine.Modules.Renderer.Queue;
using TKingEngine.Modules.Renderer.Submission;
using TKingEngine.Modules.Renderer.Pass.Context;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.ImGui;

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
        private RenderFrame? latestFrame;
        private readonly Dictionary<ulong, RenderFrame> inFlightFrames = new();

        private IEngineThreadingContext? threading;
        private IEngineDiagnosticsSink? diagnostics;
        private IImGuiFrameSource? imguiSource;
        private Func<IMesh, MeshData>? meshDataCapture;
        private Func<MeshData, GraphicsBinding>? meshBindingFactory;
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

        public void AttachImGuiFrameSource(IImGuiFrameSource source)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (imguiSource is not null)
                throw new InvalidOperationException("An ImGui frame source is already attached.");

            imguiSource = source;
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
            logger.Trace(LogCategory.Render, nameof(RendererManager),
                $"DIAGNOSTIC RENDER FRAME CREATED | Timestamp={Stopwatch.GetTimestamp()} | RenderFrameId={frame.RenderFrameId} | " +
                $"UpdateSequence={frame.UpdateSequence} | ResizeSequence={frame.Context.DiagnosticResizeSequence} | " +
                $"Width={frame.Context.Width} | Height={frame.Context.Height} | " +
                $"InFlightFrames={inFlightFrames.Count} | ManagedMemory={GC.GetTotalMemory(false)} | " +
                $"AllocatedBytes={GC.GetTotalAllocatedBytes(false)} | Gen0={GC.CollectionCount(0)} | " +
                $"Gen1={GC.CollectionCount(1)} | Gen2={GC.CollectionCount(2)} | " +
                $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}");

            FrameContext renderContext = frame.Context.CreateRenderContext();
            frame.MarkRecording();
            frame.SetState(RenderFrameState.Recording);

            foreach (RenderSubmission submission in frame.Submissions)
            {
                if (submission.UpdateSequence != frame.UpdateSequence)
                    throw new InvalidOperationException(
                        $"Render submission identity mismatch. Expected {frame.UpdateSequence}, received {submission.UpdateSequence}.");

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

            frame.SetState(RenderFrameState.Submitted);
            graphics.Submit(commands.Finish(frame.RenderFrameId));
            frame.MarkSubmitted();
            LogFrameDiagnostic(frame, "Submitted", 0);
            frame.SetState(RenderFrameState.InFlight);
            inFlightFrames.Add(frame.RenderFrameId, frame);
            queue.Clear();
            diagnostics?.PublishRender(
                checked((long)frame.RenderFrameId),
                Stopwatch.GetElapsedTime(frame.CreatedTimestamp).TotalMilliseconds,
                Stopwatch.GetElapsedTime(executeStart).TotalMilliseconds,
                queue.Objects.Count,
                inFlightFrames.Count,
                frame.Context.Width,
                frame.Context.Height);
        }

        private void RetireFrame(ulong frameId)
        {
            if (inFlightFrames.Remove(frameId, out RenderFrame? frame))
            {
                Interlocked.Increment(ref retiredFrameCount);
                frame.SetState(RenderFrameState.Retired);
                LogFrameDiagnostic(frame, "Retired", 0);
            }
        }

        private void LogFrameDiagnostic(RenderFrame frame, string stage, int queueDepth)
        {
            double age = Stopwatch.GetElapsedTime(frame.CreatedTimestamp).TotalMilliseconds;
            double? queueWait = frame.QueuedTimestamp is long queued
                ? (Stopwatch.GetElapsedTime(queued).TotalMilliseconds)
                : null;
            double? recordingAge = frame.RecordingTimestamp is long recording
                ? Stopwatch.GetElapsedTime(recording).TotalMilliseconds
                : null;
            logger.Trace(
                LogCategory.Render,
                nameof(RendererManager),
                 $"DIAGNOSTIC FRAME PIPELINE | RenderFrameId={frame.RenderFrameId} | Stage={stage} | QueueDepth={queueDepth} | " +
                 $"UpdateSequence={frame.Context.DiagnosticUpdateSequence} | InputSequence={frame.Context.DiagnosticInputSequence} | " +
                $"CameraViewHash={frame.Context.View.GetHashCode()} | " +
                $"AgeMs={age:F3} | QueueWaitMs={(queueWait?.ToString("F3") ?? "n/a")} | " +
                $"RecordingAgeMs={(recordingAge?.ToString("F3") ?? "n/a")} | " +
                 "MaximumQueueDepth=n/a | " +
                $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}");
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
