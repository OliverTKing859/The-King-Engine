namespace TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Settings
{
    /// <summary>
    ///     🏛️ Abstract base configuration contract for cursor management backends.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as a polymorphic baseline passed to resolver mechanisms to construct and select matching backend cursor services.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="TKingEngine.Abstractions.Infrastructure.Cursor.API.SilkNet.Settings.SilkNetCursorSettings"/>
    ///     </para>
    /// </remarks>
    public abstract class CursorBackendSettings { }
}
