using System.Diagnostics;
using System.Runtime.InteropServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;

using TKingEngine.Mathematics.Albredo;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Mesh.Data;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Internal.Texture.Data;

using TKingEngine.Modules.Graphics.Contracts;
using TKingEngine.Modules.Renderer.Overlay;
using TKingEngine.Modules.Renderer.Pass.Context;
using TKingEngine.Modules.Renderer.Queue;
using TKingEngine.Modules.Renderer.Submission;

using TKingEngine.Neutral.Graphics.Binding.Buffer;
using TKingEngine.Neutral.Graphics.Binding.Resource;
using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Commands.Draw;
using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Commands.Encoder.Render;
using TKingEngine.Neutral.Graphics.Pipeline;
using TKingEngine.Neutral.Graphics.Primitives;
using TKingEngine.Neutral.Graphics.Resources;
using TKingEngine.Neutral.Graphics.Shader;
using TKingEngine.Neutral.Graphics.Shader.Binding;
using TKingEngine.Neutral.Graphics.Shader.Pipeline;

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
        private readonly ILogger _logger;

        // ═══ Reused every render frame — the overlay always uses the same pipeline.
        private static readonly GraphicsBlendedPipelineDescription OverlayPipeline =
            new("engine://shaders/imgui/imgui.vert");

        // ═══ Shader path → pipeline description cache; avoids allocating a new description per Enqueue.
        private readonly Dictionary<string, GraphicsPipelineDescription> _pipelineCache =
            new(StringComparer.Ordinal);

        // ═══ Reuse immutable texture snapshots while a material's texture state is unchanged.
        private readonly Dictionary<IMaterial, MaterialTextureSnapshot> _materialTextureSnapshots =
            new(ReferenceEqualityComparer.Instance);

        private          IGraphicsManager?              _graphics;
        private readonly RenderQueue                    _queue = new();
        private readonly List<RenderSubmission>         _pendingSubmissions = [];
        private          RenderFrame?                   _latestFrame;
        private readonly Dictionary<ulong, RenderFrame> _inFlightFrames = new();

        private IEngineThreadingContext?                                                    _threading;
        private IEngineDiagnosticsSink?                                                     _diagnostics;
        private IOverlayFrameSource?                                                        _overlaySource;
        private OverlayGpuResources?                                                        _overlayGpuResources;
        private Func<IMesh, MeshData>?                                                      _meshDataCapture;
        private Func<MeshData, GraphicsBufferBinding>?                                      _meshBindingFactory;
        private Func<ITexture, TextureRenderData>?                                          _textureDataCapture;
        private Func<IReadOnlyDictionary<string, TextureRenderData>, GraphicsResourceSet?>? _materialResourceSetFactory;
        private Func<string, ShaderStage, CompiledShaderArtifact>?                          _shaderArtifactResolver;
        private Func<ShaderArtifactId, CompiledShaderArtifact?>?                            _shaderArtifactIdResolver;
        private Func<bool>?                                                                 _vertexDebugSource;
        private Func<bool>?                                                                 _indexDebugSource;
        private Func<bool>?                                                                 _textureStateSource;

        // ═══ F10 index markers share one procedural quad pipeline.
        private static readonly GraphicsShaderPipelineDescription MarkerPipeline =
            new("engine://shaders/ddebug/markers.vert");

        private static readonly GraphicsShaderPipelineDescription TriangleEdgePipeline =
            new("engine://shaders/ddebug/triangle-edges.vert");

        private static readonly GraphicsVertexLayout MarkerInstanceLayout =
            new(
                new[] { new MeshVertexElement(
                    "POSITION",
                    3,
                    MeshVertexElementFormat.Float32,
                    0,
                    0
                ) },
                3 * sizeof(float),
                GraphicsVertexInputRate.Instance
            );

        private static readonly GraphicsVertexLayout PositionLayout =
            new(
                new[] { new MeshVertexElement(
                    "POSITION",
                    3,
                    MeshVertexElementFormat.Float32,
                    0,
                    0
                ) },
                3 * sizeof(float)
            );

        private const uint MarkerQuadVertexCount = 6;

        // ═══ Marker instance buffers are built once per mesh and reused for every frame.
        private readonly Dictionary<MeshData, MarkerInstanceBuffers> _markerInstanceBuffers = new();
        // ═══ F8-off scene pipeline: same mesh transforms, no descriptor or texture sampling.
        private static readonly GraphicsShaderPipelineDescription UntexturedPipeline =
            new("engine://shaders/untextured/untextured.vert");

        private bool  _isDisposed;
        private int   _isShuttingDown;
        private int   _renderObserved;
        private long  _createdFrameCount;
        private long  _retiredFrameCount;
        private ulong _renderFrameId;

        // ═══ Render-thread-only frame tracking — no synchronization needed.
        private ulong _lastRenderedUpdateSequence;
        private bool  _hasRenderedFrame;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public bool RequiresRenderDisposal
            => Volatile.Read(ref _renderObserved) != 0
                || _overlayGpuResources is not null
                || _markerInstanceBuffers.Count > 0;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public RendererManager(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this._logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDERER CONFIGURATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void Attach(IGraphicsManager graphics)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ArgumentNullException.ThrowIfNull(graphics);

            if (this._graphics is not null)
                throw new InvalidOperationException(
                    "Graphics is already attached to the renderer."
                );

            this._graphics = graphics;
            graphics.BindFrameCompletionHandler(RetireFrame);
        }

        public void AttachThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this._threading is not null)
                throw new InvalidOperationException(
                    "A renderer threading context is already attached."
                );

            this._threading = threading;
        }

        public void AttachDiagnosticsSink(IEngineDiagnosticsSink sink)
        {
            ArgumentNullException.ThrowIfNull(sink);

            if (_diagnostics is not null)
                throw new InvalidOperationException(
                    "A renderer diagnostics sink is already attached."
                );

            _diagnostics = sink;
        }

        public void AttachOverlayFrameSource(IOverlayFrameSource source)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (_overlaySource is not null)
                throw new InvalidOperationException(
                    "An overlay frame source is already attached."
                );

            _overlaySource = source;
        }

        public void Enqueue(
            IMesh         mesh,
            IMaterial     material,
            Mat4x4<float> model
        )
        {
            _threading?.RequireRole(ThreadRole.Game);

            ArgumentNullException.ThrowIfNull(mesh);
            ArgumentNullException.ThrowIfNull(material);

            MeshData meshData = (_meshDataCapture
                ?? throw new InvalidOperationException(
                    "A mesh snapshot factory is not attached."
                ))(mesh);
            IReadOnlyDictionary<string, TextureRenderData> textureSnapshots =
                CaptureTextureSnapshots(material);

            // ═══ The path is retained only as a compatibility lookup key. The contract
            // ═══ itself is identified by the resolved artifact identities.
            IShaderProgram? programSelection = material.Variant?.Program ?? material.Program;
            bool hasGraphicsStages = programSelection?.Stages.TryGetValue(ShaderStageKind.Vertex, out ShaderStageSource? vertexSource) == true
                && programSelection.Stages.ContainsKey(ShaderStageKind.Fragment);
            if (programSelection is not null && !hasGraphicsStages)
                programSelection = null;

            string shaderPath = programSelection?.Stages.TryGetValue(ShaderStageKind.Vertex, out vertexSource) == true
                ? vertexSource.Path
                : material.Shader.Path;

            string cacheKey = programSelection is not null
                ? $"program:{programSelection.Id}|program-fingerprint:{programSelection.CompositionFingerprint}|variant:{material.Variant?.Id}|variant-fingerprint:{material.Variant?.CompositionFingerprint}|textures:{textureSnapshots.Count > 0}"
                : $"{shaderPath}|textures:{textureSnapshots.Count > 0}";

            if (!_pipelineCache.TryGetValue(cacheKey, out GraphicsPipelineDescription? pipeline))
            {
                pipeline = programSelection is not null
                    ? CreateContractPipeline(
                        programSelection,
                        material.Variant,
                        textureSnapshots.Count > 0
                    )
                    : _shaderArtifactResolver is null
                    ? new GraphicsShaderPipelineDescription(shaderPath)
                    : CreateContractPipeline(shaderPath, textureSnapshots.Count > 0);
                _pipelineCache[cacheKey] = pipeline;
            }

            // ═══ Dictionary<,> implements IReadOnlyDictionary<,> — no ReadOnlyDictionary wrapper needed.
            RenderSubmission submission = new(meshData, pipeline, textureSnapshots, model);

            _pendingSubmissions.Add(submission);
        }

        public void PrepareFrame(FrameContext frameContext)
        {
            _threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ArgumentNullException.ThrowIfNull(frameContext);

            if (Volatile.Read(ref _isShuttingDown) != 0 || _threading?.CancellationToken.IsCancellationRequested == true)
            {
                _pendingSubmissions.Clear();
                _logger.Debug(LogCategory.Render, nameof(RendererManager),
                    "Render Frame: Stopping; pending Game submissions were released."
                );

                return;
            }

            var frameSubmissions = new RenderSubmission[_pendingSubmissions.Count];
            ulong updateSeq = frameContext.UpdateSequence;
            for (int i = 0; i < _pendingSubmissions.Count; i++)
            {
                RenderSubmission submission = _pendingSubmissions[i];
                submission.UpdateSequence = updateSeq;
                frameSubmissions[i] = submission;
            }
            _pendingSubmissions.Clear();

            // ═══ Pass as array directly — T[] implements IReadOnlyList<T> and RenderFrame
            // ═══ stores it without copying; no ReadOnlyCollection wrapper needed.
            RenderFrame frame = new(
                FrameContextSnapshot.Capture(frameContext),
                frameSubmissions
            );

            Volatile.Write(ref _latestFrame, frame);
            Interlocked.Increment(ref _createdFrameCount);
        }

        public void AttachMaterialResourceSetFactory(
            Func<IReadOnlyDictionary<string, TextureRenderData>, GraphicsResourceSet?> factory
        )
        {
            ArgumentNullException.ThrowIfNull(factory);

            if (_materialResourceSetFactory is not null)
                throw new InvalidOperationException(
                    "A material resource set factory is already attached."
                );

            _materialResourceSetFactory = factory;
        }

        public void AttachShaderArtifactResolver(Func<string, ShaderStage, CompiledShaderArtifact> resolver)
        {
            ArgumentNullException.ThrowIfNull(resolver);
            if (_shaderArtifactResolver is not null)
                throw new InvalidOperationException(
                    "A shader artifact resolver is already attached."
                );

            _shaderArtifactResolver = resolver;
        }

        public void AttachShaderArtifactIdResolver(Func<ShaderArtifactId, CompiledShaderArtifact?> resolver)
        {
            ArgumentNullException.ThrowIfNull(resolver);
            if (_shaderArtifactIdResolver is not null)
                throw new InvalidOperationException(
                    "A shader artifact identity resolver is already attached."
                );

            _shaderArtifactIdResolver = resolver;
        }

        public void AttachVertexDebugSource(Func<bool> source)
        {
            ArgumentNullException.ThrowIfNull(source);
            if (_vertexDebugSource is not null)
                throw new InvalidOperationException(
                    "A vertex debug source is already attached."
                );

            _vertexDebugSource = source;
        }

        public void AttachIndexDebugSource(Func<bool> source)
        {
            ArgumentNullException.ThrowIfNull(source);
            if (_indexDebugSource is not null)
                throw new InvalidOperationException(
                    "An index debug source is already attached."
                );

            _indexDebugSource = source;
        }

        public void AttachTextureStateSource(Func<bool> source)
        {
            ArgumentNullException.ThrowIfNull(source);
            if (_textureStateSource is not null)
                throw new InvalidOperationException(
                    "A texture state source is already attached."
                );

            _textureStateSource = source;
        }

        public void AttachMeshDataCapture(Func<IMesh, MeshData> capture)
        {
            ArgumentNullException.ThrowIfNull(capture);

            if (_meshDataCapture is not null)
                throw new InvalidOperationException(
                    "A mesh snapshot factory is already attached."
                );

            _meshDataCapture = capture;
        }

        public void AttachMeshBindingFactory(Func<MeshData, GraphicsBufferBinding> bindingFactory)
        {
            ArgumentNullException.ThrowIfNull(bindingFactory);

            if (_meshBindingFactory is not null)
                throw new InvalidOperationException(
                    "A mesh binding factory is already attached."
                );

            _meshBindingFactory = bindingFactory;
        }

        public void AttachTextureDataCapture(Func<ITexture, TextureRenderData> capture)
        {
            ArgumentNullException.ThrowIfNull(capture);

            if (_textureDataCapture is not null)
                throw new InvalidOperationException(
                    "A texture snapshot factory is already attached."
                );

            _textureDataCapture = capture;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME RENDERING
        // ════════════════════════════════════════════════════════════════════════════════
        public void Render()
        {
            _threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            long executeStart = Stopwatch.GetTimestamp();

            if (Interlocked.Exchange(ref _renderObserved, 1) == 0)
                _logger.Trace(
                    LogCategory.Render,
                    nameof(RendererManager),
                    "First RenderManager frame observed."
                );

            IGraphicsManager graphics = this._graphics
                ?? throw new InvalidOperationException(
                    "The renderer has no graphics manager."
                );

            if (_meshBindingFactory is null)
                throw new InvalidOperationException(
                    "The renderer has no mesh binding factory."
                );

            RenderFrame? preparedFrame = Volatile.Read(ref _latestFrame);
            if (preparedFrame is null)
            {
                _logger.Debug(LogCategory.Render, nameof(RendererManager),
                    "Render Frame: No complete frame is currently available; render dispatch skipped."
                );

                return;
            }

            long preparedTimestamp = preparedFrame.CreatedTimestamp;
            long readTimestamp = Stopwatch.GetTimestamp();

            ulong currentSeq = preparedFrame.Context.UpdateSequence;
            bool isRepeat = _hasRenderedFrame && currentSeq == _lastRenderedUpdateSequence;
            long skippedCount = (_hasRenderedFrame && !isRepeat && currentSeq > _lastRenderedUpdateSequence)
                ? (long)(currentSeq - _lastRenderedUpdateSequence - 1)
                : 0L;
            _hasRenderedFrame = true;
            _lastRenderedUpdateSequence = currentSeq;

            double actualFrameAgeMs = Stopwatch.GetElapsedTime(preparedTimestamp, readTimestamp).TotalMilliseconds;
            double handoffLatencyMs = isRepeat ? double.NaN : actualFrameAgeMs;

            // ═══ Build a render-owned envelope for this opportunity. The Game-owned
            // ═══ latest snapshot is never mutated by the Render thread.
            RenderFrame frame = new(preparedFrame.Context, preparedFrame.Submissions)
            {
                RenderFrameId = ++_renderFrameId
            };

            frame.SetState(RenderFrameState.Acquired);

            FrameContext renderContext = frame.Context.CreateRenderContext();
            frame.MarkRecording();
            frame.SetState(RenderFrameState.Recording);

            var frameMeshes = new List<MeshData>(frame.Submissions.Count);

            foreach (RenderSubmission submission in frame.Submissions)
            {
                if (submission.UpdateSequence != frame.UpdateSequence)
                    throw new InvalidOperationException(
                        $"Render submission identity mismatch. Expected {frame.UpdateSequence}, received {submission.UpdateSequence}."
                    );

                GraphicsBufferBinding geometry = _meshBindingFactory(submission.Mesh);
                GraphicsResourceSet? resources = null;

                if (submission.Textures.Count > 0)
                {
                    resources = (_materialResourceSetFactory
                        ?? throw new InvalidOperationException(
                            "A material resource set factory is not attached."
                        ))(submission.Textures)
                        ?? throw new InvalidOperationException(
                            "Material textures produced no graphics resource set."
                        );
                }

                _queue.Enqueue(
                    geometry,
                    submission.Mesh.VertexCount,
                    submission.Mesh.IndexCount,
                    resources,
                    submission.Pipeline,
                    submission.Model
                );

                frameMeshes.Add(submission.Mesh);
            }

            var presenter = graphics.TryGetPresenter()
                ?? throw new InvalidOperationException(
                    "The renderer has no graphics presenter."
                );

            using GraphicsCommandEncoder commands = graphics.CreateCommandEncoder();

            using GraphicsRenderEncoder render = commands.BeginRender(presenter);

            RenderPassContext pass = new(renderContext, presenter, commands, render);

            bool verticesEnabled = _vertexDebugSource?.Invoke() == true;
            bool indicesEnabled = _indexDebugSource?.Invoke() == true;
            bool texturesEnabled = _textureStateSource?.Invoke() ?? true;

            foreach (RenderObject renderObject in _queue.Objects)
            {
                pass.Render.Draw(new GraphicsDrawCommand(
                    renderObject.VertexCount,
                    renderObject.IndexCount,
                    renderObject.Geometry,
                    texturesEnabled ? renderObject.Resources : null,
                    texturesEnabled ? renderObject.Pipeline : UntexturedPipeline,
                    renderObject.Model,
                    renderContext.View,
                    renderContext.Projection
                    )
                );
            }

            // ═══ Draw overlays after the filled meshes so F9 edges stay visible over the scene.
            for (int renderObjectIndex = 0; renderObjectIndex < _queue.Objects.Count; renderObjectIndex++)
            {
                RenderObject renderObject = _queue.Objects[renderObjectIndex];
                MeshData renderMesh = frameMeshes[renderObjectIndex];

                // ═══ F9: draw the actual edges of each triangle, not vertex markers.
                if (verticesEnabled)
                {
                    DrawTriangleEdges(
                        pass,
                        graphics,
                        renderObject,
                        renderMesh,
                        renderContext
                    );
                }

                // ═══ F10: one marker per index entry, resolved through the index buffer.
                if (indicesEnabled)
                {
                    DrawMarkerInstances(
                        pass,
                        graphics,
                        renderObject,
                        renderMesh,
                        renderContext,
                        renderMesh.IndexCount
                    );
                }
            }

            AppendOverlayCommands(
                frame,
                graphics,
                render
            );

            // ═══ Explicitly end the render section so the encoder transitions from Recording
            // ═══ to Ready before Finish() is called below. The using declaration on render
            // ═══ ensures cleanup on exception paths.
            render.Dispose();

            frame.SetState(RenderFrameState.Submitted);
            graphics.Submit(commands.Finish(frame.RenderFrameId));

            frame.MarkSubmitted();
            frame.SetState(RenderFrameState.InFlight);
            _inFlightFrames.Add(frame.RenderFrameId, frame);

            int queueDepth = _queue.Objects.Count;
            long totalVertexCount = 0;
            long totalIndexCount  = 0;
            foreach (RenderObject obj in _queue.Objects)
            {
                totalVertexCount += obj.VertexCount;
                totalIndexCount  += obj.IndexCount;
            }
            _queue.Clear();
            _diagnostics?.PublishRender(
                checked((long)frame.RenderFrameId),
                actualFrameAgeMs,
                Stopwatch.GetElapsedTime(executeStart).TotalMilliseconds,
                queueDepth,
                _inFlightFrames.Count,
                frame.Context.Width,
                frame.Context.Height,
                isRepeat,
                skippedCount,
                handoffLatencyMs,
                totalVertexCount,
                totalIndexCount
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Shutdown()
        {
            if (Interlocked.Exchange(ref _isShuttingDown, 1) != 0)
                return;
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            if (RequiresRenderDisposal)
                _threading?.RequireRole(ThreadRole.Render);

            _pendingSubmissions.Clear();
            _materialTextureSnapshots.Clear();
            Volatile.Write(ref _latestFrame, null);
            if (RequiresRenderDisposal)
                _graphics?.TryGetDevice()?.WaitIdle();
            foreach (RenderFrame frame in _inFlightFrames.Values)
                frame.SetState(RenderFrameState.Retired);
            _inFlightFrames.Clear();
            _queue.Clear();
            _overlayGpuResources?.Dispose();
            _overlayGpuResources = null;

            foreach (MarkerInstanceBuffers buffers in _markerInstanceBuffers.Values)
            {
                buffers.IndexMarkers?.Dispose();
                buffers.TriangleEdges?.Dispose();
            }
            _markerInstanceBuffers.Clear();
            _graphics   = null;
            _isDisposed = true;

            _logger.Trace(
                LogCategory.Render,
                nameof(RendererManager),
                $"Renderer manager disposed | CreatedFrameCount={Volatile.Read(ref _createdFrameCount)} | " +
                $"RetiredFrameCount={Volatile.Read(ref _retiredFrameCount)} | PendingFrameCount={_inFlightFrames.Count}"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private IReadOnlyDictionary<string, TextureRenderData> CaptureTextureSnapshots(IMaterial material)
        {
            IReadOnlyDictionary<string, ITexture> textures = material.Textures;
            IReadOnlyDictionary<string, TextureSamplerSettings> sampling = material.TextureSampling;

            if (_materialTextureSnapshots.TryGetValue(material, out MaterialTextureSnapshot? cached)
                && cached.Matches(textures, sampling))
                return cached.RenderTextures;

            Func<ITexture, TextureRenderData> captureTexture = _textureDataCapture
                ?? throw new InvalidOperationException(
                    "A texture snapshot factory is not attached."
                );

            var renderTextures = new Dictionary<string, TextureRenderData>(
                textures.Count,
                StringComparer.Ordinal
            );
            foreach ((string slot, ITexture texture) in textures)
            {
                TextureRenderData captured = captureTexture(texture);
                if (sampling.TryGetValue(slot, out TextureSamplerSettings? slotSettings))
                    captured = captured with { Settings = slotSettings };
                renderTextures.Add(slot, captured);
            }

            var snapshot = new MaterialTextureSnapshot(textures, renderTextures);
            _materialTextureSnapshots[material] = snapshot;

            return renderTextures;
        }

        private GraphicsPipelineDescription CreateContractPipeline(string shaderPath, bool hasTextures)
        {
            Func<string, ShaderStage, CompiledShaderArtifact> resolver = _shaderArtifactResolver
                ?? throw new InvalidOperationException(
                    "A shader artifact resolver is not attached."
                );
            CompiledShaderArtifact vertex = resolver(shaderPath, ShaderStage.Vertex);
            string fragmentPath = shaderPath.EndsWith(".vert", StringComparison.OrdinalIgnoreCase)
                ? $"{shaderPath[..^5]}.frag"
                : shaderPath;
            CompiledShaderArtifact fragment = resolver(fragmentPath, ShaderStage.Fragment);

            GraphicsResourceBindingDescription[] bindings = hasTextures
                ? new[]
                {
                    new GraphicsResourceBindingDescription(
                        new GraphicsResourceBindingKey(0, 0),
                        GraphicsResourceKind.CombinedImageSampler,
                        new[] { ShaderStage.Fragment }
                    )
                }
                : Array.Empty<GraphicsResourceBindingDescription>();
            var resources = new GraphicsResourceLayoutDescription(
                bindings,
                new[]
                {
                    new GraphicsPushConstantRequirement(
                        0,
                        208,
                        new HashSet<ShaderStage> { ShaderStage.Vertex }
                    )
                },
                logicalSet: 0
            );
            var layout = new PipelineLayoutDescription(new[] { resources });
            string composition = $"sha256:{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes($"{vertex.Id.Value}\0{fragment.Id.Value}")
            )
            ).ToLowerInvariant()}";

            return new GraphicsPipelineContractDescription(
                new GraphicsProgramReference(new ShaderProgramDomainId($"runtime:{composition}"), composition),
                layout,
                new[]
                {
                    new GraphicsShaderModuleDescription(
                        vertex.Id,
                        vertex.Format,
                        vertex.Stage,
                        vertex.EntryPoint
                    ),
                    new GraphicsShaderModuleDescription(
                        fragment.Id,
                        fragment.Format,
                        fragment.Stage,
                        fragment.EntryPoint
                    )
                }
            );
        }

        private GraphicsPipelineDescription CreateContractPipeline(
            IShaderProgram         program,
            IShaderProgramVariant? variant,
            bool                   hasTextures
        )
        {
            Func<string, ShaderStage, CompiledShaderArtifact> resolver = _shaderArtifactResolver
                ?? throw new InvalidOperationException(
                    "A shader artifact resolver is not attached."
                );
            if (!program.Stages.TryGetValue(ShaderStageKind.Vertex, out ShaderStageSource? vertexSource)
                || !program.Stages.TryGetValue(ShaderStageKind.Fragment, out ShaderStageSource? fragmentSource))
                throw new InvalidOperationException(
                    $"Graphics program '{program.Id}' requires vertex and fragment stages."
                );

            CompiledShaderArtifact vertex = ResolveArtifact(
                program,
                variant,
                ShaderStageKind.Vertex,
                vertexSource.Path,
                ShaderStage.Vertex,
                resolver
            );

            CompiledShaderArtifact fragment = ResolveArtifact(
                program,
                variant,
                ShaderStageKind.Fragment,
                fragmentSource.Path,
                ShaderStage.Fragment,
                resolver
            );

            GraphicsResourceBindingDescription[] bindings = hasTextures
                ? new[] { new GraphicsResourceBindingDescription(
                    new GraphicsResourceBindingKey(0, 0), GraphicsResourceKind.CombinedImageSampler,
                    new[] { ShaderStage.Fragment }
                ) }
                : Array.Empty<GraphicsResourceBindingDescription>();
            var resources = new GraphicsResourceLayoutDescription(
                bindings,
                new[] { new GraphicsPushConstantRequirement(
                    0,
                    208,
                    new HashSet<ShaderStage> { ShaderStage.Vertex }
                ) },
                logicalSet: 0
            );

            var layout = new PipelineLayoutDescription(new[] { resources });
            string composition = $"program:{program.Id.Value}|variant:{program.Kind}|vertex:{vertex.Id}|fragment:{fragment.Id}";

            return new GraphicsPipelineContractDescription(
                new GraphicsProgramReference(new ShaderProgramDomainId(program.Id.Value), composition),
                layout,
                new[]
                {
                    new GraphicsShaderModuleDescription(
                        vertex.Id,
                        vertex.Format,
                        vertex.Stage,
                        vertexSource.EntryPoint
                    ),

                    new GraphicsShaderModuleDescription(
                        fragment.Id,
                        fragment.Format,
                        fragment.Stage,
                        fragmentSource.EntryPoint
                    )
                }
            );
        }

        private CompiledShaderArtifact ResolveArtifact(
            IShaderProgram                                    program,
            IShaderProgramVariant?                            variant,
            ShaderStageKind                                   stage,
            string                                            path,
            ShaderStage                                       internalStage,
            Func<string, ShaderStage, CompiledShaderArtifact> pathResolver
        )
        {
            string? artifactId = variant is IShaderRuntimeArtifactView runtimeVariant
                && runtimeVariant.RuntimeArtifactIds.TryGetValue(stage, out string? variantArtifact)
                ? variantArtifact
                : program is IShaderRuntimeArtifactView runtimeProgram
                    && runtimeProgram.RuntimeArtifactIds.TryGetValue(stage, out string? programArtifact)
                        ? programArtifact
                        : null;
            if (artifactId is not null)
                return _shaderArtifactIdResolver?.Invoke(new ShaderArtifactId(artifactId))
                    ?? throw new InvalidOperationException(
                        "A shader artifact identity resolver is not attached."
                    );

            return pathResolver(path, internalStage);
        }

        /// <summary>
        ///     Records instanced debug marker quads for each index entry.
        /// </summary>
        private void DrawMarkerInstances(
            RenderPassContext              pass,
            IGraphicsManager               graphics,
            RenderObject                   renderObject,
            MeshData                       mesh,
            FrameContext                   renderContext,
            uint                           markerCount
        )
        {
            if (markerCount == 0)
                return;

            GraphicsBuffer? instances = GetMarkerInstanceBuffer(graphics, mesh);
            if (instances is null)
                return;

            pass.Render.Draw(new GraphicsDrawCommand(
                MarkerQuadVertexCount,
                0,
                new GraphicsBufferBinding(
                    instances,
                    null,
                    MarkerInstanceLayout
                ),
                null,
                MarkerPipeline,
                renderObject.Model,
                renderContext.View,
                renderContext.Projection,
                GraphicsPolygonMode.Fill,
                GraphicsPrimitiveTopology.TriangleList,
                markerCount
                )
            );
        }

        private void DrawTriangleEdges(
            RenderPassContext pass,
            IGraphicsManager  graphics,
            RenderObject      renderObject,
            MeshData          mesh,
            FrameContext      renderContext
        )
        {
            GraphicsBuffer? edgeBuffer = GetTriangleEdgeBuffer(
                graphics,
                mesh,
                out uint edgeVertexCount
            );
            if (edgeBuffer is null || edgeVertexCount == 0)
                return;

            pass.Render.Draw(new GraphicsDrawCommand(
                edgeVertexCount,
                0,
                new GraphicsBufferBinding(
                    edgeBuffer,
                    null,
                    PositionLayout
                ),
                null,
                TriangleEdgePipeline,
                renderObject.Model,
                renderContext.View,
                renderContext.Projection,
                GraphicsPolygonMode.Fill,
                GraphicsPrimitiveTopology.LineList
                )
            );
        }

        private GraphicsBuffer? GetTriangleEdgeBuffer(
            IGraphicsManager graphics,
            MeshData         mesh,
            out uint         edgeVertexCount
        )
        {
            if (!_markerInstanceBuffers.TryGetValue(mesh, out MarkerInstanceBuffers? buffers))
            {
                buffers = new MarkerInstanceBuffers();
                _markerInstanceBuffers.Add(mesh, buffers);
            }

            if (!buffers.TriangleEdgesCreated)
            {
                buffers.TriangleEdgesCreated = true;
                float[] positions = MeshDebugGeometry.BuildTriangleEdgePositions(mesh);
                if (positions.Length > 0)
                {
                    var device = graphics.TryGetDevice()
                        ?? throw new InvalidOperationException(
                            "Triangle-edge rendering requires an initialized graphics device."
                        );

                    buffers.TriangleEdges = device.CreateBuffer(
                        new GraphicsBufferDescriptor(
                            checked((ulong)(positions.Length * sizeof(float))),
                            GraphicsBufferUsage.Vertex | GraphicsBufferUsage.TransferDestination,
                            GraphicsBufferCpuAccess.None,
                            GraphicsBufferUpdateMode.Static,
                            GraphicsBufferMemoryPreference.DeviceLocalPreferred
                        ),
                        MemoryMarshal.AsBytes(positions.AsSpan())
                    );
                    buffers.TriangleEdgeVertexCount = checked((uint)(positions.Length / 3));
                }
            }

            edgeVertexCount = buffers.TriangleEdgeVertexCount;

            return buffers.TriangleEdges;
        }

        private GraphicsBuffer? GetMarkerInstanceBuffer(
            IGraphicsManager graphics,
            MeshData         mesh
        )
        {
            if (!_markerInstanceBuffers.TryGetValue(mesh, out MarkerInstanceBuffers? buffers))
            {
                buffers = new MarkerInstanceBuffers();
                _markerInstanceBuffers.Add(mesh, buffers);
            }

            buffers.IndexMarkers ??= CreateMarkerInstanceBuffer(graphics, mesh);

            return buffers.IndexMarkers;
        }

        private static GraphicsBuffer? CreateMarkerInstanceBuffer(
            IGraphicsManager graphics,
            MeshData         mesh
        )
        {
            float[] positions = MeshDebugGeometry.BuildIndexMarkerPositions(mesh);

            if (positions.Length == 0)
                return null;

            var device = graphics.TryGetDevice()
                ?? throw new InvalidOperationException(
                    "Debug markers require an initialized graphics device."
                );

            return device.CreateBuffer(
                new GraphicsBufferDescriptor(
                    checked((ulong)(positions.Length * sizeof(float))),
                    GraphicsBufferUsage.Vertex | GraphicsBufferUsage.TransferDestination,
                    GraphicsBufferCpuAccess.None,
                    GraphicsBufferUpdateMode.Static,
                    GraphicsBufferMemoryPreference.DeviceLocalPreferred
                ),

                MemoryMarshal.AsBytes(positions.AsSpan())
            );
        }

        private void AppendOverlayCommands(
            RenderFrame           frame,
            IGraphicsManager      graphics,
            GraphicsRenderEncoder render
        )
        {
            OverlayFrameSnapshot? snapshot = _overlaySource?.CurrentFrame;
            if (snapshot is null || snapshot.Commands.Count == 0 || snapshot.Vertices.Length == 0)
                return;

            var device = graphics.TryGetDevice()
                ?? throw new InvalidOperationException(
                    "The overlay renderer requires an initialized graphics device."
                );

            _overlayGpuResources ??= new OverlayGpuResources(_logger);

            GraphicsResourceSet fontResources = _overlayGpuResources.EnsureFontResources(device, snapshot);
            GraphicsBufferBinding binding     = _overlayGpuResources.CreateFrameGeometry(
                device,
                snapshot,
                frame.RenderFrameId
            );

            GraphicsBlendedPipelineDescription pipeline = OverlayPipeline;

            foreach (OverlayDrawCommand command in snapshot.Commands)
            {
                int x      = Math.Max(0, (int)MathF.Floor(command.ClipRect.Left));
                int y      = Math.Max(0, (int)MathF.Floor(command.ClipRect.Top));
                int right  = Math.Min((int)snapshot.Width, (int)MathF.Ceiling(command.ClipRect.Right));
                int bottom = Math.Min((int)snapshot.Height, (int)MathF.Ceiling(command.ClipRect.Bottom));
                if (right <= x || bottom <= y)
                    continue;

                GraphicsResourceSet? commandResources =
                    _overlayGpuResources.ResolveCommandResources(command.Texture, fontResources);
                if (commandResources is null)
                    continue;

                render.DrawScissored(new GraphicsScissoredDrawCommand(
                    binding,
                    commandResources,
                    pipeline,
                    new GraphicsDrawRange(
                        checked((uint)command.ElementCount),
                        checked((uint)command.IndexOffset),
                        command.VertexOffset,
                        new GraphicsScissor(
                            x,
                            y,
                            checked((uint)(right - x)),
                            checked((uint)(bottom - y))
                        ),
                        GraphicsIndexFormat.UInt16
                        )
                    )
                );
            }
        }

        private void RetireFrame(ulong frameId)
        {
            if (_inFlightFrames.Remove(frameId, out RenderFrame? frame))
            {
                Interlocked.Increment(ref _retiredFrameCount);
                frame.SetState(RenderFrameState.Retired);
            }

            _overlayGpuResources?.RetireFrame(frameId);
        }

        private sealed class MarkerInstanceBuffers
        {
            public GraphicsBuffer? IndexMarkers;
            public GraphicsBuffer? TriangleEdges;
            public uint            TriangleEdgeVertexCount;
            public bool            TriangleEdgesCreated;
        }

        private sealed class MaterialTextureSnapshot
        {
            private readonly IReadOnlyDictionary<string, ITexture> _sourceTextures;
            public IReadOnlyDictionary<string, TextureRenderData> RenderTextures { get; }

            public MaterialTextureSnapshot(
                IReadOnlyDictionary<string, ITexture>          sourceTextures,
                IReadOnlyDictionary<string, TextureRenderData> renderTextures
                )
            {
                _sourceTextures = sourceTextures;
                RenderTextures  = renderTextures;
            }

            public bool Matches(
                IReadOnlyDictionary<string, ITexture>               currentTextures,
                IReadOnlyDictionary<string, TextureSamplerSettings> currentSampling
                )
            {
                if (!ReferenceEquals(_sourceTextures, currentTextures)
                    || _sourceTextures.Count != currentTextures.Count)
                    return false;

                foreach ((string slot, ITexture texture) in currentTextures)
                {
                    TextureSamplerSettings expectedSettings = currentSampling.TryGetValue(slot, out TextureSamplerSettings? configured)
                        ? configured
                        : TextureSamplerSettings.FromLegacyFilter(texture.Filter);
                    if (!_sourceTextures.TryGetValue(slot, out ITexture? previous)
                        || !ReferenceEquals(previous, texture)
                        || RenderTextures[slot].Settings != expectedSettings)
                        return false;
                }

                if (currentSampling.Keys.Any(slot => !currentTextures.ContainsKey(slot)))
                    return false;

                return true;
            }
        }
    }
}
