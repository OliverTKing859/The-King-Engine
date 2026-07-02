using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.Handle;

namespace TKingEngine.Abstractions.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     ⚙️ Entry-point abstraction for renderer backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The renderer module interacts only with this abstraction.
    ///         Internal types such as <see cref="RendererBackendContext"/> and
    ///         <see cref="RendererBackendResolver"/> are never referenced
    ///         by higher-level modules.
    ///     </para>
    /// </remarks>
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
