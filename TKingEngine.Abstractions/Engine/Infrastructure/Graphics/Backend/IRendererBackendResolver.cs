using TKingEngine.Abstractions.Engine.Core.Event;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend.Settings;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;

namespace TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     Resolves the correct <see cref="IRendererBackend"/> based solely on
    /// the active <see cref="GraphicsBackendSettings"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    ///     The resolver owns ALL context required for backend construction
    ///     (window handle, event bus, logger, config). Callers provide
    ///     only the settings that select which backend to create.
    /// </para>
    /// <para>
    ///     Implementations live in <c>TKingEngine.Modules.Graphic</c>.
    ///     ROOT interacts only with this interface — never with concrete factories.
    /// </para>
    /// </remarks>
    ///     Layer: TKingEngine.Abstractions
    /// </remarks>
    public interface IRendererBackendResolver
    {
        /// <summary>
        ///     Selects the backend factory matching <paramref name="settings"/>,
        ///     constructs and returns a fully wired <see cref="IRendererBackend"/>.
        /// </summary>
        /// <param name="settings">
        ///     Active graphics backend settings (e.g. <c>VulkanSettings</c>,
        ///     <c>OpenGLSettings</c>). The concrete type determines which
        ///     factory is used.
        /// </param>
        /// <returns>
        ///     A fully constructed, ready-to-initialize backend.
        /// </returns>
        /// <exception cref="NotSupportedException">
        ///     Thrown when no factory is registered for the given settings type.
        /// </exception>
        IRendererBackend Resolve(GraphicsBackendSettings settings);
    }
}
