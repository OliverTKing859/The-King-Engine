using System;
using System.Collections.Generic;
using System.Text;
using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Graphics.Backend.Resolver
{
    /// <summary>
    ///     🤝 Contract for resolving concrete graphics backend implementations based on abstract backend settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as the central architectural composition seam between higher-level module layers
    ///         and low-level graphics infrastructure subsystems.
    ///     </para>
    ///
    ///     <para>
    ///         Implementations analyze abstract configuration objects to dynamically map and construct
    ///         the appropriate graphics backend without exposing backend-specific instantiation details.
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
        /// <summary>
        ///     🛠️ Resolves an <see cref="IGraphicsBackend"/> matching the provided backend settings.
        /// </summary>
        /// <param name="settings">📦 <i>Abstract graphics backend configuration settings.</i></param>
        /// <returns>Resolved concrete graphics backend implementation instance.</returns>
        IGraphicsBackend Resolve(GraphicsSettings settings);
    }
}
