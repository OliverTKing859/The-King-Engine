using TKingEngine.Abstractions.Composition;
using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.API;
using TKingEngine.Abstractions.Module.Window.Handle;

namespace TKingEngine.Abstractions.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     🤝 Composition service contract for instantiating backend resolution infrastructure.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as the high-level entry point abstraction for constructing renderer backend resolvers.
    ///         Higher-level modules interact exclusively with this service contract to avoid direct dependencies
    ///         on internal infrastructure context types.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IGraphicsBackendResolver"/>
    ///         <seealso cref="INativeWindowHandle"/>
    ///         <seealso cref="IEventBus"/>
    ///     </para>
    /// </remarks>
    public interface IGraphicsBackendServices : IService
    {
        /// <summary>
        ///     🏗️ Constructs a new <see cref="IGraphicsBackendResolver"/> bound to runtime dependencies.
        /// </summary>
        /// <param name="window">🪟 <i>Delivering the native window handle.</i></param>
        /// <param name="eventBus">🎆 <i>Delivering the central engine event bus.</i></param>
        /// <param name="logger">🖨️ <i>Logger instance dedicated to backend diagnostic tracing.</i></param>
        /// <returns>🛠️ <i>A fully wired renderer backend resolver instance.</i></returns>
        IGraphicsBackendResolver CreateResolver(
            IWindow   window,
            IEventBus eventBus,
            ILogger   logger
        );
    }
}
