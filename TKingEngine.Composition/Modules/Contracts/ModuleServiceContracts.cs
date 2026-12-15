using TKingEngine.API.Core.Game;
using TKingEngine.API.Core.Time;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Camera;
using TKingEngine.API.Module.Config;
using TKingEngine.API.Module.Cursor;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Graphics;
using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Renderer;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.UI;
using TKingEngine.API.Module.Window;
using TKingEngine.Composition.Modules.Contracts.Assets;
using TKingEngine.Composition.Modules.Contracts.Rendering;
using TKingEngine.Graphics.Binding.Buffer;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Primitives;
using TKingEngine.Graphics.Commands.Encoder;
using TKingEngine.Graphics.Commands.Submission;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Internal.Core.Time;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Input.Sink;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Context.InputContext;
using TKingEngine.Internal.Window.Device;
using TKingEngine.Mathematics.Albredo.Vector2;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Composition.Modules.Contracts;

internal interface IEngineWorkerJob
{
    ulong Id { get; }
    ulong Generation { get; }
    void Cancel();
    void WaitForCompletion();
}

internal interface IEngineWorkerResult
{
    bool IsCompleted { get; }
    bool IsFailed { get; }
    object? Value { get; }
    Exception? Error { get; }
}

/// <summary>Contract for submitting module work to the Core-owned worker runtime.</summary>
[ModuleServiceContract("Engine", "Shader")]
internal interface IEngineWorkerPool
{
    IEngineWorkerJob? Submit<T>(
        Func<CancellationToken, T> work,
        ulong generation = 0,
        CancellationToken cancellationToken = default,
        Action<IEngineWorkerResult>? completed = null);

    bool TryReadResult(out IEngineWorkerResult result);
}

/// <summary>Late-bound engine-loop callbacks made available to modules after loop composition.</summary>
[ModuleServiceContract("Engine", "Shader")]
internal interface IEngineGameThreadServices
{
    bool PostAction(Action action);
    bool PostWindowConfiguration(WindowSettingsChange change);
    bool PostInputEvent(PlatformInputEvent inputEvent);
    void Wake();
}

[ModuleServiceContract("Configuration", "Window", "Input", "Graphics")]
internal interface IConfigurationModuleServices
{
    IConfig Configuration { get; }
    void PersistSection(string section, IReadOnlyDictionary<string, object?> values);
    void PersistGameSettings(IGameConfiguration configuration);
}

internal interface IConfigurationRuntimeServices : IConfigurationModuleServices
{
    void ApplyPendingGameChanges();
    void BindRuntime(IEngineThreadingContext threading, IEngineWorkerPool workerPool, Action wakeGameThread);
}

[ModuleServiceContract("Window", "Configuration")]
internal interface IConfigurationChangeConsumer
{
    bool ApplyExternalConfiguration(IGameConfiguration configuration);
}

[ModuleServiceContract("Window", "Input")]
internal interface IWindowInputServices
{
    WindowId WindowId { get; }
    IWindow Window { get; }
    IWindowInputContext GetInputContext();
}

[ModuleServiceContract("Window", "Cursor")]
internal interface ICursorWindowServices
{
    WindowId WindowId { get; }
    IWindowContext Context { get; }
    IWindow Window { get; }
    bool RequestCursorMode(CursorMode mode);
    bool RequestCursorPosition(Vec2F<double> position);
    void BindCursorPlatformHandlers(Action<CursorMode> applyMode, Action<Vec2F<double>> applyPosition);
    void UnbindCursorPlatformHandlers();
}

[ModuleServiceContract("Window", "Graphics")]
internal interface IGraphicsWindowServices
{
    IWindowContext Context { get; }
    IWindowDevice Device { get; }
}

[ModuleServiceContract("Window")]
internal interface IWindowPlatformServices
{
    WindowId WindowId { get; }
    IWindow Window { get; }
    IWindowDevice Device { get; }
    void ProcessPlatformCommands();
    void StopAcceptingPlatformCommands();
    bool RequestPlatformClose(WindowId id);
}

[ModuleServiceContract("Window")]
internal interface IWindowConfigurationServices
{
    RuntimeSettingsChangeResult ApplyRuntimeSettings(WindowSettingsChange change);
    bool ApplyExternalConfigurationOnGameThread(WindowSettingsChange change);
    void BindGameThreadDispatcher(Func<WindowSettingsChange, bool> dispatcher);
}

[ModuleServiceContract("Input", "Cursor")]
internal interface IInputPlatformServices
{
    IInput Input { get; }
    void ApplyPlatformInputEvent(PlatformInputEvent inputEvent);
    void PollPlatformDevices();
    void BindPlatformInputDispatcher(Func<PlatformInputEvent, bool> dispatcher);
}

[ModuleServiceContract("Cursor")]
internal interface ICursorModuleServices
{
    ICursor Cursor { get; }
}

[ModuleServiceContract("Graphics")]
internal interface IGraphicsPlatformServices
{
    IGraphics Graphics { get; }
    void Resize(GraphicsExtent2D extent);
}

[ModuleServiceContract("Time")]
internal interface ITimeModuleServices
{
    ITime Time { get; }
    IEngineTime EngineTime { get; }
    TKingEngine.Core.Time.Timing.ITimeUpdater TimeUpdater { get; }
}

[ModuleServiceContract("Assets", "Renderer")]
internal interface IAssetsModuleServices
{
    IAssets Assets { get; }
    IAssetLoader Loader { get; }
}

[ModuleServiceContract("Mesh")]
internal interface IMeshModuleServices
{
    IMesh Mesh { get; }
}

[ModuleServiceContract("Texture")]
internal interface ITextureModuleServices
{
    ITexture Texture { get; }
}

[ModuleServiceContract("Shader", "Material")]
internal interface IShaderModuleServices
{
    IShader Shader { get; }
}

[ModuleServiceContract("Material")]
internal interface IMaterialModuleServices
{
    IMaterial Material { get; }
}

[ModuleServiceContract("Camera")]
internal interface ICameraModuleServices
{
    ICamera Camera { get; }
}

[ModuleServiceContract("Renderer")]
internal interface IRendererModuleServices
{
    IRenderer Renderer { get; }
    double RenderRateHz { get; }
}

[ModuleServiceContract("UserInterface")]
internal interface IUIModuleServices
{
    IUI UI { get; }
}

/// <summary>Module-owned services consumed by the Renderer through the composition registry.</summary>
[ModuleServiceContract("Graphics", "Mesh", "Texture")]
internal interface IGraphicsDeviceProvider
{
    GraphicsDevice? TryGetDevice();
}

[ModuleServiceContract("Graphics", "Renderer")]
internal interface IGraphicsManagerProvider
{
    IGraphicsManager Manager { get; }
}

[ModuleServiceContract("Graphics", "Shader")]
internal interface IGraphicsPipelineInvalidationSink
{
    void RequestPipelineInvalidation(string vertexShaderLogicalPath);
}

[ModuleServiceContract("Mesh", "Renderer")]
internal interface IMeshRenderDataProvider
{
    MeshData CaptureRenderData(IMesh mesh);
    GraphicsBufferBinding CreateBinding(MeshData meshData);
}

[ModuleServiceContract("Texture", "Renderer")]
internal interface ITextureRenderDataProvider
{
    TextureRenderData CaptureRenderData(ITexture texture);
    GraphicsResourceSet? CreateResourceSet(IReadOnlyDictionary<string, TextureRenderData> textures);
}

[ModuleServiceContract("Composition", "Assets")]
internal interface IAssetTypeContributor
{
    void RegisterAssetTypes(IAssetTypeRegistry registry);
}

[ModuleServiceContract("Texture", "Assets")]
internal interface ITextureAssetServices
{
    TextureImageData LoadImage(string path, IAssetLoader loader);
    ITexture CreateTexture(string name, TextureImageData image);
    ITexture CreateFallbackTexture();
    TextureSamplerCapabilities GetSamplerCapabilities();
    ITextureSamplerPreparationState PrepareSamplers(IReadOnlyCollection<TextureSamplerSettings> profiles);
}

internal interface ITextureSamplerPreparationState
{
    bool IsCompleted { get; }
    bool Succeeded { get; }
    string? Error { get; }
    void Complete();
    void Fail(string error);
}

[ModuleServiceContract("Engine", "Renderer")]
internal interface IRenderDiagnosticsServices
{
    IEngineDiagnosticsSink Diagnostics { get; }
    IOverlayFrameSource OverlayFrames { get; }
}

[ModuleServiceContract("Graphics", "Renderer")]
internal interface IGraphicsDebugState
{
    bool VerticesEnabled { get; }
    bool IndicesEnabled { get; }
    bool TexturesEnabled { get; }
}
