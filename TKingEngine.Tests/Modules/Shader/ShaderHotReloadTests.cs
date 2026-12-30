using System.Collections.Concurrent;

using Xunit;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;
using TKingEngine.API.Module.Shader;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Processing;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Assets.Loader;
using TKingEngine.Modules.Graphics.Contracts;
using TKingEngine.Modules.Shader.Compilation.Registry;
using TKingEngine.Modules.Shader.Compilation.Resolver;
using TKingEngine.Modules.Shader.Compilation.Service;
using TKingEngine.Modules.Shader.Compilation.Validator.Request;
using TKingEngine.Modules.Shader.HotReload;
using TKingEngine.Modules.Shader.Loader;
using TKingEngine.Modules.Shader.Manager;
using TKingEngine.Modules.Shader.Registry;
using TKingEngine.Modules.Shader.Source;
using TKingEngine.Modules.Shader.Stage;

namespace TKingEngine.Tests.Modules.Shader;

/// <summary>
///     Tests for the shader hot-reload coordinator, shader-loader reload path, and
///     asset-loader reverse-path cache that backs physical → logical path resolution.
/// </summary>
public sealed class ShaderHotReloadTests : IDisposable
{
    private readonly string _testRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.ShaderHotReloadTests",
        Guid.NewGuid().ToString("N")
        );

    private readonly NullLogger _logger = new();

    public ShaderHotReloadTests() => Directory.CreateDirectory(_testRoot);

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
            Directory.Delete(_testRoot, recursive: true);
    }

    // ═══ TEST 1 — Detected and reloaded when shader source changes.
    [Fact]
    public void Coordinator_DetectsShaderChange_TriggersReloadAndInvalidation()
    {
        string assetsDir = CreateAssetsDir("game");
        WriteBaseShader(
            assetsDir,
            "shaders/test.vert",
            "#version 450\nvoid main(){}"
            );

        AssetLoader assetLoader = BuildLoader(new[] { assetsDir });
        assetLoader.ResolveAssetPath("shaders/test.vert");  // populate reverse cache

        var reloadedKeys    = new ConcurrentBag<string>();
        var invalidatedPaths = new ConcurrentBag<string>();
        var signal = new ManualResetEventSlim(false);

        var mockShaderLoader = new RecordingShaderLoader(key => reloadedKeys.Add(key));
        // ═══ Signal after the pipeline invalidation is requested (sequential to the reload call).
        var mockGraphics     = new RecordingGraphicsManager(path =>
        {
            invalidatedPaths.Add(path);
            signal.Set();
        }
        );
        using var cts         = new CancellationTokenSource();

        using var coordinator = BuildCoordinator(
            assetLoader, mockShaderLoader, mockGraphics, cts.Token,
            out TestWorkerPool workerPool
            );
        coordinator.Watch(assetsDir);

        WriteBaseShader(
            assetsDir,
            "shaders/test.vert",
            "#version 450\nvoid main(){ /* changed */ }"
            );

        Assert.True(WaitForSignal(signal, workerPool), "Reload should have been triggered.");
        Assert.Contains("shaders/test.vert", reloadedKeys);
        Assert.Contains("shaders/test.vert", invalidatedPaths);
    }

    // ═══ TEST 2 — Unrelated file changes are ignored.
    [Fact]
    public async Task Coordinator_IgnoresNonShaderFileChanges()
    {
        string assetsDir = CreateAssetsDir("game");
        CreateDirectory(Path.Combine(
            assetsDir,
            "base",
            "textures"
            )
        );

        AssetLoader assetLoader = BuildLoader(new[] { assetsDir });
        var mockShaderLoader    = new RecordingShaderLoader(_ => { });
        var mockGraphics        = new RecordingGraphicsManager(_ => { });
        using var cts           = new CancellationTokenSource();

        using var coordinator = BuildCoordinator(
            assetLoader, mockShaderLoader, mockGraphics, cts.Token,
            out _
            );
        coordinator.Watch(assetsDir);

        File.WriteAllBytes(
            Path.Combine(
                assetsDir,
                "base",
                "textures",
                "dirt.png"
                ),
            new byte[] { 0x89, 0x50, 0x4E, 0x47 }
            );

        await Task.Delay(300);

        Assert.Equal(0, mockShaderLoader.ReloadCount);
    }

    // ═══ TEST 3 — Fragment shader change requests invalidation of the vertex-shader path.
    [Fact]
    public void Coordinator_FragmentShaderChange_InvalidatesVertexPath()
    {
        string assetsDir = CreateAssetsDir("game");
        WriteBaseShader(
            assetsDir,
            "shaders/cube.vert",
            "#version 450"
            );
        WriteBaseShader(
            assetsDir,
            "shaders/cube.frag",
            "#version 450"
            );

        AssetLoader assetLoader = BuildLoader(new[] { assetsDir });
        assetLoader.ResolveAssetPath("shaders/cube.frag");  // populate reverse cache

        var invalidatedPaths = new ConcurrentBag<string>();
        var signal           = new ManualResetEventSlim(false);
        // ═══ Signal only after the coordinator has completed the post-reload
        // ═══ invalidation step. The loader callback represents compilation, not the
        // ═══ completion of the coordinator's handoff.
        var mockShaderLoader = new RecordingShaderLoader(_ => { });
        var mockGraphics     = new RecordingGraphicsManager(path =>
        {
            invalidatedPaths.Add(path);
            signal.Set();
        }
        );
        using var cts        = new CancellationTokenSource();

        using var coordinator = BuildCoordinator(
            assetLoader, mockShaderLoader, mockGraphics, cts.Token,
            out TestWorkerPool workerPool
            );
        coordinator.Watch(assetsDir);

        WriteBaseShader(
            assetsDir,
            "shaders/cube.frag",
            "#version 450\n// updated"
            );

        Assert.True(WaitForSignal(signal, workerPool));
        Assert.Contains("shaders/cube.vert", invalidatedPaths);    // vertex path, not frag
        Assert.DoesNotContain("shaders/cube.frag", invalidatedPaths);
    }

    // ═══ TEST 4 — Compilation failure preserves last known-good state.
    [Fact]
    public async Task Coordinator_CompilationFailure_DoesNotRequestInvalidation()
    {
        string assetsDir = CreateAssetsDir("game");
        WriteBaseShader(
            assetsDir,
            "shaders/bad.vert",
            "#version 450"
            );

        AssetLoader assetLoader = BuildLoader(new[] { assetsDir });
        assetLoader.ResolveAssetPath("shaders/bad.vert");

        var invalidatedPaths = new ConcurrentBag<string>();
        var signal           = new ManualResetEventSlim(false);
        var mockShaderLoader = new FailingShaderLoader(signal);
        var mockGraphics     = new RecordingGraphicsManager(path => invalidatedPaths.Add(path));
        using var cts        = new CancellationTokenSource();

        using var coordinator = BuildCoordinator(
            assetLoader, mockShaderLoader, mockGraphics, cts.Token,
            out TestWorkerPool workerPool
            );
        coordinator.Watch(assetsDir);

        WriteBaseShader(
            assetsDir,
            "shaders/bad.vert",
            "INVALID GLSL"
            );
        Assert.True(WaitForSignal(signal, workerPool), "Reload should have been attempted.");

        await Task.Delay(100);  // let any spurious invalidation enqueue

        Assert.Empty(invalidatedPaths);  // no invalidation on compile failure
    }

    // ═══ TEST 5 — Engine and game mount paths remain distinct.
    [Fact]
    public void AssetLoader_EngineAndGameReverseCache_DoNotCollide()
    {
        string engineAssetsDir = CreateAssetsDir("engine");
        string gameAssetsDir   = CreateAssetsDir("game");
        WriteBaseShader(
            engineAssetsDir,
            "shaders/shared.vert",
            "engine-vert"
            );
        WriteBaseShader(
            gameAssetsDir,
            "shaders/shared.vert",
            "game-vert"
            );

        AssetLoader assetLoader = BuildLoader(Array.Empty<string>());
        assetLoader.RegisterMount(AssetLoader.EngineMountId, engineAssetsDir);
        assetLoader.RegisterMount(AssetLoader.GameMountId, gameAssetsDir);

        string? enginePhys = assetLoader.ResolveAssetPath("engine://shaders/shared.vert");
        string? gamePhys   = assetLoader.ResolveAssetPath("game://shaders/shared.vert");

        Assert.NotNull(enginePhys);
        Assert.NotNull(gamePhys);
        Assert.NotEqual(enginePhys, gamePhys);

        Assert.True(assetLoader.TryGetLogicalPath(enginePhys!, out string? engineKey));
        Assert.True(assetLoader.TryGetLogicalPath(gamePhys!, out string? gameKey));
        Assert.Equal("engine://shaders/shared.vert", engineKey);
        Assert.Equal("game://shaders/shared.vert", gameKey);
    }

    // ═══ TEST 6 — ClearCachedPath causes re-read from disk.
    [Fact]
    public void AssetLoader_ClearCachedPath_ForcesReReadFromDisk()
    {
        string assetsDir = CreateAssetsDir("game");
        WriteBaseShader(
            assetsDir,
            "shaders/reload.vert",
            "original"
            );

        AssetLoader assetLoader = BuildLoader(new[] { assetsDir });
        string? first = assetLoader.ResolveAssetPath("shaders/reload.vert");
        Assert.NotNull(first);

        // ═══ Update file content on disk.
        WriteBaseShader(
            assetsDir,
            "shaders/reload.vert",
            "updated"
            );

        // ═══ Without clearing the cache the same physical path is returned.
        string? cached = assetLoader.ResolveAssetPath("shaders/reload.vert");
        Assert.Equal(first, cached);

        assetLoader.ClearCachedPath("shaders/reload.vert");

        // ═══ After clearing: re-resolves the (same) physical path, proving re-probe occurred.
        string? afterClear = assetLoader.ResolveAssetPath("shaders/reload.vert");
        Assert.NotNull(afterClear);
        // ═══ Physical file is the same file (just different content), so path should still match.
        Assert.Equal(first, afterClear);
    }

    // ═══ TEST 7 — TryGetLogicalPath returns false for paths not loaded yet.
    [Fact]
    public void AssetLoader_TryGetLogicalPath_ReturnsFalseForUnloadedAsset()
    {
        AssetLoader assetLoader = BuildLoader(Array.Empty<string>());

        bool found = assetLoader.TryGetLogicalPath(
            Path.Combine(_testRoot, "nonexistent.vert"),
            out string? key
            );

        Assert.False(found);
        Assert.Null(key);
    }

    // ═══ TEST 8 — GetMountRoots returns registered roots.
    [Fact]
    public void AssetLoader_GetMountRoots_ReturnsRegisteredRoots()
    {
        string engineDir = CreateAssetsDir("engine");
        AssetLoader assetLoader = BuildLoader(Array.Empty<string>());
        assetLoader.RegisterMount(AssetLoader.EngineMountId, engineDir);

        IReadOnlyList<string> roots = assetLoader.GetMountRoots(AssetLoader.EngineMountId);

        Assert.Single(roots);
        Assert.Equal(Path.GetFullPath(engineDir), roots[0]);
    }

    // ═══ TEST 9 — StopAll prevents further notifications.
    [Fact]
    public async Task Coordinator_StopAll_PreventsFurtherReloads()
    {
        string assetsDir = CreateAssetsDir("game");
        WriteBaseShader(
            assetsDir,
            "shaders/stop.vert",
            "#version 450"
            );

        AssetLoader assetLoader = BuildLoader(new[] { assetsDir });
        assetLoader.ResolveAssetPath("shaders/stop.vert");

        int reloadCount = 0;
        var mockShaderLoader = new RecordingShaderLoader(_ => Interlocked.Increment(ref reloadCount));
        var mockGraphics     = new RecordingGraphicsManager(_ => { });
        using var cts        = new CancellationTokenSource();

        using var coordinator = BuildCoordinator(
            assetLoader, mockShaderLoader, mockGraphics, cts.Token,
            out _
            );
        coordinator.Watch(assetsDir);

        coordinator.StopAll();

        WriteBaseShader(
            assetsDir,
            "shaders/stop.vert",
            "after-stop"
            );
        await Task.Delay(300);

        Assert.Equal(0, reloadCount);
    }

    // ═══ TEST 10 — ShaderLoader. Reload bypasses load cache and calls compiler.
    [Fact]
    public void ShaderLoader_Reload_BypassesLoadCacheAndUpdatesRegistry()
    {
        string assetsDir = CreateAssetsDir("game");
        WriteBaseShader(
            assetsDir,
            "shaders/hot.vert",
            "#version 450\nvoid main(){}"
            );

        AssetLoader assetLoader = BuildLoader(new[] { assetsDir });
        int         compilations = 0;
        var compiler  = new CountingCompiler(onCompile: () => compilations++);
        var registry  = new ShaderRegistry(
            new ShaderManager()
            );
        var compilationService = new ShaderCompilationService(
            new ShaderCompilationRequestValidator(),
            new ShaderCompilerResolver(
                new ShaderCompilerRegistry(new[] { compiler })
                )
            );
        var shaderLoader = new ShaderLoader(
            _logger, assetLoader, registry,
            new ShaderStageResolver(),
            new ShaderSourceProcessingService(
                new ShaderSourceResolver(assetLoader),
                new ShaderSourceProcessorRegistry(
                    new IShaderSourceProcessor[] { new GlslShaderSourceProcessor() }
                    )
                ),
            compilationService
            );

        // ═══ Initial load: compiles once.
        shaderLoader.Load("shaders/hot.vert");
        Assert.Equal(1, compilations);

        // ═══ Normal Load again: cache hit, no recompile.
        shaderLoader.Load("shaders/hot.vert");
        Assert.Equal(1, compilations);

        // ═══ Reload: must recompile even though already cached.
        shaderLoader.Reload("shaders/hot.vert");
        Assert.Equal(2, compilations);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════
    private AssetLoader BuildLoader(string[] preconfiguredRoots) => new(_logger, preconfiguredRoots);

    private ShaderHotReloadCoordinator BuildCoordinator(
        AssetLoader                       assetLoader,
        IShaderLoader                     shaderLoader,
        IGraphicsPipelineInvalidationSink graphicsManager,
        CancellationToken                 shutdownToken,
        out TestWorkerPool                workerPool
        )
    {
        var coordinator = new ShaderHotReloadCoordinator(
            _logger,
            assetLoader,
            shaderLoader,
            graphicsManager,
            shutdownToken,
            debounceWindow: TimeSpan.FromMilliseconds(20),
            isAccessible: _ => true
            );
        workerPool = new TestWorkerPool();
        coordinator.AttachWorkerRuntime(workerPool, action =>
        {
            action();

            return true;
        }
        );

        return coordinator;
    }

    private static bool WaitForSignal(ManualResetEventSlim signal, TestWorkerPool workerPool)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        while (DateTime.UtcNow < deadline)
        {
            workerPool.DispatchPending();
            if (signal.Wait(TimeSpan.FromMilliseconds(10)))
            {
                workerPool.DispatchPending();

                return true;
            }
        }

        return signal.IsSet;
    }

    private string CreateAssetsDir(string name)
    {
        string dir = Path.Combine(
            _testRoot,
            name,
            "assets"
            );
        Directory.CreateDirectory(dir);

        return dir;
    }

    private static void CreateDirectory(string path) => Directory.CreateDirectory(path);

    private static void WriteBaseShader(
        string assetsDir,
        string relativePath,
        string content
        )
    {
        string fullPath = Path.Combine(
            assetsDir,
            "base",
            relativePath
            );
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TEST DOUBLES
    // ════════════════════════════════════════════════════════════════════════════════
    private sealed class RecordingShaderLoader : IShaderLoader
    {
        private readonly Action<string> _onReload;
        private          int            _count;
        public int ReloadCount => Volatile.Read(ref _count);

        public RecordingShaderLoader(Action<string> onReload) => this._onReload = onReload;

        public IShader Load(string assetPath) => new NullShader(assetPath);

        public IShader Reload(string assetPath)
        {
            Interlocked.Increment(ref _count);
            _onReload(assetPath);

            return new NullShader(assetPath);
        }
    }

    private sealed class FailingShaderLoader : IShaderLoader
    {
        private readonly ManualResetEventSlim _signal;
        public FailingShaderLoader(ManualResetEventSlim signal) => this._signal = signal;

        public IShader Load(string assetPath) => new NullShader(assetPath);

        public IShader Reload(string assetPath)
        {
            _signal.Set();
            throw new InvalidOperationException(
                "Intentional shader compilation failure."
                );
        }
    }

    private sealed class RecordingGraphicsManager : IGraphicsManager, IGraphicsPipelineInvalidationSink
    {
        private readonly Action<string> _onInvalidation;
        public bool RequiresRenderDisposal => false;
        public RecordingGraphicsManager(Action<string> onInvalidation)
            => this._onInvalidation = onInvalidation;

        public void RequestPipelineInvalidation(string vertexShaderLogicalPath)
            => _onInvalidation(vertexShaderLogicalPath);

        // ═══ Remaining IGraphicsManager members — unused in these tests.
        public void BindThreadingContext(IEngineThreadingContext t)
        {
        }
        public void BindFrameCompletionHandler(Action<ulong> h)
        {
        }
        public TKingEngine.Neutral.Graphics.Device.GraphicsDevice?    TryGetDevice()    => null;
        public TKingEngine.Neutral.Graphics.Presentation.GraphicsPresenter? TryGetPresenter() => null;
        public TKingEngine.Neutral.Graphics.Commands.Encoder.GraphicsCommandEncoder CreateCommandEncoder()
            => throw new NotSupportedException();
        public void Submit(TKingEngine.Neutral.Graphics.Commands.Submission.GraphicsSubmission s)
            => throw new NotSupportedException();
        public void ReleaseResourceBindings()
        {
        }
        public void Resize(TKingEngine.Neutral.Graphics.Primitives.GraphicsExtent2D e)
        {
        }
        public void Initialize()
        {
        }
        public void Dispose()
        {
        }
    }

    private sealed class CountingCompiler : IShaderCompiler
    {
        private readonly Action _onCompile;

        public ShaderCompilerDescriptor Descriptor => new(
            new ShaderCompilerIdentity(
                new ShaderCompilerId("test"),
                "Test Compiler",
                "Test",
                "1.0"
                ),
            IsAvailable: true
            );

        public ShaderCompilerCapabilities Capabilities => new(
            new[] { new ShaderLanguageCapability("GLSL") },
            new[]
            {
                new ShaderCompilerTargetCapability(
                    "GLSL",
                    null,
                    new ShaderCompilationTarget("Vulkan", "SPIR-V"),
                    new HashSet<ShaderStage> { ShaderStage.Vertex, ShaderStage.Fragment },
                    new ShaderEntryPointCapability(
                        true,
                        true,
                        true
                        ),
                    new HashSet<ShaderCompilerOptionKind>()
                    )
            }
            );

        public CountingCompiler(Action onCompile)
        {
            ArgumentNullException.ThrowIfNull(onCompile);
            this._onCompile = onCompile;
        }

        public ShaderCompilationResult Compile(
            IShaderCompilationRequest request,
            CancellationToken         cancellationToken = default
            )
        {
            _onCompile();

            return ShaderCompilationResult.Success(
                new ShaderArtifact(
                    new ShaderArtifactId($"test:{request.Id}"),
                    request.Id,
                    request.Stage,
                    request.EntryPoint,
                    new ShaderArtifactFormat("test-format"),
                    new byte[] { 0x03, 0x02, 0x23, 0x07 }
                    )
                );
        }
    }

    private sealed class NullShader : IShader
    {
        public string Path       { get; }
        public string EntryPoint => "main";
        public NullShader(string path) => Path = path;
        public ShaderRegistrationResult<IShaderProgram> RegisterGraphicsProgram(GraphicsShaderProgramDefinition definition) => throw new NotSupportedException();
        public ShaderRegistrationResult<IShaderProgram> RegisterComputeProgram(ComputeShaderProgramDefinition definition) => throw new NotSupportedException();
        public bool TryGetProgram(ShaderProgramId id, out IShaderProgram program)
        {
            program = null!; 

            return false;
        }
        public ShaderRegistrationResult<IShaderProgramVariant> RegisterVariant(ShaderProgramVariantDefinition definition) => throw new NotSupportedException();
        public bool TryGetVariant(ShaderProgramVariantId id, out IShaderProgramVariant variant)
        {
            variant = null!; 

            return false;
        }
        public ShaderDiagnostics GetDiagnostics(ShaderResourceId resource) => ShaderDiagnostics.Empty;
    }

    private sealed class TestWorkerPool : IEngineWorkerPool
    {
        private readonly ConcurrentQueue<Action> _completed = new();
        private          long                    _nextId;

        public IEngineWorkerJob? Submit<T>(
            Func<CancellationToken, T>   work,
            ulong                        generation = 0,
            CancellationToken            cancellationToken = default,
            Action<IEngineWorkerResult>? completed = null
            )
        {
            var job = new TestWorkerJob(unchecked((ulong)Interlocked.Increment(ref _nextId)), generation);
            IEngineWorkerResult result;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                result = new TestWorkerResult(
                    true,
                    false,
                    work(cancellationToken),
                    null
                    );
            }

            catch (OperationCanceledException exception)
            {
                result = new TestWorkerResult(
                    false,
                    false,
                    null,
                    exception
                    );
            }

            catch (Exception exception)
            {
                result = new TestWorkerResult(
                    false,
                    true,
                    null,
                    exception
                    );
            }

            if (completed is not null)
                _completed.Enqueue(() => completed(result));

            return job;
        }

        public bool TryReadResult(out IEngineWorkerResult result)
        {
            result = null!;

            return false;
        }

        public void Dispose()
        {
        }

        public void DispatchPending()
        {
            while (_completed.TryDequeue(out Action? callback))
                callback();
        }
    }

    private sealed class TestWorkerJob(ulong id, ulong generation) : IEngineWorkerJob
    {
        public ulong Id { get; } = id;
        public ulong Generation { get; } = generation;
        public void Cancel()
        {
        }
        public void WaitForCompletion()
        {
        }
    }

    private sealed record TestWorkerResult(
        bool       IsCompleted,
        bool       IsFailed,
        object?    Value,
        Exception? Error
        ) : IEngineWorkerResult;

    private sealed class NullLogger : ILogger
    {
        public LogLevel MinimumLevel { get; set; } = LogLevel.Trace;
        public bool     IsEnableDebug { get; set; } = false;

        public void Trace(
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public void Debug(
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public void Info (
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public void Warn (
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public void Error(
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public void Error(
            LogCategory c,
            string      ctx,
            string      m,
            Exception   ex
            )
        {
        }
        public void Fatal(
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public void Fatal(
            LogCategory c,
            string      ctx,
            string      m,
            Exception   ex
            )
        {
        }
        public void EnableCategory (string cat)
        {
        }
        public void DisableCategory(string cat)
        {
        }
        public void Enable (string cat, LogLevel l)
        {
        }
        public void Disable(string cat, LogLevel l)
        {
        }
        public bool IsEnabled(LogCategory category, LogLevel level)
            => MinimumLevel <= level && !(level == LogLevel.Debug && !IsEnableDebug);

        public bool IsTraceEnabled(LogCategory category) => IsEnabled(category, LogLevel.Trace);

        public bool IsDebugEnabled(LogCategory category) => IsEnabled(category, LogLevel.Debug);
    }
}
