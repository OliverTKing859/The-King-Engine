using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Cursor.State;
using TKingEngine.Internal.Cursor.Device;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Cursor.State
{
    /// <summary>
    ///     🧱 Maintains the active <see cref="CursorMode"/> and coordinates cursor state operations
    ///     between the input, window, and cursor device systems.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 <i>The <b>CursorState</b> stores the currently active <see cref="CursorMode"/>
    ///         and delegates cursor mode changes and position constraints to the underlying
    ///         <see cref="ICursorDeviceControl"/>.</i>
    ///     </para>
    ///
    ///     <para>
    ///         ⚙️ <i>Changing the cursor mode also resets the accumulated mouse delta through
    ///         <see cref="IMouseDeltaControl"/> to prevent stale movement data from carrying
    ///         across the mode transition.</i>
    ///     </para>
    ///
    ///     <para>
    ///         🗺️ <i>Cursor confinement is applied only while the active mode is
    ///         <see cref="CursorMode.Confined"/> or <see cref="CursorMode.ConfinedHidden"/>.
    ///         The current mouse position is clamped against the window size and a corrected
    ///         position is forwarded to the cursor device only when the position lies outside
    ///         the permitted bounds.</i>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="ICursorState"/>
    ///         <seealso cref="CursorMode"/>
    ///         <seealso cref="IInputMouseState"/>
    ///         <seealso cref="ICursorDeviceControl"/>
    ///         <seealso cref="IMouseDeltaControl"/>
    ///         <seealso cref="IWindow"/>
    ///     </para>
    /// </remarks>
    internal sealed class CursorState : ICursorState
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger used for state resolution diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category assigned to cursor state resolution.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        /// <summary>🧭 <i>Logging context identifying the cursor state.</i></summary>
        private static readonly string      LogContext  = "Manager";

        /// <summary>📦 <i>Real-time mouse input state supplier.</i></summary>
        private readonly IInputMouseState     mouseState;
        /// <summary>🪟 <i>Window host interface providing boundary metrics.</i></summary>
        private readonly IWindow              window;
        /// <summary>🛠️ <i>Internal cursor device control abstraction.</i></summary>
        private readonly ICursorDeviceControl deviceControl;
        /// <summary>⚙️ <i>Input sub-system interface for delta manipulation.</i></summary>
        private readonly IMouseDeltaControl   deltaControl;
        private readonly Func<CursorMode, bool>? requestPlatformMode;
        private readonly Func<Vec2F<double>, bool>? requestPlatformPosition;

        /// <summary>🔒 <i>🔒 Attaches the cursor confinement capability provided by the resolved backend.</i></summary>
        private          ICursorConfinementCapability? confinementCapability;

        /// <summary>🖱️ <i>Currently active cursor operation mode.</i></summary>
        private CursorMode currentMode = CursorMode.Visible;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="CursorState"/> class with the
        ///     required cursor, input, window, and logging dependencies.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging instance used for cursor state diagnostics.</i></param>
        /// <param name="mouseState">📦 <i>Mouse state provider supplying the current cursor position.</i></param>
        /// <param name="window">🪟 <i>Window interface supplying the current window size.</i></param>
        /// <param name="deviceControl">🛠️ <i>Cursor device control used to apply cursor modes and constrained positions.</i></param>
        /// <param name="deltaControl">⚙️ <i>Input control used to reset accumulated mouse delta values.</i></param>
        public CursorState(
            ILogger                      logger,
            IInputMouseState             mouseState,
            IWindow                      window,
            ICursorDeviceControl         deviceControl,
            IMouseDeltaControl           deltaControl,
            Func<CursorMode, bool>?      requestPlatformMode = null,
            Func<Vec2F<double>, bool>?   requestPlatformPosition = null
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(mouseState);
            ArgumentNullException.ThrowIfNull(window);
            ArgumentNullException.ThrowIfNull(deviceControl);
            ArgumentNullException.ThrowIfNull(deltaControl);

            this.logger                = logger;
            this.mouseState            = mouseState;
            this.window                = window;
            this.deviceControl         = deviceControl;
            this.deltaControl          = deltaControl;
            this.requestPlatformMode   = requestPlatformMode;
            this.requestPlatformPosition = requestPlatformPosition;
        }
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔒 Attaches the resolved cursor backend to the manager so that
        ///     native confinement capability can be queried during runtime.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Must be called after the backend has been resolved during the
        ///         engine activation phase, before the manager enters the runtime phase.
        ///     </para>
        /// </remarks>
        /// <param name="cursorBackend">🔒 <i>The resolved cursor backend to attach.</i></param>
        internal void AttachConfinementCapability(ICursorConfinementCapability capability)
        {
            ArgumentNullException.ThrowIfNull(capability);

            confinementCapability = capability;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SET CURSOR MODE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        /// <remarks>
        ///     <para>
        ///         ⚙️ <i>Updates the tracked cursor mode, delegates the mode to the cursor
        ///         device control, and resets accumulated mouse delta values to prevent
        ///         movement spikes caused by the mode transition.</i>
        ///     </para>
        /// </remarks>
        /// <param name="cursorMode">🖱️ <i>The cursor mode to set as the active mode.</i></param>
        public void SetCursorMode(CursorMode cursorMode)
        {
            if (requestPlatformMode is not null && !requestPlatformMode(cursorMode))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Cursor mode request '{cursorMode}' was rejected by the platform boundary.");
                return;
            }

            currentMode = cursorMode;

            if (requestPlatformMode is null)
                deviceControl.SetMode(cursorMode);

            // ═══ Prevent delta spike from mode-change cursor jump
            deltaControl.MouseDeltaControl();

            logger.Debug(
                LogCategory,
                LogContext,
                $"Cursor mode set to '{cursorMode}'"
            );
        }

        public void ApplyPlatformMode(CursorMode cursorMode)
            => deviceControl.SetMode(cursorMode);

        public void ApplyPlatformPosition(Vec2F<double> position)
            => deviceControl.ConstrainPosition(position);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        /// <returns>The active <see cref="CursorMode"/> value.</returns>
        public CursorMode GetCursorMode()
            => currentMode;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFINEMENT LOGIC
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        /// <remarks>
        ///     <para>
        ///         🗺️ <i>Applies cursor confinement for the supported confined modes by
        ///         clamping the current cursor position against the window bounds.</i>
        ///     </para>
        ///     <para>
        ///         The constrained position is forwarded to the cursor device only when
        ///         the current position lies outside the permitted window area.
        ///     </para>
        /// </remarks>
        public void ApplyConfinement()
        {
            if (confinementCapability is null || !confinementCapability.SupportsNativeConfinement)
                return;

            if (currentMode != CursorMode.Confined && currentMode != CursorMode.ConfinedHidden)
                return;

            var pos = mouseState.Position;
            var size = window.Size;

            var clampedX = Math.Clamp(pos.X, 0, size.X);
            var clampedY = Math.Clamp(pos.Y, 0, size.Y);

            // ═══ Only teleport when cursor is actually outside window bounds
            if (clampedX != pos.X || clampedY != pos.Y)
            {
                var clampedPosition = new Vec2F<double>(clampedX, clampedY);

                if (requestPlatformPosition is not null)
                    requestPlatformPosition(clampedPosition);
                else
                    deviceControl.ConstrainPosition(clampedPosition);
            }
        }
    }
}
