using EngineCursorMode  = TKingEngine.API.Module.Cursor.Modes.CursorMode;
using SilkNetCursorMode = Silk.NET.Input.CursorMode;

namespace TKingEngine.Infrastructure.Cursor.Integration.SilkNet.Converter
{
    /// <summary>
    ///     🛠️ Converts engine-defined cursor modes into their corresponding Silk.NET cursor modes.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🗺️ Provides a unidirectional mapping from <see cref="EngineCursorMode"/>
    ///         to <see cref="SilkNetCursorMode"/> for translating engine cursor states
    ///         into platform-supported cursor modes.
    ///     </para>
    ///
    ///     <para>
    ///         🧠 Engine-specific confinement modes are represented through their closest
    ///         Silk.NET equivalents. The actual cursor confinement is handled separately
    ///         by the engine cursor pipeline.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="EngineCursorMode"/>
    ///         <seealso cref="SilkNetCursorMode"/>
    ///     </para>
    /// </remarks>
    internal static class CursorConverter
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // ENGINE → SILK. NET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🗺️ Converts an engine cursor mode into the closest supported <see cref="SilkNetCursorMode"/>.</summary>
        /// <param name="CursorMode">🗺️ <i>Engine-defined cursor mode to convert.</i></param>
        /// <returns>The corresponding <see cref="SilkNetCursorMode"/> representation.</returns>
        internal static SilkNetCursorMode ToSilkNetMode(EngineCursorMode CursorMode)
            => CursorMode switch
        {
            EngineCursorMode.Visible        => SilkNetCursorMode.Normal,
            EngineCursorMode.Hidden         => SilkNetCursorMode.Hidden,
            EngineCursorMode.Locked         => SilkNetCursorMode.Disabled,

            // ═══ Silk. NET / GLFW provides no native cursor confinement.
            // ═══ Cursor confinement (bounding box clamping) is handled
            // ═══ separately by CursorManager at the engine layer.
            EngineCursorMode.Confined       => SilkNetCursorMode.Normal,
            EngineCursorMode.ConfinedHidden => SilkNetCursorMode.Hidden,

            _ => throw new ArgumentOutOfRangeException(
                nameof(CursorMode),
                CursorMode,
                "Unknown cursor mode."
                )
        };
    }
}
