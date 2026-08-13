using Silk.NET.Input;

using System.Numerics;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.State;

using TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Mouse;

using TKingEngine.Mathematics.Albredo.Vector2;

using SilkMouseButton =
    Silk.NET.Input.MouseButton;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Mouse
{
    /// <summary>
    ///     🖱️ <b>Silk.NET backend implementation</b> of a physical mouse input device.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Translates native <see cref="IMouse"/> events into engine-level movement, button press,
    ///         and scroll wheel notifications, while implementing <see cref="IInputMouseDeltaResetControl"/>
    ///         to prevent artificial movement spikes.
    ///     </para>
    ///     <para>
    ///         <b>Key responsibilities:</b>
    ///         <list type="bullet">
    ///             <item><description>🖱️ <i>Processes cursor position changes and calculates frame movement deltas.</i></description></item>
    ///             <item><description>🎆 <i>Dispatches mouse button down, up, and scroll wheel events.</i></description></item>
    ///             <item><description>👋 <i>Suppresses the next calculated mouse delta after cursor repositioning or mode changes to avoid artificial movement spikes.</i></description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="SilkNetInputDevice"/>
    ///         <seealso cref="IInputMouseDeltaResetControl"/>
    ///         <seealso cref="SilkNetMouseConverter"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetMouseDevice :
        SilkNetInputDevice,
        IInputMouseDeltaResetControl
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console and diagnostic logger instance.</i></summary>
        protected               ILogger     Logger        { get; }
        /// <summary>📦 <i>Logging category for mouse input diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for mouse operations.</i></summary>
        private static readonly string      LogContext  = "MouseDevice";

        /// <summary>🖱️ <i>Underlying Silk.NET mouse device handle.</i></summary>
        private readonly IMouse? mouse;

        /// <summary>📦 <i>Cached absolute cursor position from the previous input frame.</i></summary>
        private Vector2 lastPosition;
        /// <summary>🚩 <i>Flag indicating whether delta calculation should be suppressed on the next update.</i></summary>
        private bool    skipNextDelta;
        /// <summary>🚩 <i>Flag indicating whether initial cursor coordinates have been captured.</i></summary>
        private bool    hasInitialPosition;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Gets the underlying raw Silk.NET mouse instance.</summary>
        public IMouse?         RawMouse    => mouse;

        /// <inheritdoc />
        public override string Name        => mouse?.Name ?? "Unknown Mouse";

        /// <inheritdoc />
        public override bool   IsConnected => mouse is not null;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetMouseDevice"/> class
        ///     using the provided Silk.NET input context and engine logger.
        /// </summary>
        /// <param name="context">🧭 <i>Silk.NET input context providing hardware access.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance for diagnostic output.</i></param>
        internal SilkNetMouseDevice(
            Silk.NET.Input.IInputContext context,
            ILogger       logger
            ) : base(logger)
        {
            mouse = context.Mice.Count > 0 
                ? context.Mice[0] : null;

            Logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENT REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void RegisterEvents(IInputSink sink)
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

        // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT POLLING (NOT USED)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void Poll(IInputSink sink) { } // ═══ Mouse uses event-driven input

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Handles raw mouse button press events.</i></summary>
        private void OnMouseButtonDown(
            IMouse          mouse,
            SilkMouseButton mouseButton
            )
        {
            var buttonCode = SilkNetMouseConverter.Convert(mouseButton);

            if (!buttonCode.HasValue)
                return;

            sink?.OnMouseButtonDown(buttonCode.Value);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Handles raw mouse button release events.</i></summary>
        private void OnMouseButtonUp(
            IMouse          mouse,
            SilkMouseButton mouseButton
            )
        {
            var buttonCode = SilkNetMouseConverter.Convert(mouseButton);

            if (!buttonCode.HasValue)
                return;

            sink?.OnMouseButtonUp(buttonCode.Value);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CURSOR MOVEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Processes raw cursor position changes and dispatches relative frame movement deltas.</i></summary>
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
                    new Vec2F<double>(
                        position.X,
                        position.Y
                    ),

                    new Vec2F<double>(
                        0,
                        0
                    ));

                return;
            }

            var current = new Vec2F<double>(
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
                    new Vec2F<double>(
                    0,
                    0
                ));

                return;
            }

            // ═══ Calculate relative cursor movement for frame-independent input
            var deltaVector = position - lastPosition;
            lastPosition    = position;

            var delta = new Vec2F<double>(
                deltaVector.X,
                deltaVector.Y
            );

            sink?.OnMouseMove(
                current,
                delta
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Handles raw mouse scroll wheel events.</i></summary>
        private void OnScroll(
            IMouse      mouse,
            ScrollWheel scroll
            )
        {
            sink?.OnScroll(
                new Vec2F<double>(
                    scroll.X,
                    scroll.Y
                )
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET MOUSE DELTA
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void DeltaPositionReset()
        {
            if (mouse is null)
                return;

            skipNextDelta = true;
            lastPosition  = mouse.Position;
        }
    }
}
