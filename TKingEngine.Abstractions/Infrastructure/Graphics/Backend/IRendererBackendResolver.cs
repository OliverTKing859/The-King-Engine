using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     🤝 Contract for resolving concrete rendering backends based on graphics settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The resolver encapsulates the selection logic required to instantiate an <see cref="IRendererBackend"/>
    ///         without exposing concrete backend implementations to higher-level modules.
    ///     </para>
    ///     <para>
    ///         ⚙️ <i>Behavior:</i> It receives runtime <see cref="GraphicsBackendSettings"/> and maps them to the appropriate
    ///         backend factory or instance.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IRendererBackend"/>
    ///         <seealso cref="GraphicsBackendSettings"/>
    ///     </para>
    /// </remarks>
    public interface IRendererBackendResolver
    {
        /// <summary>
        ///     🛠️ Selects and constructs an <see cref="IRendererBackend"/> matching the provided settings.
        /// </summary>
        /// <param name="settings">📦 <i>Graphics backend configuration settings driving backend selection.</i></param>
        /// <returns>🖥️ <i>Returns a constructed renderer backend instance.</i></returns>
        /// <exception cref="NotSupportedException">💥 <i>Thrown when no backend factory is registered for the provided settings type.</i></exception>
        IRendererBackend Resolve(GraphicsBackendSettings settings);
    }
}
