using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Input;

using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Window;

using TKingEngine.Infrastructure.Cursor.Backend.Resolver;

namespace TKingEngine.Infrastructure.Cursor.Backend.Services
{
    /// <summary>
    ///     🧷 Defines the service contract for creating cursor backend resolvers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🏗️ Provides the entry point for constructing cursor backend resolution infrastructure
    ///         without exposing the internal composition of the resolver to consuming engine modules.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="ICursorBackendResolver"/>
    ///         <seealso cref="IWindowContext"/>
    ///         <seealso cref="IMouseDeltaControl"/>
    ///         <seealso cref="ILogger"/>
    ///     </para>
    /// </remarks>
    [ModuleContractPolicy("Engine", "Cursor")]
    public interface ICursorBackendServices
    {
        /// <summary>
        ///     🏗️ Creates a new <see cref="ICursorBackendResolver"/> using the supplied runtime dependencies.
        /// </summary>
        /// <param name="windowContext">🪟 <i>Window context required by the cursor backend infrastructure.</i></param>
        /// <param name="deltaControl">🖱️ <i>Controller used for mouse input delta reset operations.</i></param>
        /// <param name="logger">🖨️ <i>Logger used for cursor backend diagnostics.</i></param>
        /// <returns>🛠️ <i>A configured cursor backend resolver.</i></returns>
        ICursorBackendResolver CreateResolver(
            IWindowContext      windowContext,
            IMouseDeltaControl  deltaControl,
            ILogger             logger
            );
    }
}
