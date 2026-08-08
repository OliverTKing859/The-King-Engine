using Silk.NET.Input;

using System.Numerics;

using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Devices;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Infrastructure.Cursor.API.SilkNet.Converter;
using TKingEngine.Mathematics.Albredo.Vector2;

using EngineCursorMode =
    TKingEngine.Abstractions.Module.Cursor.Modes.CursorMode;

namespace TKingEngine.Infrastructure.Cursor.API.SilkNet.Device
{
    /// <summary>
    ///     🧱 Concrete Silk.NET backend implementing <see cref="ICursorDevice"/> interface.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as the Silk.NET infrastructure backend for physical cursor operations.
    ///         It directly writes engine cursor operations to the Silk.NET input backend.
    ///     </para>
    ///     <para>
    ///         Whenever hardware cursor operations (mode alterations or position teleports) occur, 
    ///         this device invokes <see cref="IInput.DeltaPositionReset"/> on the input system 
    ///         to prevent unwanted mouse delta spikes in gameplay logic.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="ICursorDevice"/>
    ///         <seealso cref="IMouse"/>
    ///         <seealso cref="IInput"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetCursorDevice : ICursorDevice
    {
        // ════════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ <i>Silk.NET hardware mouse interface used for write-only cursor modifications.</i></summary>
        private readonly IMouse? mouse;
        /// <summary>⌨️ <i>Input system service used for delta suppression after cursor state transitions.</i></summary>
        private readonly IInput  deltaControl;

        // ════════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetCursorDevice"/> class with Silk.NET mouse interface and input controls.
        /// </summary>
        /// <param name="mouse">🖱️ <i>The underlying Silk.NET mouse instance, or <see langword="null"/> if uninitialized.</i></param>
        /// <param name="deltaControl">⌨️ <i>Input system service responsible for resetting pointer deltas.</i></param>
        internal SilkNetCursorDevice(
            IMouse? mouse,
            IInput  deltaControl
            )
        {
            this.mouse = mouse;
            this.deltaControl = deltaControl;
        }

        // ════════════════════════════════════════════════════════════════════════════════════
        // ICURSORDEVICE
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void SetMode(EngineCursorMode cursorMode)
        {
            if (mouse is null)
                return;

            var cursor = mouse.Cursor;

            if (cursor is null)
                return;

            mouse.Cursor.CursorMode = CursorConverter.ToSilkNetMode(cursorMode);

            // ═══ Prevent delta spike from mode-change cursor jump
            deltaControl.DeltaPositionReset();
        }

        // ════════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void ConstrainPosition(Vec2F<double> position)
        {
            if (mouse is null)
                return;

            mouse.Position = new Vector2(
                (float)position.X,
                (float)position.Y
            );

            // ═══ Prevent delta spike from teleport
            deltaControl.DeltaPositionReset();
        }
    }
}
