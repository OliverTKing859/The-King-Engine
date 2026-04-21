using Silk.NET.Input;

using System.Numerics;

using TKingEngine.Abstractions.Input.Core;
using TKingEngine.Abstractions.Engine.Math;
using TKingEngine.Infrastructure.Input.SilkNet.Converter.Mouse;

using SilkMouseButton = Silk.NET.Input.MouseButton;

using SilkCursorMode = Silk.NET.Input.CursorMode;
using EngineCursorMode = TKingEngine.Abstractions.Input.Enums.Mouse.CursorMode;

using EngineInputDevice = TKingEngine.Abstractions.Input.Devices.IInputDevice;
using TKingEngine.Abstractions.Engine.Core.EngineDebug;

namespace TKingEngine.Infrastructure.Input.SilkNet.Devices
{
    public sealed class MouseDevice : EngineInputDevice
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══
        private readonly IMouse? mouse;
        // ═══
        private IInputSink? sink;
        // ═══
        private readonly ILogger logger;

        // ═══
        private Vector2 lastPosition;
        // ═══
        private bool skipNextDelta;

        public string Name => mouse?.Name ?? "Unknown Mouse";

        public bool IsConnected => mouse is not null;

        public IMouse? RawMouse => mouse;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public MouseDevice(IInputContext context, ILogger logger)
        {
            mouse = context.Mice.Count > 0 ? context.Mice[0] : null;

            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════
        public void Initialize()
        {
            if (IsConnected)
            {
                lastPosition = mouse!.Position;
                logger.Info($"[INPUT] Mouse initialized: {Name}");
            }
            else
            {
                logger.Warn("[INPUT] No mouse detected");
            }
        }

        // ════════════════════════════════════════════════════════════
        // REGISTER EVENTS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers mouse event handlers for button presses, movement, and scrolling.
        /// </summary>
        /// <param name="inputState">The input state object to update with mouse events.</param>
        public void RegisterEvents(IInputSink sink)
        {
            if (mouse is null) return;

            this.sink = sink;
            mouse.MouseMove += OnMouseMove;

            mouse.MouseDown += OnMouseButtonDown;
            mouse.MouseUp += OnMouseButtonUp;

            mouse.Scroll += OnScroll;
        }

        /// <summary>
        /// Unregisters all mouse event handlers.
        /// </summary>
        public void UnregisterEvents()
        {
            if (mouse is null) return;

            mouse.MouseMove -= OnMouseMove;

            mouse.MouseDown -= OnMouseButtonDown;
            mouse.MouseUp -= OnMouseButtonUp;

            mouse.Scroll -= OnScroll;
        }

        // ════════════════════════════════════════════════════════════
        // POLL
        // ════════════════════════════════════════════════════════════
        public void Poll(IInputSink sink) { } // ═══ Mouse uses event-driven input

        // ════════════════════════════════════════════════════════════
        // MOUSE BUTTON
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

            // ═══ If we need to skip the next delta (e.g. after changing cursor mode),
            // ═══ update lastPosition and current position but do not emit a delta.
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
        // CURSOR MODES
        // ════════════════════════════════════════════════════════════
        public void SetCursorMode(EngineCursorMode cursorMode)
        {
            if (mouse is null) return;

            // ═══ Skip next delta to prevent jump when switching modes
            skipNextDelta = true;

            mouse.Cursor.CursorMode = cursorMode switch
            {
                EngineCursorMode.Visible => SilkCursorMode.Normal,
                EngineCursorMode.Hidden => SilkCursorMode.Hidden,
                EngineCursorMode.Locked => SilkCursorMode.Disabled, // ═══ Locks and hides cursor (FPS games)
                EngineCursorMode.Confined => SilkCursorMode.Normal,
                EngineCursorMode.ConfinedHidden => SilkCursorMode.Hidden,
                _ => SilkCursorMode.Normal
            };

            // ═══ Update lastPosition to current position after mode change
            if (mouse.Cursor.CursorMode == SilkCursorMode.Disabled)
            {
                lastPosition = mouse.Position;
            }
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        public void Dispose()
        {
            UnregisterEvents();
        }
    }
}