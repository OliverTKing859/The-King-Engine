using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Handle;

namespace TKingEngine.Abstractions.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     ⚙️ Factory abstraction responsible for creating renderer backend
    ///     execution components without exposing internal implementation types.
    ///     
    ///     <para>
    ///         The renderer module interacts only with this abstraction and
    ///         provides already-available dependencies such as the window handle,
    ///         event bus, and logger.
    ///     </para>
    ///     
    ///     <para>
    ///         Neither <see cref="RendererContext"/> nor
    ///         <see cref="RendererBackendResolver"/> are referenced directly
    ///         by higher-level modules.
    ///     </para>
    /// </summary>
    public interface IRendererBackendServices
    {
        /// <summary>
        ///     🧠 Creates a fully initialized renderer backend resolver
        ///     using the provided runtime dependencies.
        /// </summary>
        /// <param name="windowHandleProvider">
        ///     Factory function providing the native window handle.
        /// </param>
        /// <param name="eventBusProvider">
        ///     Factory function providing the engine event bus instance.
        /// </param>
        /// <param name="logger">
        ///     Logger used for initialization and backend diagnostics.
        /// </param>
        /// <returns>
        ///     Fully constructed renderer backend resolver instance.
        /// </returns>
        IRendererBackendResolver CreateResolver(
            Func<INativeWindowHandle> windowHandleProvider,
            Func<IEventBus>           eventBusProvider,
            ILogger                   logger
            );
    }
}
