using TKingEngine.API.Core.Event;
using TKingEngine.Composition.Services.Registry;
using TKingEngine.Graphics.Backend.Services;
using TKingEngine.Infrastructure.Cursor.Backend.Services;
using TKingEngine.Infrastructure.Image.Backend.Services;
using TKingEngine.Infrastructure.Input.Backend.Services;
using TKingEngine.Infrastructure.Window.Backend.Services;
using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Root.Engine.Composition;

namespace TKingEngine.Root.Engine.Services;

/// <summary>Registers technical services required by the module composition.</summary>
internal sealed class ServiceRegistration
{
    public void Register(IServiceRegistry services, IEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(eventBus);

        services.Register<IEventBus>(eventBus);
        services.Register<IWindowBackendServices>(new WindowBackendServices());
        services.Register<IInputBackendServices>(new InputBackendServices());
        services.Register<ICursorBackendServices>(new CursorBackendServices());
        services.Register<IImageBackendServices>(new ImageBackendServices());
        services.Register<IGraphicsBackendServices>(new GraphicsBackendServices());
    }
}
