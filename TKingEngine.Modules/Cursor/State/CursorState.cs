using TKingEngine.Abstractions.Core.Math;
using TKingEngine.Abstractions.Core.Mathematics;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Devices;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Cursor.Modes;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Window.API;

namespace TKingEngine.Modules.Cursor.State
{
    public sealed class CursorState
    {

        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly        ILogger     logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "Manager";

        // ═══ 📦 Real-time mouse state (Position, Delta) from InputFacade
        private readonly IInputMouseState             mouseState;
        // ═══ 🪟 Window size for confinement bounds
        private readonly IWindowHost                  windowHost;
        // ═══ ⚙️ Platform cursor device — mode + teleport (NO Silk.NET here)
        private readonly ICursorDevice                cursorDevice;
        // ═══ 🎯 Delta suppression — backend capability contract
        private readonly IInput                       input;

        // ═══ 🎯 Currently active cursor mode
        private CursorMode currentMode =CursorMode.Visible;

        // ════════════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════════════
        /// <summary>Gets the currently active cursor mode.</summary>
        public CursorMode CurrentMode => currentMode;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public CursorState(
            ILogger          logger,
            IInputMouseState mouseState,
            IWindowHost      windowHost,
            ICursorDevice    cursorDevice,
            IInput           input
            )
        {
            this.logger       = logger;
            this.mouseState   = mouseState;
            this.windowHost   = windowHost;
            this.cursorDevice = cursorDevice;
            this.input        = input;
        }

        public void SetCursorMode(
            CursorMode cursorMode
            )
        {
            currentMode = cursorMode;

            // ═══ Delegate mode change to backend device (NO Silk.NET here)
            cursorDevice.SetMode(cursorMode);

            // ═══ Prevent delta spike from mode-change cursor jump
            input.DeltaPositionReset();

            logger.Debug(
                LogCategory,
                LogContext,
                $"Cursor mode set to '{cursorMode}'"
            );
        }

        public CursorMode GetCursorMode()
            => currentMode;


        // ════════════════════════════════════════════════════════════
        // CONFINEMENT LOGIC
        // ════════════════════════════════════════════════════════════
        public void ApplyConfinement()
        {
            if (currentMode
                != CursorMode.Confined
                && currentMode
                != CursorMode.ConfinedHidden)
                return;

            var pos  = mouseState.Position;
            var size = windowHost.Size;

            var clampedX = Math.Clamp(pos.X, 0f, size.X);
            var clampedY = Math.Clamp(pos.Y, 0f, size.Y);

            // ═══ Only teleport when cursor is actually outside window bounds
            if (clampedX != pos.X || clampedY != pos.Y)
            {
                cursorDevice.ConstrainPosition(
                    new Vec2D<float>(clampedX, clampedY)
                );
            }
        }
    }
}