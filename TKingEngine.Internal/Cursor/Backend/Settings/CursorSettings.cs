using TKingEngine.Internal.Cursor.API.SilkNet.Settings;

namespace TKingEngine.Internal.Cursor.Backend.Settings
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
    ///         <seealso cref="SilkNetCursorSettings"/>
    ///     </para>
    /// </remarks>
    public abstract class CursorSettings { }
}
