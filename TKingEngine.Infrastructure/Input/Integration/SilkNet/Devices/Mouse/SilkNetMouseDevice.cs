using Silk.NET.Input;

using System;
using System.Numerics;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Converter.Mouse;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Devices;
using TKingEngine.Internal.Input;
using TKingEngine.Internal.Input.Sink;

using TKingEngine.Mathematics.Albredo.Vector2;

using SilkMouseButton = Silk.NET.Input.MouseButton;

namespace TKingEngine.Infrastructure.Input.Integration.SilkNet.Devices.Mouse
{
    /// <summary>
    ///     🖱️ <b>Silk.NET mouse input device</b> responsible for translating
    ///     native mouse events into engine-level movement, button, and scroll input signals.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The device obtains the first available <see cref="IMouse"/> from the
    ///         provided Silk.NET input context and processes mouse input through
    ///         event-driven callbacks.
    ///     </para>
    ///
    ///     <para>
    ///         Cursor movement is represented by both the current absolute position
    ///         and the relative movement delta calculated from the previous position.
    ///         The initial cursor position is captured without producing a movement delta.
    ///     </para>
    ///
    ///     <para>
    ///         🧩 <b>Delta reset behavior:</b>
    ///         <see cref="IMouseDeltaReset"/> is implemented to suppress the next
    ///         calculated movement delta after the cursor position has been reset.
    ///         This prevents artificial movement spikes caused by cursor repositioning.
    ///     </para>
    ///
    ///     <para>
    ///         The device processes the following input signals:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>🖱️ <i>Cursor position changes and relative movement deltas.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🎆 <i>Mouse button press and release events.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🎆 <i>Mouse scroll wheel movement.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="SilkNetInputDevice"/>
    ///         <seealso cref="IMouseDeltaReset"/>
    ///         <seealso cref="SilkNetMouseConverter"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetMouseDevice :
        SilkNetInputDevice,
        IMouseDeltaReset
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category for mouse input diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for mouse operations.</i></summary>
        protected override string           LogContext  => "SilkNetMouse";

        /// <summary>🖱️ <i>Underlying Silk.NET mouse device handle.</i></summary>
        private readonly IMouse? _mouse;

        /// <summary>📦 <i>Cached absolute cursor position from the previous input event.</i></summary>
        private Vector2 _lastPosition;
        /// <summary>🚩 <i>Indicates whether the next calculated mouse movement delta should be suppressed.</i></summary>
        private bool    _skipNextDelta;
        /// <summary>🚩 <i>Indicates whether the initial cursor position has been captured.</i></summary>
        private bool    _hasInitialPosition;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Gets the underlying raw Silk.NET mouse device instance.</summary>
        public IMouse?         RawMouse    => _mouse;

        /// <inheritdoc/>
        public override string Name        => _mouse?.Name ?? "Unknown Mouse";

        /// <inheritdoc/>
        public override bool   IsConnected => _mouse is not null;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetMouseDevice"/> class
        ///     using the provided Silk.NET input context and engine logger.
        /// </summary>
        /// <param name="context">🧭 <i>Silk.NET input context providing access to available mouse devices.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance used for mouse diagnostics.</i></param>
        internal SilkNetMouseDevice(
            IInputContext context,
            ILogger       logger
            ) : base(logger)
        {
            ArgumentNullException.ThrowIfNull(context);

            _mouse = context.Mice.Count > 0 
                ? context.Mice[0]
                : null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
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

            _lastPosition = _mouse!.Position;

            logger.Debug(
                LogCategory,
                LogContext,
                $"Mouse initialized: (backend attached)"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENT REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override void RegisterEvents(IInputSink sink)
        {
            if (_mouse is null)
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

            _mouse.MouseMove += OnMouseMove;
            _mouse.MouseDown += OnMouseButtonDown;
            _mouse.MouseUp   += OnMouseButtonUp;
            _mouse.Scroll    += OnScroll;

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
            if (_mouse is null)
                return;

            if (!TryUnregister())
                return;

            _mouse.MouseMove -= OnMouseMove;
            _mouse.MouseDown -= OnMouseButtonDown;
            _mouse.MouseUp   -= OnMouseButtonUp;
            _mouse.Scroll    -= OnScroll;

            logger.Debug(
                LogCategory,
                LogContext,
                "Mouse events unregistered"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT POLLING (NOT USED)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override void Poll() { } // ═══ Mouse uses event-driven input

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Handles a native mouse button press event and forwards the converted button action to the input sink.</summary>
        private void OnMouseButtonDown(
            IMouse          mouse,
            SilkMouseButton mouseButton
            )
        {
            if (!SilkNetMouseConverter.TryConvert(mouseButton, out var buttonCode))
                return;

            if (sink is null)
                return;

            sink.OnMouseButtonDown(buttonCode);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Handles a native mouse button press event and forwards the converted button action to the input sink.</summary>
        private void OnMouseButtonUp(
            IMouse          mouse,
            SilkMouseButton mouseButton
            )
        {
            if (!SilkNetMouseConverter.TryConvert(mouseButton, out var buttonCode))
                return;

            if (sink is null)
                return;

            sink.OnMouseButtonUp(buttonCode);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CURSOR MOVEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Handles a native mouse button release event and forwards the converted button action to the input sink.</summary>
        private void OnMouseMove(
            IMouse  mouse,
            Vector2 position
            )
        {
            if (sink is null)
                return;

            if (!_hasInitialPosition)
            {
                _lastPosition       = position;
                _hasInitialPosition = true;

                sink.OnMouseMove(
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
            if (_skipNextDelta)
            {
                _lastPosition  = position;
                _skipNextDelta = false;

                sink.OnMouseMove(
                    current,
                    new Vec2F<double>(0, 0)
                );

                return;
            }

            // ═══ Calculate relative cursor movement for frame-independent input
            var deltaVector = position - _lastPosition;
            _lastPosition    = position;

            var delta = new Vec2F<double>(
                deltaVector.X,
                deltaVector.Y
            );

            sink.OnMouseMove(current, delta);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Handles a native mouse scroll event and forwards the scroll movement to the input sink.</summary>
        private void OnScroll(
            IMouse      mouse,
            ScrollWheel scroll
            )
        {
            if (sink is null)
                return;

            sink.OnScroll(
                new Vec2F<double>(
                    scroll.X,
                    scroll.Y
                )
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET MOUSE DELTA
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public void MouseResetDelta()
        {
            if (_mouse is null)
                return;

            _skipNextDelta = true;
            _lastPosition  = _mouse.Position;
        }
    }
}
