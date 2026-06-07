using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Modules;
using TKingEngine.Abstractions.Engine.Modules.Context;
using TKingEngine.Abstractions.Engine.Modules.Lifecycle;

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
    /// Input engine module responsible for device setup, state tracking,
    /// context management and per-frame input processing.
    /// </summary>
    /// <remarks>
    /// This module bridges Silk.NET input devices with the internal engine input pipeline.
    /// It owns the full input lifecycle: creation, wiring, activation and update registration.
    /// 
    /// Layer: TKingEngine.Root → TKingEngine.Modules.Input
    /// </remarks>
    internal sealed class InputModule : IEngineModule, IWireableModule, IValidatableModule, IActivateableModule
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
        private CoreModule   core = null!;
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
        /// Initializes the input module with its shared engine logger.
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
        /// Resolves dependencies from the module context and constructs
        /// all internal input subsystems (state, registry, analyzer, etc.).
        /// </summary>
        /// <remarks>
        /// This phase does not interact with runtime devices.
        /// It only prepares internal structures and connects dependencies.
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
            Manager        = new InputManager(core.Logger, State, Analyzer, Registry, QueryService);
            QueryService   = new InputQueryService(Registry, ContextManager);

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
        /// Validates that all required input subsystems have been
        /// correctly initialized during the Wire phase.
        /// </summary>
        /// <remarks>
        /// This ensures the module is in a safe state before activation.
        /// Any missing dependency indicates a broken bootstrap sequence.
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
        /// Activates runtime input systems and registers update hooks
        /// into the engine loop.
        /// </summary>
        /// <remarks>
        /// This phase connects to the window system, creates native input
        /// devices via Silk.NET, and attaches the input manager to the
        /// engine loop lifecycle.
        /// </remarks>
        public void Activate(IEngineLoopBuilder loop)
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
            loop.RegisterInitializable(Manager);
            loop.RegisterPreUpdate(Manager);
            loop.RegisterPostUpdate(Manager);
            loop.RegisterDisposable(Manager);
            loop.RegisterDisposable(QueryService);

            Logger.Info(
                LogCategory,
                LogContext,
                "Activate phase completed"
            );
        }
    }
}
