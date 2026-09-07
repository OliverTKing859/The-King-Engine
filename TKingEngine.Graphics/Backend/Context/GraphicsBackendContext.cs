using TKingEngine.Graphics.Data;
using TKingEngine.Internal.Graphics.Config;

namespace TKingEngine.Graphics.Backend.Context
{
    /// <summary>
    ///     📒 Deferred construction context providing the dependencies required to create
    ///     concrete graphics backend instances during engine activation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 Stores the native surface information and graphics configuration required
    ///         by the graphics backend construction process.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="GraphicsSurfaceInfo"/>
    ///         <seealso cref="GraphicsConfig"/>
    ///     </para>
    /// </remarks>
    internal sealed class GraphicsBackendContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 Native graphics surface information used during backend construction.</summary>
        public GraphicsSurfaceInfo Surface { get; }

        /// <summary>⚙️ Graphics configuration supplied to the backend construction process.</summary>
        public GraphicsConfig      Config  { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GraphicsBackendContext"/> class
        ///     with the required surface information and graphics configuration.
        /// </summary>
        /// <param name="surface">🪟 <i>Native graphics surface information used by the graphics backend.</i></param>
        /// <param name="config">⚙️ <i>Graphics configuration supplied to the backend construction process.</i></param>
        public GraphicsBackendContext(
            GraphicsSurfaceInfo surface,
            GraphicsConfig      config
            )
        {
            ArgumentNullException.ThrowIfNull(surface);
            ArgumentNullException.ThrowIfNull(config);

            Surface = surface;
            Config  = config;
        }
    }
}
