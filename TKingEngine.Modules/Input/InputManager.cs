using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Manager;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Facade;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    ///     🧠 <b>Central runtime coordinator</b> responsible for integrating
    ///     input devices, lifecycle execution, state synchronization,
    ///     and communication between input subsystem services.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Serves as the concrete runtime implementation of <see cref="IInputManager"/>, linking low-level
    ///         hardware peripherals with high-level engine action processing through distinct execution stages.
    ///     </para>
    ///     <para>
    ///         The internal subsystem pipeline operates in sequential stages:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="AttachDevices"/></term>
    ///                 <description>📦 <i>Attaches active device instances to the manager context.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="AttachDeltaControl"/></term>
    ///                 <description>🔌 <i>Wires optional backend mouse delta reset controls into the facade.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Initialize"/></term>
    ///                 <description>🟢 <i>Initializes attached hardware devices and binds state event handlers.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="PreTick"/></term>
    ///                 <description>🔄 <i>Polls inputs, updates analyzer, and dispatches action maps before simulation.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="PostTick"/></term>
    ///                 <description>🔄 <i>Finalizes frame state buffers and clears transient frame deltas.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Clears action maps, shuts down facade services, and releases devices.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputManager"/>
    ///         <seealso cref="InputState"/>
    ///         <seealso cref="InputAnalyzer"/>
    ///         <seealso cref="InputRegistry"/>
    ///         <seealso cref="InputFacade"/>
    ///     </para>
    /// </remarks>
    public sealed class InputManager : IInputManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📑 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "Manager";

        /// <summary>📦 <i>Engine input state buffer.</i></summary>
        private readonly InputState        state;
        /// <summary>⚙️ <i>Input pattern and gesture analyzer.</i></summary>
        private readonly InputAnalyzer     analyzer;
        /// <summary>📜 <i>Input action map execution registry.</i></summary>
        private readonly InputRegistry     registry;
        /// <summary>🛠️ <i>Input subsystem public facade.</i></summary>
        private readonly InputFacade       facade;

        /// <summary>📚 <i>Active input devices registered with the engine.</i></summary>
        private IReadOnlyList<IInputDevice> devices = [];

        /// <summary>⌛ <i>Accumulated engine time in seconds for time-based detection.</i></summary>
        private double elapsedTime;
        /// <summary>🚩 <i>One-shot warning flag for missing attached devices.</i></summary>
        private bool   warnedNoDevices;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📚 Active input devices registered with the engine subsystem.</summary>
        public IReadOnlyList<IInputDevice> Devices => devices;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputManager"/> class with required sub-services.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Injects required internal core components including state buffers, pattern analyzers,
        ///         action map registries, and high-level facades required for full runtime operations.
        ///     </para>
        /// </remarks>
        /// <param name="logger">🖨️ <i>Logging instance used for input manager diagnostics.</i></param>
        /// <param name="state">📦 <i>State container used for tracking raw and processed input frame states.</i></param>
        /// <param name="analyzer">⚙️ <i>Analyzer responsible for interpreting gesture and timing events.</i></param>
        /// <param name="registry">📜 <i>Registry holding and processing active input action maps.</i></param>
        /// <param name="facade">🛠️ <i>Facade providing simplified input access and control bindings.</i></param>
        public InputManager(
            ILogger       logger,
            InputState    state,
            InputAnalyzer analyzer,
            InputRegistry registry,
            InputFacade   facade
            )
        {
            this.logger = logger;

            this.state    = state;
            this.analyzer = analyzer;
            this.registry = registry;
            this.facade   = facade;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE ATTACHMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        /// <remarks>
        ///     <para>
        ///         Must be called during module wiring before <see cref="Initialize"/>. Replaces any existing
        ///         device bindings and resets internal warning state flags.
        ///     </para>
        /// </remarks>
        /// <param name="inputDevices">📚 <i>Read-only list of hardware input devices to register.</i></param>
        public void AttachDevices(IReadOnlyList<IInputDevice> inputDevices)
        {
            devices         = inputDevices;
            warnedNoDevices = false;

            logger.Info(
                LogCategory,
                LogContext,
                $"{devices.Count} input device(s) attached"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DELTA CONTROL ATTACHMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        /// <remarks>
        ///     <para>
        ///         Internal backend wiring is managed entirely by <see cref="InputManager"/> without exposing
        ///         platform-specific reset logic to external engine modules.
        ///     </para>
        ///     <para>
        ///         If the current platform or backend does not support delta resetting, this method acts as a safe no-op.
        ///     </para>
        /// </remarks>
        /// <param name="deltaControl">🖱️ <i>Optional mouse delta control instance for resetting hardware pointer motion.</i></param>
        public void AttachDeltaControl(IInputMouseDeltaResetControl? deltaControl)
        {
            if (deltaControl is not null)
                facade.SetDeltaControl(deltaControl);

            logger.Info(
                LogCategory,
                LogContext,
                deltaControl is not null
                    ? "Mouse delta control attached"
                    : "Mouse delta control not available — skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 Initializes attached hardware devices and registers state event handlers.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Executes device setup and binds input state event callbacks across all attached hardware controllers.
        ///     </para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        ///     💥 <i>Thrown when no input devices were attached prior to calling <see cref="Initialize"/>.</i>
        /// </exception>
        public void Initialize()
        {
            if (devices.Count == 0)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "Initialize failed: no devices attached"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} AttachDevices() must be called before Initialize()"
                );
            }

            for (int i = 0; i < devices.Count; i++)
            {
                devices[i].Initialize();
                devices[i].RegisterEvents(state);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRE TICKABLE  →  BeginFrame
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates input state, analyzes gestures, and processes action maps before the main frame simulation tick.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Executes sequential pre-simulation tick operations:
        ///         <list type="number">
        ///             <item>
        ///                 <term>Time accumulation</term>
        ///                 <description>⌛ <i>Accumulates total engine execution time for time-based evaluation.</i></description>
        ///             </item>
        ///             <item>
        ///                 <term>Hardware polling</term>
        ///                 <description>🎮 <i>Polls raw input hardware device states into <see cref="InputState"/>.</i></description>
        ///             </item>
        ///             <item>
        ///                 <term>Pattern analysis</term>
        ///                 <description>⚙️ <i>Analyzes input dynamics and gesture conditions via <see cref="InputAnalyzer"/>.</i></description>
        ///             </item>
        ///             <item>
        ///                 <term>Action map execution</term>
        ///                 <description>📜 <i>Evaluates active action maps through <see cref="InputRegistry"/>.</i></description>
        ///             </item>
        ///             <item>
        ///                 <term>Frame state commit</term>
        ///                 <description>📦 <i>Snapshots state buffers for edge detection in the next frame.</i></description>
        ///             </item>
        ///         </list>
        ///     </para>
        ///     <para>
        ///         🚀 <i>Performance-critical execution path. Implementations should avoid unnecessary allocations and logging during frame processing.</i>
        ///     </para>
        /// </remarks>
        /// <param name="delta">⌛ <i>Frame delta time in seconds.</i></param>
        public void PreTick(double delta)
        {
            if (devices.Count == 0)
            {
                if (!warnedNoDevices)
                {
                    logger.Warn(
                        LogCategory,
                        LogContext,
                        "No input devices attached. Input system is inactive."
                    );
                    warnedNoDevices = true;
                }

                return;
            }

            // ═══ Accumulate engine time – required for time-based input detection
            elapsedTime += delta;

            // ═══ Poll all devices – index loop avoids IReadOnlyList enumerator allocation
            for (int i = 0; i < devices.Count; i++)
                devices[i].Poll(state);

            // ═══ Analyze processed input
            analyzer.Update(delta, elapsedTime);

            // ═══ Evaluate action maps
            registry.Process(analyzer);

            // ═══ Snapshot current → previous for next frame edge detection
            state.CommitFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // POST TICKABLE → END FRAME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Completes frame processing by finalizing transient input state handling.
        /// </summary>
        /// <param name="delta">⌛ <i>Frame delta time in seconds.</i></param>
        public void PostTick(double delta)
        {
            state.EndFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases all attached hardware devices, clears action registries, and disposes facade services.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Clears registered action bindings, shuts down facade sub-services, and safely disposes
        ///         all hardware devices during engine teardown.
        ///     </para>
        /// </remarks>
        public void Dispose()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"InputManager disposing: {devices.Count} device(s)"
            );

            facade.Dispose();

            registry.Clear();

            for (int i = 0; i < devices.Count; i++)
            {
                try
                {
                    devices[i].UnregisterEvents();
                    devices[i].Dispose();
                }
                catch (Exception ex)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"Device dispose failed: ",
                        ex
                    );
                }
            }

            logger.Debug(
                LogCategory,
                LogContext,
                "InputManager disposed" 
            );
        }
    }
}
