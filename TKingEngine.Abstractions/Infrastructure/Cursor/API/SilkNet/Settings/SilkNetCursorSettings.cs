using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Cursor.API.SilkNet.Settings
{
    /// <summary>
    ///     🧱 Concrete marker settings for selecting and initializing the Silk.NET cursor backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Used during backend resolution to route cursor handling directly to the Silk.NET implementation seam.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="CursorBackendSettings"/>
    ///     </para>
    /// </remarks>
    public sealed class SilkNetCursorSettings : CursorBackendSettings { }
}
