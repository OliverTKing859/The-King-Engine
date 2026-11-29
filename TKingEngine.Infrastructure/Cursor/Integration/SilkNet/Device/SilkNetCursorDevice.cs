using Silk.NET.Input;

using System.Numerics;
using TKingEngine.Infrastructure.Cursor.Integration.SilkNet.Converter;
using TKingEngine.Internal.Cursor.Device;

using TKingEngine.Mathematics.Albredo.Vector2;

using EngineCursorMode = TKingEngine.API.Module.Cursor.Modes.CursorMode;

namespace TKingEngine.Infrastructure.Cursor.Integration.SilkNet.Device
{
    /// <summary>
    ///     🧱 Concrete Silk.NET backend implementing the <see cref="ICursorDevice"/> interface.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🛠️ Provides the Silk.NET infrastructure implementation for applying
    ///         cursor operations to the underlying mouse device.
    ///     </para>
    ///
    ///     <para>
    ///         🖱️ Supports changing the hardware cursor mode and applying cursor
    ///         position changes through the associated <see cref="IMouse"/> instance.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="ICursorDevice"/>
    ///         <seealso cref="IMouse"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetCursorDevice : ICursorDevice
    {
        // ════════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ <i>Silk.NET mouse interface used to modify the hardware cursor.</i></summary>
        private readonly IMouse? _mouse;

        // ════════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetCursorDevice"/> class
        ///     with the specified Silk.NET mouse interface.
        /// </summary>
        /// <param name="mouse">🖱️ <i>Silk.NET mouse interface used for hardware cursor operations.</i></param>
        internal SilkNetCursorDevice(IMouse? mouse)
        {
            this._mouse = mouse;
        }

        // ════════════════════════════════════════════════════════════════════════════════════
        // ICURSORDEVICE
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void SetMode(EngineCursorMode cursorMode)
        {
            if (_mouse is null)
                return;

            var cursor = _mouse.Cursor;

            if (cursor is null)
                return;

            _mouse.Cursor.CursorMode = CursorConverter.ToSilkNetMode(cursorMode);
        }

        // ════════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void ConstrainPosition(Vec2F<double> position)
        {
            if (_mouse is null)
                return;

            _mouse.Position = new Vector2(
                (float)position.X,
                (float)position.Y
            );
        }
    }
}
