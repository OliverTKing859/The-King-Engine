using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Manager;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Facade;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    ///     Central input system that orchestrates device polling, input state tracking,
    ///     action evaluation, and registry execution in a frame-based pipeline.
    /// </summary>
    /// <remarks>
    ///     This class is the main runtime entry point of the input subsystem.
    ///     It connects low-level device input with high-level action evaluation:
    ///
    ///     - Polling of <see cref="IInputDevice"/> instances
    ///     - State buffering via <see cref="InputState"/>
    ///     - Input interpretation via <see cref="InputAnalyzer"/>
    ///     - Action execution via <see cref="InputRegistry"/>
    ///
    ///     Lifecycle:
    ///     - Initialize() must be called after devices are attached
    ///     - TickPre() performs per-frame input processing
    ///     - TickPost() finalizes frame state
    /// </remarks>
    public sealed class InputManager : IInputManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ Logging Context
        private static readonly string      LogContext  = "Manager";

        // ═══ Engine Input State
        private readonly InputState        state;
        // ═══ Engine Input Analyzer
        private readonly InputAnalyzer     analyzer;
        // ═══ Engine Input Registry
        private readonly InputRegistry     registry;
        // ═══ Engine Input Registry
        private readonly InputFacade       facade;

        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ Collection of all active input devices registered with the engine.
        private IReadOnlyList<IInputDevice> devices = [];

        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ Accumulated engine time in seconds – passed to analyzer for time-based detection
        private double elapsedTime;
        // ═══ One-shot warning flag for missing devices
        private bool   warnedNoDevices;

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IReadOnlyList<IInputDevice> Devices => devices;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="InputManager"/> class with the provided logger.
        ///     Sets up internal state, analyzer, and input registry.
        /// </summary>
        /// <param name="logger">Engine logger instance.</param>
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
        /// <summary>
        ///     Attaches input devices to the manager.
        ///     Must be called before <see cref="Initialize"/>.
        /// </summary>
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
        /// <summary>
        ///     Wires the backend mouse delta reset control into the input facade.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Analogous to <see cref="AttachDevices"/> — all internal backend wiring
        ///         is owned by <see cref="InputManager"/> and never leaks into outer modules.
        ///     </para>
        ///     <para>
        ///         If the backend does not support delta control, this is a safe no-op.
        ///     </para>
        /// </remarks>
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
        ///     Initializes all input devices and registers default input mappings.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        ///     Thrown if no devices were attached prior to initialization.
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
        ///     Updates input state before the main simulation step.
        /// </summary>
        /// <param name="delta">Frame delta time in seconds.</param>
        /// <remarks>
        ///     Execution order:
        ///     <list type="number">
        ///     <   item>Accumulate elapsed time</item>
        ///         <item>Poll devices</item>
        ///         <item>Analyze input</item>
        ///         <item>Process action registry</item>
        ///         <item>Commit frame state</item>
        ///     </list>
        ///     ⚠ Performance critical path – no logging inside this method.
        /// </remarks>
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
        ///     Finalizes input processing after the main game tick.
        /// </summary>
        public void PostTick(double delta)
        {
            state.EndFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Releases all input devices and unregisters their events.
        /// </summary>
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
                    //devices[i].UnregisterEvents();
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
