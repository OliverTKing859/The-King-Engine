using TKingEngine.Internal.Cursor.Settings;

namespace TKingEngine.Infrastructure.Cursor.Backend.Resolver
{
    /// <summary>
    ///     🛠️ Defines the resolution contract for creating concrete cursor backend instances from cursor settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 Converts abstract <see cref="CursorSettings"/> into a concrete
    ///         <see cref="ICursorBackend"/> implementation.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="CursorSettings"/>
    ///         <seealso cref="ICursorBackend"/>
    ///     </para>
    /// </remarks>
    internal interface ICursorBackendResolver
    {
        /// <summary>
        ///     🛠️ Resolves a concrete <see cref="ICursorBackend"/> implementation for the specified cursor settings.
        /// </summary>
        /// <param name="settings">📦 <i>Cursor settings determining the backend implementation to resolve.</i></param>
        /// <returns>🛠️ <i>The resolved cursor backend implementation.</i></returns>
        /// <exception cref="System.NotSupportedException">
        ///     💥 <i>Thrown when no backend implementation is registered for the provided settings type.</i>
        /// </exception>
        ICursorBackend Resolve(CursorSettings settings);
    }
}
