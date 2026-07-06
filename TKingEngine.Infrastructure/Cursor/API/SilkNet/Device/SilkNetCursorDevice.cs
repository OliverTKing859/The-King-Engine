using Silk.NET.Input;

using System.Numerics;

using TKingEngine.Abstractions.Module.Input.API;

using SilkCursorMode =
    Silk.NET.Input.CursorMode;
using EngineCursorMode =
    TKingEngine.Abstractions.Module.Cursor.Modes.CursorMode;

using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Devices;
using TKingEngine.Abstractions.Core.Mathematics;

namespace TKingEngine.Infrastructure.Cursor.API.SilkNet.Device
{
    /// <summary>
    ///     ⚙️ Silk.NET implementation of <see cref="ICursorDevice"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Handles ALL hardware cursor writes:
    ///         cursor mode changes and position teleports.
    ///     </para>
    ///
    ///     <para>
    ///         Calls <see cref="IInputMouseDeltaControl.DeltaPositionReset"/>
    ///         after every write to suppress delta spikes.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (Silk.NET seam).
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetCursorDevice :
        ICursorDevice
    {
        // ════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════
        // ═══ 🖱️ Silk.NET mouse for cursor control (write-only — no events subscribed)
        private readonly IMouse? mouse;
        // ═══ 🎯 Delta suppression capability
        private readonly IInput  deltaControl;

        // ════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════
        internal SilkNetCursorDevice(
            IMouse? mouse,
            IInput  deltaControl
            )
        {
            this.mouse        = mouse;
            this.deltaControl = deltaControl;
        }

        // ════════════════════════════════════════════════════════════════
        // ICURSORDEVICE
        // ════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void SetMode(
            EngineCursorMode cursorMode
            )
        {
            if (mouse is null)
                return;

            mouse.Cursor.CursorMode = ToSilkCursorMode(cursorMode);

            // ═══ Prevent delta spike from mode-change cursor jump
            deltaControl.DeltaPositionReset();
        }

        /// <inheritdoc />
        public void ConstrainPosition(
            Vec2D<float> position
            )
        {
            if (mouse is null)
                return;

            mouse.Position = new Vector2(
                position.X,
                position.Y
            );

            // ═══ Prevent delta spike from teleport
            deltaControl.DeltaPositionReset();
        }

        // ════════════════════════════════════════════════════════════════
        // CURSOR MODE CONVERSION
        // ════════════════════════════════════════════════════════════════
        private static SilkCursorMode ToSilkCursorMode(
            EngineCursorMode cursorMode
            )
            => cursorMode switch
        {
            EngineCursorMode.Visible        => SilkCursorMode.Normal,
            EngineCursorMode.Hidden         => SilkCursorMode.Hidden,
            EngineCursorMode.Locked         => SilkCursorMode.Disabled,
            EngineCursorMode.Confined       => SilkCursorMode.Normal,
            EngineCursorMode.ConfinedHidden => SilkCursorMode.Hidden,
            _ => SilkCursorMode.Normal
        };
    }
}
