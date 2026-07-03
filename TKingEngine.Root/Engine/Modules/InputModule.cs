using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Input.Backend;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;

using TKingEngine.Composition.Context;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;
using TKingEngine.Composition.Services;

using TKingEngine.Modules.Input;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Context;
using TKingEngine.Modules.Input.Facade;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     ⚙️ Input engine module responsible for device setup, state tracking,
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
        IModule,
        IBuildableModule,
        IConfigurableModule,
        IWireableModule,
        IValidatableModule,
        IActivatableModule,
        IRuntimeableModule,
        IDisposableModule
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Root;
        // ═══ Logging Context
        private static readonly string      LogContext  = "InputModule";

        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        // ═══ Window module reference for input context creation
        private WindowModule          window   = null!;

        // ═══ Backend service factory — stored in Wire(), consumed in Activate().
        private IInputBackendServices backendServices = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string              Name =>        "Input";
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
        /// <summary>Facade for gameplay systems (read-only input access).</summary>
        public InputFacade         Facade         { get; private set; } = null!;

        /// <summary>
        ///     Public API facade — the single finished <see cref="IInput"/> surface
        ///     exposed to all other modules. Implements <see cref="IInputMouseDeltaResetControl"/>
        ///     internally; no separate delta control property is needed.
        /// </summary>
        public IInput Input { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the input module with its shared engine logger.
        /// </summary>
        /// <param name="logger">Shared engine logger.</param>
        public InputModule(
            ILogger logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "InputModule constructed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Input module does not perform any build-time initialization.
        ///     All subsystems are constructed during the Wire phase where dependencies
        ///     from the module context are available.
        /// </remarks>
        public void Build()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Build skipped"
            );
        }

        // ════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Configuration phase is intentionally skipped.
        ///     Input behavior is fully defined by runtime device attachment
        ///     and context-driven binding logic.
        /// </remarks>
        public void Config()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Config skipped"
            );
        }

        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Constructs the full input subsystem stack including:
        ///     state container, registry, analyzer, context manager,
        ///     query service and input manager.
        ///     
        ///     ⚠️ No device interaction occurs in this phase.
        ///     Only internal data structures and dependencies are initialized.
        /// </remarks>
        public void Wire(
            IModuleContext  context,
            IModuleServices services
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            window = context.Get<WindowModule>();

            State          = new InputState(logger);
            Registry       = new InputRegistry(logger);
            Analyzer       = new InputAnalyzer(State, logger);
            ContextManager = new InputContextManager(Registry, logger);
            Facade         = new InputFacade(Registry, ContextManager, State);
            Manager        = new InputManager(logger, State, Analyzer, Registry, Facade);


            backendServices =
                services.Get<IInputBackendServices>();

            logger.Info(
                LogCategory,
                LogContext,
                "Wire completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Ensures that all critical input subsystems have been created
        ///     successfully during Wire phase.
        ///     
        ///     Missing manager or query service indicates a broken bootstrap sequence.
        /// </remarks>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );

            ArgumentNullException.ThrowIfNull(Manager, nameof(Manager));
            ArgumentNullException.ThrowIfNull(Facade,  nameof(Facade));

            logger.Info(
                LogCategory,
                LogContext,
                "Validate completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Connects the input module to the native window system and
        ///     attaches Silk.NET input devices.
        ///     
        ///     Device creation is platform-dependent and occurs only in this phase.
        ///     No runtime loop registration is performed here.
        /// </remarks>
        public void Activate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Activate started"
            );

            var resolver =
                backendServices.CreateResolver(
                    windowInputContext: window.InputContext,
                    deviceConfig: new InputDeviceConfig
                    {
                        EnableKeyboard = true,
                        EnableMouse = true,
                        EnableGamepad = false
                    },
                    logger: logger
            );

            // ═══ Backend is resolved via abstraction — no direct API dependency
            var backend =
                resolver.Resolve(
                    new SilkNetInputSettings()
            );

            // ═══ Initialize backend: creates SNInputContext + all devices
            backend.Initialize();

            Manager.AttachDevices(
                backend.GetDevices()
            );

            Manager.AttachDeltaControl(
                backend.GetMouseDeltaControl()
            );

            Input = Facade;

            logger.Info(
                LogCategory,
                LogContext,
                "Activate completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Registers the InputManager into the engine execution pipeline.
        ///     
        ///     The manager handles:
        ///     - initialization
        ///     - pre-update input polling
        ///     - post-update processing
        /// </remarks>
        public void Runtime(
            IRuntimeRegistry registry
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Runtime started"
            );

            registry.RegisterInitializable(Manager);
            registry.RegisterPreUpdate(Manager);
            registry.RegisterPostUpdate(Manager);

            logger.Info(
                LogCategory,
                LogContext,
                "Runtime completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Releases input runtime resources including attached devices
        ///     and the InputManager lifecycle.
        ///     
        ///     Disposal must occur in reverse registration order as enforced
        ///     by the orchestrator.
        /// </remarks>
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Manager?.Dispose();

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
