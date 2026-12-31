using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Input.Sink;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Device;
using TKingEngine.Modules.Input.Facade;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Manager
{
    /// <summary>
    ///     🧠 <b>Central input subsystem coordinator</b> responsible for integrating
    ///     device management, input state handling, pattern analysis, action map
    ///     processing, and facade lifetime management during runtime execution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Provides the concrete runtime implementation of <see cref="IInputManager"/>
    ///         and coordinates the internal input services required to process hardware
    ///         input throughout the engine frame lifecycle.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 The runtime input pipeline is executed through the following stages:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Initialize"/></term>
    ///                 <description>🟢 <i>Initializes the input device subsystem and connects it to the shared input state.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="PreTick"/></term>
    ///                 <description>🔄 <i>Polls devices, updates input analysis, processes action maps, and commits the current frame state.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="PostTick"/></term>
    ///                 <description>🔄 <i>Finalizes transient state handling at the end of the current input frame.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Releases input services and clears registered action processing state during teardown.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related components:</i>
    ///         <seealso cref="IInputManager"/>
    ///         <seealso cref="IInputDeviceManager"/>
    ///         <seealso cref="IInputState"/>
    ///         <seealso cref="IInputAnalyzer"/>
    ///         <seealso cref="IInputRegistry"/>
    ///         <seealso cref="IInputFacade"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputManager : IInputManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for input manager diagnostics.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging category assigned to the input subsystem.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;

        /// <summary>🧭 <i>Logging context identifying the input manager.</i></summary>
        private static readonly string      LogContext  = "Manager";

        /// <summary>⚙️ <i>Analyzer responsible for interpreting processed input patterns and timing conditions.</i></summary>
        private readonly IInputAnalyzer      _analyzer;

        /// <summary>🎮 <i>Manager responsible for initializing, polling, and releasing input devices.</i></summary>
        private readonly IInputDeviceManager _device;

        /// <summary>🛠️ <i>Facade providing the input subsystem's higher-level access layer.</i></summary>
        private readonly IInputFacade        _facade;

        /// <summary>📜 <i>Registry responsible for processing registered input action maps.</i></summary>
        private readonly IInputRegistry      _registry;

        /// <summary>📦 <i>Input state container holding the current frame state and frame transitions.</i></summary>
        private readonly IInputState         _state;

        private IEngineThreadingContext?        _threading;
        private Func<PlatformInputEvent, bool>? _postPlatformInputEvent;

        /// <summary>⌛ <i>Accumulated engine time used for time-dependent input analysis.</i></summary>
        private double _elapsedTime;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputManager"/> class
        ///     with the services required for runtime input processing.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         🧩 The manager receives its input subsystem dependencies through
        ///         constructor injection and retains them for the complete runtime lifetime.
        ///     </para>
        /// </remarks>
        /// <param name="logger">🖨️ <i>Logger used for input subsystem diagnostics.</i></param>
        /// <param name="device">🎮 <i>Input device manager responsible for device lifecycle and hardware polling.</i></param>
        /// <param name="state">📦 <i>Input state container used for current and previous frame state handling.</i></param>
        /// <param name="analyzer">⚙️ <i>Input analyzer responsible for processing input patterns and timing information.</i></param>
        /// <param name="registry">📜 <i>Input registry responsible for processing registered action maps.</i></param>
        /// <param name="facade">🛠️ <i>Input facade responsible for higher-level input subsystem access.</i></param>
        public InputManager(
            ILogger             logger,
            IInputDeviceManager device,
            IInputState         state,
            IInputAnalyzer      analyzer,
            IInputRegistry      registry,
            IInputFacade        facade
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(device);
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(analyzer);
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(facade);

            this._logger   = logger;
            this._device   = device;
            this._state    = state;
            this._analyzer = analyzer;
            this._registry = registry;
            this._facade   = facade;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 Initializes the input device subsystem and associates it with the shared input state.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         🎮 Delegates device initialization to <see cref="IInputDeviceManager"/>
        ///         using the manager's shared <see cref="IInputState"/> instance.
        ///     </para>
        /// </remarks>
        public void Initialize()
        {
            IInputSink sink = _threading is null || _postPlatformInputEvent is null
                ? _state
                : new PlatformInputEventSink(_threading, _postPlatformInputEvent);

            _device.Initialize(sink);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME BINDING
        // ════════════════════════════════════════════════════════════════════════════════
        public void BindThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this._threading is not null)
                throw new InvalidOperationException(
                    "Input threading context is already bound."
                    );

            this._threading = threading;
        }

        public void BindPlatformInputDispatcher(Func<PlatformInputEvent, bool> postEvent)
        {
            ArgumentNullException.ThrowIfNull(postEvent);

            if (_postPlatformInputEvent is not null)
                throw new InvalidOperationException(
                    "Platform input dispatcher is already bound."
                    );

            _postPlatformInputEvent = postEvent;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PLATFORM EVENT PROCESSING
        // ════════════════════════════════════════════════════════════════════════════════
        public void PollPlatformDevices()
        {
            _threading?.RequireRole(ThreadRole.Platform);
            _device.Poll();
        }

        public void ApplyPlatformInputEvent(PlatformInputEvent inputEvent)
        {
            _threading?.RequireRole(ThreadRole.Game);

            switch (inputEvent.Kind)
            {
                case PlatformInputEventKind.KeyDown:
                    _state.OnKeyDown(inputEvent.Key);
                    break;
                case PlatformInputEventKind.KeyUp:
                    _state.OnKeyUp(inputEvent.Key);
                    break;
                case PlatformInputEventKind.MouseMove:
                    _state.OnMouseMove(inputEvent.Position, inputEvent.Delta);
                    break;
                case PlatformInputEventKind.MouseButtonDown:
                    _state.OnMouseButtonDown(inputEvent.MouseButton);
                    break;
                case PlatformInputEventKind.MouseButtonUp:
                    _state.OnMouseButtonUp(inputEvent.MouseButton);
                    break;
                case PlatformInputEventKind.Scroll:
                    _state.OnScroll(inputEvent.Delta);
                    break;
                case PlatformInputEventKind.GamepadButtonDown:
                    _state.OnGamepadButtonDown(inputEvent.GamepadButton);
                    break;
                case PlatformInputEventKind.GamepadButtonUp:
                    _state.OnGamepadButtonUp(inputEvent.GamepadButton);
                    break;
                case PlatformInputEventKind.GamepadAxis:
                    _state.OnGamepadAxis(inputEvent.GamepadAxis, inputEvent.AxisValue);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(inputEvent),
                        inputEvent.Kind,
                        "Unknown platform input event."
                        );
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRE TICKABLE → BEGIN FRAME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Processes the complete input update stage before the main simulation tick.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         ⚙️ The pre-tick stage processes the input subsystem in a fixed sequence:
        ///         <list type="number">
        ///             <item>
        ///                 <term>Time accumulation</term>
        ///                 <description>⌛ <i>Adds the current frame delta to the accumulated engine time used by input analysis.</i></description>
        ///             </item>
        ///             <item>
        ///                 <term>Device polling</term>
        ///                 <description>🎮 <i>Updates the shared input state with the current hardware device state.</i></description>
        ///             </item>
        ///             <item>
        ///                 <term>Input analysis</term>
        ///                 <description>⚙️ <i>Updates the input analyzer using the current frame delta and accumulated engine time.</i></description>
        ///             </item>
        ///             <item>
        ///                 <term>Action processing</term>
        ///                 <description>📜 <i>Processes registered action maps against the updated input analysis.</i></description>
        ///             </item>
        ///             <item>
        ///                 <term>Frame commit</term>
        ///                 <description>📦 <i>Commits the current input state for subsequent frame transition evaluation.</i></description>
        ///             </item>
        ///         </list>
        ///     </para>
        ///
        ///     <para>
        ///         🚀 <i>Performance-sensitive runtime path executed once per input frame.</i>
        ///     </para>
        /// </remarks>
        /// <param name="delta">⌛ <i>Elapsed time in seconds since the previous frame.</i></param>
        public void PreTick(double delta)
        {
            // ═══ Accumulate engine time – required for time-based input detection
            _elapsedTime += delta;

            // ═══ Analyze processed input
            _analyzer.Update(delta, _elapsedTime);

            // ═══ Evaluate action maps
            _registry.Process(_analyzer);

            // ═══ Snapshot current → previous for next frame edge detection
            _state.CommitFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // POST TICKABLE → END FRAME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Finalizes transient input state handling for the current frame.
        /// </summary>
        /// <param name="delta">⌛ <i>Elapsed time in seconds since the previous frame.</i></param>
        public void PostTick(double delta)
        {
            _state.EndFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases input subsystem resources and clears registered action processing state.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         🧩 Teardown is performed by disposing the input facade,
        ///         clearing the input registry, and releasing all managed input devices.
        ///     </para>
        /// </remarks>
        public void Dispose()
        {
            _facade.ClearCache();

            _registry.Clear();

            _device.Dispose();

            _logger.Debug(
                LogCategory,
                LogContext,
                "InputManager disposed"
                );
        }
    }
}
