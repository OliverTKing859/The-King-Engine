using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Handle;

namespace TKingEngine.Abstractions.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     Encapsulates the creation of RendererContext and RendererBackendResolver.
    ///     RendererModule only recognizes this interface and passes exclusively
    ///     data that it already possesses (window handle, eventBus, logger).
    ///     RendererContext or RendererBackendResolver is never referenced directly.
    /// </summary>
    public interface IRendererBackendServices
    {
        IRendererBackendResolver CreateResolver(
            Func<INativeWindowHandle> windowHandleProvider,
            Func<IEventBus>           eventBusProvider,
            ILogger                   logger
            );
    }
}
