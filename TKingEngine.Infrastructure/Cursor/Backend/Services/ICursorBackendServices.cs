using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Input;

using TKingEngine.Internal.Composition.Service;
using TKingEngine.Internal.Window;

namespace TKingEngine.Internal.Cursor.Backend
{
    /// <summary>
    ///     🧷 Contract providing entry-point factory operations for cursor backend resolvers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Exposes higher-level construction methods for setting up cursor backend infrastructure
    ///         without exposing internal wiring types directly to consuming engine modules.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="ICursorBackendResolver"/>
    ///         <seealso cref="IWindowContext"/>
    ///         <seealso cref="IInput"/>
    ///     </para>
    /// </remarks>
    internal interface ICursorBackendServices : IService
    {
        /// <summary>
        ///     🏗️ Creates and configures a new <see cref="ICursorBackendResolver"/> instance.
        /// </summary>
        /// <param name="windowInputContext">🪟 <i>Deferred native window input context handle.</i></param>
        /// <param name="deltaControl">🖱️ <i>Deferred input delta reset controller.</i></param>
        /// <param name="logger">🖨️ <i>Logger instance for backend lifecycle diagnostics.</i></param>
        /// <returns>🛠️ <i>A fully constructed backend resolver instance.</i></returns>
        ICursorBackendResolver CreateResolver(
            IWindowContext      windowContext,
            IMouseDeltaControl  deltaControl,
            ILogger             logger
        );
    }
}
