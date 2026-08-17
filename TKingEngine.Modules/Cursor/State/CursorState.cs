using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Cursor.Device;
using TKingEngine.Internal.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Cursor.State
{
    /// <summary>
    ///     📦 The <b>CursorState</b> maintains the current <see cref="CursorMode"/>,
    ///     delegates platform-specific cursor operations to <see cref="ICursorDevice"/>,
    ///     and resets accumulated mouse delta values during cursor mode transitions.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>CursorState</b> manager tracks the current <see cref="CursorMode"/>, delegates low-level platform calls to the 
    ///         underlying <see cref="ICursorDevice"/>, and resets delta spikes upon mode transitions.
    ///     </para>
    ///     <para>
    ///         Runtime confinement rules are executed during window boundary validation phases:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="SetCursorMode"/></term>
    ///                 <description>⚙️ <i>Updates active cursor mode and resets input delta accumulated during mode transitions.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="ApplyConfinement"/></term>
    ///                 <description>🗺️ <i>Clamps mouse position within window bounds when confinement modes are active.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="CursorMode"/>
    ///         <seealso cref="ICursorDevice"/>
    ///         <seealso cref="IInputMouseState"/>
    ///         <seealso cref="IWindowHost"/>
    ///     </para>
    /// </remarks>
    internal sealed class CursorState : ICursorState
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "Manager";

        /// <summary>📦 <i>Real-time mouse input state supplier.</i></summary>
        private readonly IInputMouseState     mouseState;
        /// <summary>🪟 <i>Window host interface providing boundary metrics.</i></summary>
        private readonly IWindowContext       windowContext;
        /// <summary>🪟 <i>Window host interface providing boundary metrics.</i></summary>
        private readonly IWindow              window;
        /// <summary>🛠️ <i>Internal cursor device control abstraction.</i></summary>
        private readonly ICursorDeviceControl deviceControl;
        /// <summary>⚙️ <i>Input sub-system interface for delta manipulation.</i></summary>
        private readonly IMouseDeltaControl   deltaControl;

        /// <summary>🖱️ <i>Currently active cursor operation mode.</i></summary>
        private CursorMode currentMode = CursorMode.Visible;

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Gets the currently tracked cursor mode.</summary>
        public CursorMode CurrentMode => currentMode;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="CursorState"/> class with the required cursor device, input services, window context, and logging infrastructure.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging instance used for cursor state diagnostics.</i></param>
        /// <param name="mouseState">📦 <i>Real-time mouse state provider.</i></param>
        /// <param name="window">🪟 <i>Window host providing bounding rectangle metrics.</i></param>
        /// <param name="deviceControl">🛠️ <i>Internal cursor device control abstraction.</i></param>
        /// <param name="deltaControl">⚙️ <i>Input pipeline control interface for resetting input deltas.</i></param>
        public CursorState(
            ILogger              logger,
            IInputMouseState     mouseState,
            IWindowContext       windowContext,
            IWindow              window,
            ICursorDeviceControl deviceControl,
            IMouseDeltaControl   deltaControl
            )
        {
            this.logger        = logger;
            this.mouseState    = mouseState;
            this.windowContext = windowContext;
            this.window        = window;
            this.deviceControl = deviceControl;
            this.deltaControl  = deltaControl;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Updates the active cursor mode, dispatches backend changes, and resets accumulated mouse deltas.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Dispatches the new mode to the underlying <see cref="ICursorDevice"/> and invokes 
        ///         <see cref="IInput.DeltaPositionReset"/> to eliminate motion spikes caused by OS-level pointer resets.
        ///     </para>
        /// </remarks>
        /// <param name="cursorMode">🖱️ <i>The target cursor mode to apply.</i></param>
        public void SetCursorMode(CursorMode cursorMode)
        {
            currentMode = cursorMode;

            // ═══ Delegate mode change to backend device (NO Silk.NET here)awd 
            deviceControl.SetMode(cursorMode);

            // ═══ Prevent delta spike from mode-change cursor jump
            deltaControl.MouseDeltaControl();

            logger.Debug(
                LogCategory,
                LogContext,
                $"Cursor mode set to '{cursorMode}'"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖱️ Retrieves the currently configured cursor mode.
        /// </summary>
        /// <returns>The active <see cref="CursorMode"/> value.</returns>
        public CursorMode GetCursorMode()
            => currentMode;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFINEMENT LOGIC
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Constrains the platform cursor to the application window when confined cursor modes are active.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Reads the current cursor position, clamps it against the window bounds,
        ///         and only forwards a corrected position to <see cref="ICursorDevice.ConstrainPosition"/>
        ///         when the cursor has left the permitted area.
        ///     </para>
        /// </remarks>
        public void ApplyConfinement()
        {
            if (currentMode != CursorMode.Confined &&
                currentMode != CursorMode.ConfinedHidden)
                return;

            var pos  = mouseState.Position;
            var size = window.Size;

            var clampedX = Math.Clamp(pos.X, 0, size.X);
            var clampedY = Math.Clamp(pos.Y, 0, size.Y);

            // ═══ Only teleport when cursor is actually outside window bounds
            if (clampedX != pos.X || clampedY != pos.Y)
            {
                deviceControl.ConstrainPosition(
                    new Vec2F<double>(
                        clampedX,
                        clampedY
                    )
                );
            }
        }
    }
}