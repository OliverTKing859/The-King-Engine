using Infrastructure.Input.SilkNet.Devices;
using Silk.NET.Input;

using System.Numerics;

using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Core.Engine.Math;
using TKingEngine.Abstractions.Input.Core;
using TKingEngine.Infrastructure.Input.SilkNet.Converter.Mouse;

using EngineCursorMode = TKingEngine.Abstractions.Input.Enums.Mouse.CursorMode;
using EngineInputDevice = TKingEngine.Abstractions.Input.Devices.IInputDevice;

using SilkCursorMode = Silk.NET.Input.CursorMode;
using SilkMouseButton = Silk.NET.Input.MouseButton;

namespace TKingEngine.Infrastructure.Input.SilkNet.Devices.Mouse
{
    /// <summary>
    /// Engine input device implementation for mouse handling using Silk.NET.
    /// </summary>
    /// <remarks>
    /// This device translates raw <see cref="IMouse"/> events into
    /// engine-level input events defined in <see cref="Abstractions.Input.Core"/>.
    /// 
    /// Responsibilities:
    /// - Mouse movement tracking with delta calculation
    /// - Button input mapping
    /// - Scroll wheel handling
    /// - Cursor mode control (visible, locked, hidden)
    /// 
    /// Important:
    /// This class is event-driven and does not require polling.
    /// </remarks>
    public sealed class MouseDevice : InputDevice
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Silk.Net Device
        private readonly IMouse? mouse;

        // ═══ INPUT STATE
        private Vector2 lastPosition;
        private bool skipNextDelta;

        // ════════════════════════════════════════════════════════════
        // DEVICE PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override string Name => mouse?.Name ?? "Unknown Mouse";

        /// <inheritdoc />
        public override bool IsConnected => mouse is not null;

        /// <summary>
        /// Provides direct access to the raw Silk.NET mouse implementation.
        /// </summary>
        public IMouse? RawMouse => mouse;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a new mouse device from the Silk.NET input context.
        /// </summary>
        /// <param name="context">Silk.NET input context.</param>
        /// <param name="logger">Engine logger instance.</param>
        public MouseDevice(IInputContext context, ILogger logger) : base(logger)
        {
            mouse = context.Mice.Count > 0 
                ? context.Mice[0] 
                : null;
        }

        // ════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void Initialize()
        {
            if (!IsConnected)
            {
                logger.Warn("[INPUT] Mouse not detected");
                return;
            }

            lastPosition = mouse!.Position;

            logger.Info($"[INPUT] Mouse initialized: {Name}");
        }

        // ════════════════════════════════════════════════════════════
        // EVENT REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void RegisterEvents(IInputSink sink)
        {
            if (mouse is null)
            {
                logger.Warn("[INPUT] Mouse event registration skipped (no device)");
                return;
            }

            if (!TryRegister(sink))
                return;

            mouse.MouseMove += OnMouseMove;
            mouse.MouseDown += OnMouseButtonDown;
            mouse.MouseUp += OnMouseButtonUp;
            mouse.Scroll += OnScroll;

            logger.Info("[INPUT] Mouse events registered");
        }

        /// <inheritdoc />
        public override void UnregisterEvents()
        {
            if (mouse is null)
                return;

            if (!TryUnregister())
                return;

            mouse.MouseMove -= OnMouseMove;
            mouse.MouseDown -= OnMouseButtonDown;
            mouse.MouseUp -= OnMouseButtonUp;
            mouse.Scroll -= OnScroll;

            logger.Info("[INPUT] Mouse events unregistered");
        }

        // ════════════════════════════════════════════════════════════
        // INPUT POLLING (NOT USED)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void Poll(IInputSink sink) { } // ═══ Mouse uses event-driven input

        // ════════════════════════════════════════════════════════════
        // INPUT EVENTS
        // ════════════════════════════════════════════════════════════
        private void OnMouseButtonDown(IMouse mouse, SilkMouseButton mouseButton)
        {
            var buttonCode = MouseConverter.Convert(mouseButton);
            if (!buttonCode.HasValue) return;

            sink?.OnMouseButtonDown(buttonCode.Value);
        }
        private void OnMouseButtonUp(IMouse mouse, SilkMouseButton mouseButton)
        {
            var buttonCode = MouseConverter.Convert(mouseButton);
            if (!buttonCode.HasValue) return;

            sink?.OnMouseButtonUp(buttonCode.Value);
        }

        private void OnMouseMove(IMouse mouse, Vector2 position)
        {
            var current = new Vec2D<float>(position.X, position.Y);

            // ═══ Skip delta once after cursor mode changes to prevent input spikes
            if (skipNextDelta)
            {
                lastPosition = position;
                skipNextDelta = false;

                sink?.OnMouseMove(current, new Vec2D<float>(0, 0));
                return;
            }

            var deltaVector = position - lastPosition;
            lastPosition = position;

            var delta = new Vec2D<float>(deltaVector.X, deltaVector.Y);

            sink?.OnMouseMove(current, delta);
        }

        private void OnScroll(IMouse mouse, ScrollWheel scroll)
        {
            sink?.OnScroll(scroll.Y);
        }

        // ════════════════════════════════════════════════════════════
        // CURSOR CONTROL SYSTEM
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Changes the cursor mode for the active mouse device.
        /// </summary>
        /// <param name="cursorMode">Engine cursor mode definition.</param>
        /// <remarks>
        /// Used primarily for FPS-style locking or UI interaction modes.
        /// Automatically prevents input spikes by skipping the next delta frame.
        /// </remarks>
        public void SetCursorMode(EngineCursorMode cursorMode)
        {
            if (mouse is null) return;

            // ═══ Prevent movement spike after mode switch
            skipNextDelta = true;

            mouse.Cursor.CursorMode = cursorMode switch
            {
                EngineCursorMode.Visible => SilkCursorMode.Normal,
                EngineCursorMode.Hidden => SilkCursorMode.Hidden,
                EngineCursorMode.Locked => SilkCursorMode.Disabled,
                EngineCursorMode.Confined => SilkCursorMode.Normal,
                EngineCursorMode.ConfinedHidden => SilkCursorMode.Hidden,
                _ => SilkCursorMode.Normal
            };

            // ═══ Re-sync position when entering locked mode
            if (mouse.Cursor.CursorMode == SilkCursorMode.Disabled)
            {
                lastPosition = mouse.Position;
            }
        }
    }
}
