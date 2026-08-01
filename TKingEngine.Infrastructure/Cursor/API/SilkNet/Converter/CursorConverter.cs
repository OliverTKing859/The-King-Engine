using Silk.NET.GLFW;
using EngineCursorMode =
    TKingEngine.Abstractions.Module.Cursor.Modes.CursorMode;

using SilkNetCursorMode =
    Silk.NET.Input.CursorMode;

namespace TKingEngine.Infrastructure.Cursor.API.SilkNet.Converter
{
    /// <summary>
    ///     🛠️ Static conversion utility for translating engine cursor modes into Silk.NET cursor modes.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides unidirectional mapping from <see cref="EngineCursorMode"/> to
    ///         <see cref = "SilkNetCursorMode" />, translating the engine-defined cursor state
    ///         into the closest platform-supported cursor mode.
    ///     </para>
    ///     <para>
    ///         <see cref="EngineCursorMode.Confined"/> and <see cref="EngineCursorMode.ConfinedHidden"/> have no native Silk.NET or GLFW equivalents. 
    ///         They map directly to <see cref="SilkNetCursorMode.Normal"/> or <see cref="SilkNetCursorMode.Hidden"/> at the platform level, 
    ///         while bounding box confinement clamping is managed by the higher-level engine cursor pipeline.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="EngineCursorMode"/>
    ///         <seealso cref="SilkNetCursorMode"/>
    ///     </para>
    /// </remarks>
    internal static class CursorConverter
    {
        // ════════════════════════════════════════════════════════════════════
        // ENGINE → SILK.NET
        // ════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Maps an engine cursor state to the closest matching <see cref="SilkNetCursorMode"/>.
        /// </summary>
        /// <param name="CursorMode">🗺️ <i>The engine cursor state that should be translated into a platform cursor mode.</i></param>
        /// <returns>The closest platform-supported <see cref = "SilkNetCursorMode" /> representation.</returns>
        internal static SilkNetCursorMode ToSilkNetMode(EngineCursorMode CursorMode)
            => CursorMode switch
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
