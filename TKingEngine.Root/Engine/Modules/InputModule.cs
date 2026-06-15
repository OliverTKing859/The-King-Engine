using TKingEngine.Abstractions.Engine.Core.Context;
using TKingEngine.Abstractions.Engine.Core.Features;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Input.SilkNet;
using TKingEngine.Infrastructure.Input.SilkNet.Devices;

using TKingEngine.Modules.Input;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Context;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Input engine module responsible for device setup, state tracking,
    ///     context management and per-frame input processing.
    /// </summary>
    /// <remarks>
    ///     This module bridges Silk.NET input devices with the internal engine input pipeline.
    ///     It owns the full input lifecycle: creation, wiring, validation, activation
    ///     and runtime registration, and resource disposal.
    ///
    ///     Layer: TKingEngine.Root → TKingEngine.Modules.Input
    /// </remarks>
    internal sealed class InputModule :
        IEngineFeatures,
        IWireableModule,
        IValidatableModule,
        IActivateableModule,
        IRuntimeModule,
        IDisposableModule
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Root;
        // ═══ Logging Context
        private static readonly string      LogContext  = "InputModule";

        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        // ═══ Core module reference (time, event system, shared logger)
        private CoreModule   core   = null!;
        // ═══ Window module reference for input context creation
        private WindowModule window = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        public string              Name => "Input";

        /// <summary>Engine logger shared with input subsystem.</summary>
        public ILogger             Logger { get; }

        /// <summary>Raw input state container (keyboard, mouse, gamepad).</summary>
        public InputState          State          { get; private set; } = null!;

        /// <summary>Registry for input bindings and actions.</summary>
        public InputRegistry       Registry       { get; private set; } = null!;

        /// <summary>Input analysis layer (edge detection, transitions, etc.).</summary>
        public InputAnalyzer       Analyzer       { get; private set; } = null!;

        /// <summary>Manages active input contexts and switching logic.</summary>
        public InputContextManager ContextManager { get; private set; } = null!;

        /// <summary>Main input manager driving per-frame updates and device polling.</summary>
        public InputManager        Manager        { get; private set; } = null!;

        /// <summary>Query API for gameplay systems (read-only input access).</summary>
        public InputQueryService   QueryService   { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the input module with its shared engine logger.
        /// </summary>
        public InputModule(ILogger logger)
        {
            Logger = logger;

            Logger.Debug(
                LogCategory,
                LogContext,
                "InputModule constructed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Resolves dependencies from the module context and constructs
        ///     all internal input subsystems (state, registry, analyzer, etc.).
        /// </summary>
        /// <remarks>
        ///     This phase does not interact with runtime devices.
        ///     It only prepares internal structures and connects dependencies.
        /// </remarks>
        public void Wire(IEngineModuleContext context)
        {
            Logger.Debug(
                LogCategory,
                LogContext,
                "Wire phase started"
            );

            core = context.Get<CoreModule>();
            window = context.Get<WindowModule>();

            State          = new InputState(core.Logger);
            Registry       = new InputRegistry(core.Logger);
            Analyzer       = new InputAnalyzer(State, core.Logger);
            ContextManager = new InputContextManager(Registry, core.Logger);

            QueryService   = new InputQueryService(Registry, ContextManager);
            Manager        = new InputManager(core.Logger, State, Analyzer, Registry, QueryService);

            Logger.Info(
                LogCategory,
                LogContext,
                "Wire phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Validates that all required input subsystems have been
        ///     correctly initialized during the Wire phase.
        /// </summary>
        /// <remarks>
        ///     This ensures the module is in a safe state before activation.
        ///     Any missing dependency indicates a broken bootstrap sequence.
        /// </remarks>
        public void Validate()
        {
            Logger.Debug(
                LogCategory,
                LogContext,
                "Validate phase started"
            );

            ArgumentNullException.ThrowIfNull(Manager,      nameof(Manager));
            ArgumentNullException.ThrowIfNull(QueryService, nameof(QueryService));

            Logger.Info(
                LogCategory,
                LogContext,
                "Validate phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Activates runtime input systems by connecting to the window
        ///     and attaching native Silk.NET input devices.
        /// </summary>
        /// <remarks>
        ///     This phase creates and attaches platform input devices only.
        ///     Loop registration is handled separately in <see cref="Runtime"/>.
        /// </remarks>
        public void Activate()
        {
            Logger.Debug(
                LogCategory,
                LogContext,
                "Activate phase started"
            );

            var inputContext = window.Window.CreateInput();
            var devices = SilkNetInputFactory.Create(
                inputContext,
                core.Logger,
                new InputDeviceConfig
                {
                    EnableKeyboard = true,
                    EnableMouse    = true,
                    EnableGamepad  = false
                }
            );

            Manager.AttachDevices(devices);

            // ════════════════════════════════════════════════════════════
            // SELF-REGISTRATION (Root never sees this)
            // ════════════════════════════════════════════════════════════
            //loop.RegisterInitializable(Manager);
            //loop.RegisterPreUpdate(Manager);
            //loop.RegisterPostUpdate(Manager);
            //loop.RegisterDisposable(Manager);

            Logger.Info(
                LogCategory,
                LogContext,
                "Activate phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Registers the input manager's runtime systems into the engine
        ///     lifecycle pipeline via the centralized <see cref="IRuntimeRegistry"/>.
        /// </summary>
        /// <remarks>
        ///     Modules must not call <c>EngineLoopBuilder</c> directly.
        ///     All registrations are routed through the orchestrator-owned registry.
        /// </remarks>
        /// <param name="registry">
        ///     The runtime registry provided exclusively by the orchestrator.
        /// </param>
        public void Runtime(IRuntimeRegistry registry)
        {
            Logger.Debug(
                LogCategory,
                LogContext,
                "Runtime phase started"
            );

            registry.RegisterInitializable(Manager);
            registry.RegisterPreUpdate(Manager);
            registry.RegisterPostUpdate(Manager);

            Logger.Info(
                LogCategory,
                LogContext,
                "Runtime phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Releases all resources owned by this module.
        /// </summary>
        /// <remarks>
        ///     Called by the orchestrator in reverse registration order
        ///     during engine shutdown.
        ///     The module is solely responsible for cleaning up its owned resources.
        /// </remarks>
        public void Dispose()
        {
            Logger.Debug(
                LogCategory,
                LogContext,
                "Dispose phase started"
            );

            Manager?.Dispose();

            Logger.Info(
                LogCategory,
                LogContext,
                "Dispose phase completed"
            );
        }
    }
}
