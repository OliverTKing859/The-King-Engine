using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Cursor.API.SilkNet.Settings
{
    /// <summary>
    ///     ⚙️ Marker settings for the Silk.NET cursor backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Pass an instance of <see cref="SilkNetCursorSettings"/> to
    ///         <see cref="CursorBackendResolver.Resolve"/> to select the
    ///         Silk.NET cursor backend.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (Silk.NET seam).
    ///     </para>
    /// </remarks>
    public sealed class SilkNetCursorSettings :
        CursorBackendSettings { }
}
