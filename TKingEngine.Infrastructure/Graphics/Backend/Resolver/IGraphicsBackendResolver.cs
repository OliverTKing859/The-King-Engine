using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Graphics.Backend.Resolver
{
    /// <summary>
    ///     🤝 Contract for resolving concrete graphics backend implementations for the engine graphics infrastructure.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as the current composition seam between the engine-side graphics module and the
    ///         concrete backend implementation selected for the active runtime path.
    ///     </para>
    ///
    ///     <para>
    ///         Implementations analyze backend settings and construct the concrete backend without exposing
    ///         API-specific instantiation details to higher engine layers.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IGraphicsBackend"/>
    ///         <seealso cref="GraphicsSettings"/>
    ///     </para>
    /// </remarks>
    internal interface IGraphicsBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLUTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ Resolves an <see cref="IGraphicsBackend"/> matching the provided backend settings.
        /// </summary>
        /// <param name="settings">📦 <i>Abstract graphics backend configuration settings.</i></param>
        /// <returns>Resolved concrete graphics backend implementation instance.</returns>
        IGraphicsBackend Resolve(GraphicsSettings settings);
    }
}
