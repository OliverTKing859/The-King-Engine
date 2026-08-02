using TKingEngine.Abstractions.Infrastructure.Cursor.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Cursor.Backend
{
    /// <summary>
    ///     🛠️ Creates concrete cursor backend instances from abstract backend settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the core infrastructure seam responsible for converting declarative 
    ///         <see cref="CursorBackendSettings"/> into functional backend instances.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="CursorBackendSettings"/>
    ///         <seealso cref="ICursorBackend"/>
    ///     </para>
    /// </remarks>
    public interface ICursorBackendResolver
    {
        /// <summary>
        ///     🛠️ Resolves a concrete <see cref="ICursorBackend"/> instance matching the given configuration.
        /// </summary>
        /// <param name="settings">📦 <i>Abstract settings determining the concrete backend type.</i></param>
        /// <returns>🛠️ <i>Returns a configured backend instance ready for deferred device creation.</i></returns>
        /// <exception cref="System.NotSupportedException">💥 <i>Thrown when provided settings type is not mapped to a backend.</i></exception>
        ICursorBackend Resolve(CursorBackendSettings settings);
    }
}
