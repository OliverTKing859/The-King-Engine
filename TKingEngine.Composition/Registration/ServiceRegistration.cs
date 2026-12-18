using TKingEngine.API.Core.Event;
using TKingEngine.Core.Services;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Image;
using TKingEngine.Modules.Cursor.Contracts;
using TKingEngine.Modules.Graphics.Contracts;
using TKingEngine.Modules.Input.Contracts;
using TKingEngine.Modules.Window.Contracts;
using TKingEngine.Core.Threading;
using TKingEngine.Infrastructure.Graphics.Backend.Services;
using TKingEngine.Infrastructure.Cursor.Backend.Services;
using TKingEngine.Infrastructure.Image.Backend.Services;
using TKingEngine.Infrastructure.Input.Backend.Services;
using TKingEngine.Infrastructure.Window.Backend.Services;
using TKingEngine.Infrastructure.ShaderCompiler.Services;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Infrastructure.ImGui;

namespace TKingEngine.Composition.Registration;

/// <summary>Registers technical services required by the module composition.</summary>
internal sealed class ServiceRegistration
{
    public void Register(
        IServiceRegistry services,
        IEventBus eventBus,
        IEngineThreadingContext threading,
        WorkerPool workerPool,
        IEngineDiagnosticsSink diagnostics,
        IEngineGameThreadServices gameThreadServices)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(threading);
        ArgumentNullException.ThrowIfNull(workerPool);
        ArgumentNullException.ThrowIfNull(diagnostics);
        ArgumentNullException.ThrowIfNull(gameThreadServices);

        services.Register<IEventBus>(eventBus);
        services.Register<IEngineThreadingContext>(threading);
        services.Register<IEngineWorkerPool>(workerPool);
        services.Register<IEngineDiagnosticsSink>(diagnostics);
        services.Register<IEngineGameThreadServices>(gameThreadServices);
        services.Register<IWindowBackendServices>(new WindowBackendServices());
        services.Register<IInputBackendServices>(new InputBackendServices());
        services.Register<ICursorBackendServices>(new CursorBackendServices());
        services.Register<IImageBackendServices>(new ImageBackendServices());
        services.Register<IGraphicsBackendServices>(new GraphicsBackendServices());
        services.Register<IOverlayBackendFactory>(new ImGuiOverlayBackendFactory());
        services.Register<IShaderCompilerServices>(new ShaderCompilerServices());
    }
}
