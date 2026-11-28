using TKingEngine.API.Core.Event;
using TKingEngine.Composition.Services.Registry;
using TKingEngine.Infrastructure.Graphics.Backend.Services;
using TKingEngine.Infrastructure.Cursor.Backend.Services;
using TKingEngine.Infrastructure.Image.Backend.Services;
using TKingEngine.Infrastructure.Input.Backend.Services;
using TKingEngine.Infrastructure.Window.Backend.Services;
using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Root.Engine.Composition.Services;

/// <summary>Registers technical services required by the module composition.</summary>
internal sealed class ServiceRegistration
{
    public void Register(
        IServiceRegistry services,
        IEventBus eventBus,
        IEngineThreadingContext threading)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(threading);

        services.Register<IEventBus>(eventBus);
        services.Register<IEngineThreadingContext>(threading);
        services.Register<IWindowBackendServices>(new WindowBackendServices());
        services.Register<IInputBackendServices>(new InputBackendServices());
        services.Register<ICursorBackendServices>(new CursorBackendServices());
        services.Register<IImageBackendServices>(new ImageBackendServices());
        services.Register<IGraphicsBackendServices>(new GraphicsBackendServices());
    }
}
