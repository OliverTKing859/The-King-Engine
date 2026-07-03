using EngineCursorMode =
    TKingEngine.Abstractions.Module.Cursor.Modes.CursorMode;

using SilkNetCursorMode =
    Silk.NET.Input.CursorMode;

namespace TKingEngine.Infrastructure.Cursor.API.SilkNet.Converter
{
    /// <summary>
    ///     🔁 Pure static mapping between Silk.NET cursor modes and engine cursor modes.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This is the ONLY place where Silk.NET ↔ Engine cursor mode conversion occurs.
    ///         No state, no logic — mapping only.
    ///     </para>
    ///
    ///     <para>
    ///         <c>Confined</c> and <c>ConfinedHidden</c> have no native Silk.NET equivalent.
    ///         They are implemented as <c>Normal</c>/<c>Hidden</c> at the platform level,
    ///         with confinement clamping applied in <c>CursorManager</c> (engine layer).
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (Silk.NET seam).
    ///     </para>
    /// </remarks>
    internal static class CursorConverter
    {
        // ════════════════════════════════════════════════════════════════════
        // ENGINE → SILK.NET
        // ════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔁 Converts an engine <see cref="EngineCursorMode"/> to the
        ///     corresponding <see cref="SilkCursorMode"/>.
        /// </summary>
        internal static SilkNetCursorMode ToSilkNetMode(
            EngineCursorMode CursorMode
            ) => CursorMode switch
        {
            EngineCursorMode.Visible        => SilkNetCursorMode.Normal,
            EngineCursorMode.Hidden         => SilkNetCursorMode.Hidden,
            EngineCursorMode.Locked         => SilkNetCursorMode.Disabled,

            // ═══ No native Silk.NET / GLFW confined support
            // ═══ Confinement clamping is handled by CursorManager (engine layer)
            EngineCursorMode.Confined       => SilkNetCursorMode.Normal,
            EngineCursorMode.ConfinedHidden => SilkNetCursorMode.Hidden,

            _ => SilkNetCursorMode.Normal
        };
    }
}
