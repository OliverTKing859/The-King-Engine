using System;

using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics
{
    public class RendererBackendServices : IRendererBackendServices
    {
        public IRendererBackendResolver CreateResolver(
            Func<INativeWindowHandle> windowHandleProvider,
            Func<IEventBus>           eventBusProvider,
            ILogger                   logger
            )
        {
            var rendererContext =
                new RendererContext(
                windowHandleProvider: windowHandleProvider,
                eventBusProvider:     eventBusProvider,
                logger:               logger
            );

            IRendererBackendResolver resolver =
                new RendererBackendResolver(
                rendererContext,
                logger
            );

            return resolver;
        }
    }
}
