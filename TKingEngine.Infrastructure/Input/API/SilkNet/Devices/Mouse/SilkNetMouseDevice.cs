using Silk.NET.Input;

using System.Numerics;

using TKingEngine.Abstractions.Core.Mathematics;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.State;

using TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Mouse;

using SilkMouseButton =
    Silk.NET.Input.MouseButton;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Mouse
{
    /// <summary>
    ///     🧠 Silk.NET-based mouse input device that translates raw hardware input
    ///     into engine-level input events.
    /// </summary>
    /// <remarks>
    ///     Handles:
    ///     - Cursor movement with delta calculation
    ///     - Mouse button mapping
    ///     - Scroll wheel input
    ///     - Cursor state synchronization
    /// </remarks>
    internal sealed class SilkNetMouseDevice :
        SilkNetInputDevice,
        IInputMouseDeltaResetControl
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "MouseDevice";

        // ═══ Silk.Net Device
        private readonly IMouse? mouse;

        // ═══ INPUT STATE
        private Vector2 lastPosition;
        private bool    skipNextDelta;
        private bool    hasInitialPosition;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>Raw Silk.NET mouse instance.</summary>
        public IMouse?         RawMouse    => mouse;

        /// <inheritdoc />
        public override string Name        => mouse?.Name ?? "Unknown Mouse";

        /// <inheritdoc />
        public override bool   IsConnected => mouse is not null;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the mouse device.
        /// </summary>
        /// <param name="context">Silk.NET input context.</param>
        /// <param name="logger">Engine logger instance.</param>
        internal SilkNetMouseDevice(
            IInputContext context,
            ILogger       logger
            ) : base(logger)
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
                logger.Warn(
                    LogCategory,
                    LogContext,
                    "Mouse not detected"
                );

                return;
            }

            lastPosition = mouse!.Position;

            logger.Debug(
                LogCategory,
                LogContext,
                $"Mouse initialized: (backend attached)"
            );
        }

        // ════════════════════════════════════════════════════════════
        // EVENT REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void RegisterEvents(
            IInputSink sink
            )
        {
            if (mouse is null)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    "Mouse event registration skipped (no device)"
                );

                return;
            }

            if (!TryRegister(sink))
                return;

            mouse.MouseMove += OnMouseMove;
            mouse.MouseDown += OnMouseButtonDown;
            mouse.MouseUp   += OnMouseButtonUp;
            mouse.Scroll    += OnScroll;

            logger.Debug(
                LogCategory,
                LogContext,
                "Mouse events registered"
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void UnregisterEvents()
        {
            if (mouse is null)
                return;

            if (!TryUnregister())
                return;

            mouse.MouseMove -= OnMouseMove;
            mouse.MouseDown -= OnMouseButtonDown;
            mouse.MouseUp   -= OnMouseButtonUp;
            mouse.Scroll    -= OnScroll;

            logger.Debug(
                LogCategory,
                LogContext,
                "Mouse events unregistered"
            );
        }

        // ════════════════════════════════════════════════════════════
        // INPUT POLLING (NOT USED)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void Poll(
            IInputSink sink
            )
        { } // ═══ Mouse uses event-driven input

        // ════════════════════════════════════════════════════════════
        // INPUT EVENTS
        // ════════════════════════════════════════════════════════════
        // ═══ Mouse button input
        private void OnMouseButtonDown(
            IMouse mouse,
            SilkMouseButton mouseButton
            )
        {
            var buttonCode = SilkNetMouseConverter.Convert(
                mouseButton
            );

            if (!buttonCode.HasValue)
                return;

            sink?.OnMouseButtonDown(
                buttonCode.Value
            );
        }

        // ════════════════════════════════════════════════════════════
        private void OnMouseButtonUp(
            IMouse          mouse,
            SilkMouseButton mouseButton
            )
        {
            var buttonCode = SilkNetMouseConverter.Convert(
                mouseButton
            );

            if (!buttonCode.HasValue)
                return;

            sink?.OnMouseButtonUp(
                buttonCode.Value
            );
        }

        // ════════════════════════════════════════════════════════════
        // CURSOR MOVEMENT
        // ════════════════════════════════════════════════════════════
        private void OnMouseMove(
            IMouse  mouse,
            Vector2 position
            )
        {
            if (!hasInitialPosition)
            {
                lastPosition       = position;
                hasInitialPosition = true;

                sink?.OnMouseMove(
                    new Vec2D<float>(
                        position.X,
                        position.Y
                    ),

                    new Vec2D<float>(
                        0,
                        0
                    ));

                return;
            }

            var current = new Vec2D<float>(
                position.X,
                position.Y
            );

            // ═══ Skip delta once after cursor mode changes to prevent input spikes
            if (skipNextDelta)
            {
                lastPosition  = position;
                skipNextDelta = false;

                sink?.OnMouseMove(
                    current,
                    new Vec2D<float>(
                    0,
                    0
                ));

                return;
            }

            // ═══ Calculate relative cursor movement for frame-independent input
            var deltaVector = position - lastPosition;
            lastPosition    = position;

            var delta = new Vec2D<float>(
                deltaVector.X,
                deltaVector.Y
            );

            sink?.OnMouseMove(
                current,
                delta
            );
        }

        // ════════════════════════════════════════════════════════════
        // ═══ Scroll wheel input
        private void OnScroll(
            IMouse      mouse,
            ScrollWheel scroll
            )
        {
            sink?.OnScroll(
                new Vec2D<float>(
                    scroll.X,
                    scroll.Y
                )
            );
        }

        // ════════════════════════════════════════════════════════════
        // RESET MOUSE DELTA
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Resets the internal mouse delta tracking state.
        /// </summary>
        /// <remarks>
        ///     Used after cursor repositioning or cursor mode transitions
        ///     to prevent artificial movement spikes.
        /// </remarks>
        public void DeltaPositionReset()
        {
            if (mouse is null)
                return;

            skipNextDelta = true;
            lastPosition  = mouse.Position;
        }
    }
}
