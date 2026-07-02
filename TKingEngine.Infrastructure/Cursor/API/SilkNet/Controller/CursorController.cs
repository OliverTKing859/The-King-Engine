using Silk.NET.Input;

using System;
using System.Numerics;
using TKingEngine.Abstractions.Infrastructure.Cursor.API.SilkNet.Controller;
using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Mouse;

using EngineCursorMode = TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Cursor.Modes.CursorMode;
using SilkCursorMode = Silk.NET.Input.CursorMode;

namespace TKingEngine.Infrastructure.Cursor.API.SilkNet.Controller
{
    /// <summary>
    ///     Silk.NET based implementation of <see cref="ICursorController"/>.
    /// </summary>
    /// <remarks>
    ///     Responsible for translating engine-level cursor states into platform-specific
    ///     Silk.NET cursor modes and handling manual confinement logic when native
    ///     OS support is missing.
    /// </remarks>
    public sealed class CursorController //: ICursorController
    {/*
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Native window abstraction used for bounds and resolution queries
        private readonly IWindow window;
        // ═══ Raw Silk.NET mouse device for direct cursor control
        private readonly IMouse  mouse;

        // ═══ Engine mouse wrapper used for delta correction and input stability fixes
        private readonly MouseDevice mouseDevice;

        /// <inheritdoc/>
        public EngineCursorMode CurrentMode { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="CursorController"/>.
        /// </summary>
        /// <param name="window">Engine window abstraction used for bounds calculations.</param>
        /// <param name="mouse">Raw Silk.NET mouse device.</param>
        /// <param name="mouseDevice">Engine mouse device wrapper for delta control.</param>
        public CursorController(
            IWindow     window,
            IMouse      mouse,
            MouseDevice mouseDevice
            )
        {
            this.window      = window;
            this.mouse       = mouse;
            this.mouseDevice = mouseDevice;
        }

        // ════════════════════════════════════════════════════════════
        // CURSOR MODES
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void SetCursorMode(EngineCursorMode cursorMode)
        {
            CurrentMode = cursorMode;

            // ═══ Prevent delta spikes after mode switching
            mouseDevice.ResetDelta();

            mouse.Cursor.CursorMode = cursorMode switch
            {
                EngineCursorMode.Visible => SilkCursorMode.Normal,
                EngineCursorMode.Hidden  => SilkCursorMode.Hidden,
                EngineCursorMode.Locked  => SilkCursorMode.Disabled,

                // ═══ Silk.NET / GLFW has no native "Confined" support; handled in Update()
                EngineCursorMode.Confined       => SilkCursorMode.Normal,
                EngineCursorMode.ConfinedHidden => SilkCursorMode.Hidden,
                _ => SilkCursorMode.Normal
            };
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE LOOP
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Update()
        {
            if (CurrentMode != EngineCursorMode.Confined &&
                CurrentMode != EngineCursorMode.ConfinedHidden)
                return;

            var size = window.Size;
            var pos  = mouse.Position;

            float clampedX = Math.Clamp(pos.X, 0, size.X);
            float clampedY = Math.Clamp(pos.Y, 0, size.Y);

            // ═══ Only relocate when outside window bounds
            if (clampedX != pos.X || clampedY != pos.Y)
            {
                mouse.Position = new Vector2(clampedX, clampedY);

                // ═══ Prevent artificial delta spikes caused by the manual teleportation
                mouseDevice.ResetDelta();
            }
        }
    */
    }
}
