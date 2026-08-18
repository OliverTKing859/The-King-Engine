using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input;

using TKingEngine.Composition.Context.Modules;
using TKingEngine.Composition.Context.Services;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;

using TKingEngine.Infrastructure.Input.Backend.Services;

using TKingEngine.Internal.Composition.Module;
using TKingEngine.Internal.Window;
using TKingEngine.Modules.Input.ActionMap.Set;
using TKingEngine.Modules.Input.ActionMap.Set.Manager;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Device;
using TKingEngine.Modules.Input.Facade;
using TKingEngine.Modules.Input.Manager;
using TKingEngine.Modules.Input.Map.Service;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;

using TKingEngine.Root.Engine.Config;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     ⚙️ Pure orchestration module responsible for managing the <b>input subsystem lifecycle</b>,
    ///     device setup, state tracking, and per-frame input processing.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <b>InputModule</b> bridges native input devices with the internal engine input pipeline.
    ///         It owns the complete input lifecycle from structural dependency wiring to runtime event processing.
    ///     </para>
    ///
    ///     <para>
    ///         The primary responsibilities of this module include:
    ///         <list type="number">
    ///             <item>
    ///                 <term>Subsystem Wiring</term>
    ///                 <description>🛠️ <i>Constructs the input state, registry, analyzer, and context managers during <see cref="Wire"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Device Activation</term>
    ///                 <description>🚀 <i>Resolves and initializes concrete device backends (e.g., Silk.NET) during <see cref="Activate"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Runtime Execution</term>
    ///                 <description>🔁 <i>Registers pre-update polling and post-update state tracking loops via <see cref="InputManager"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Data Encapsulation</term>
    ///                 <description>🎮 <i>Exposes a unified, safe <see cref="IInput"/> facade for gameplay modules to consume.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         ⚙️ <i>Related classes:</i>
    ///         <seealso cref="InputManager"/>
    ///         <seealso cref="InputState"/>
    ///         <seealso cref="InputFacade"/>
    ///     </para>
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
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "InputModule";

        /// <summary>🏭 <i>Backend service factory resolved during Wire phase and consumed in Activate phase.</i></summary>
        private IInputBackendServices backendServices = null!;

        /// <summary>🪟 <i>Wired dependency providing the native window input context required for device attachment.</i></summary>
        private IWindowContext        windowContext = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string                  Name =>        "Input";

        /// <summary>🔍 Processing layer responsible for edge detection (pressed/released) and transition analytics.</summary>
        public IInputAnalyzer          Analyzer       { get; private set; } = null!;
        /// <summary>🔀 Handles active input contexts, state isolation, and dynamic context switching.</summary>
        public IInputMapSetManager ContextManager { get; private set; } = null!;
        /// <summary>🎮 Internal device manager responsible for hardware input device lifecycle and backend integration.</summary>
        public IInputDeviceManager     DeviceManager  { get; private set; } = null!;
        /// <summary>🧠 Main lifecycle manager driving per-frame device polling and update loops.</summary>
        public IInputManager           Manager        { get; private set; } = null!;
        /// <summary>💾 Raw input state container tracking current frame input across all devices.</summary>
        public IInputState             State          { get; private set; } = null!;
        /// <summary>📚 Registry maintaining abstract input bindings and user-defined action mappings.</summary>
        public IInputRegistry          Registry       { get; private set; } = null!;
        /// <summary>🎮 Internal facade providing unified, read-only input state access.</summary>
        public InputFacade Facade { get; private set; } = null!;

        /// <summary>
        ///     🛡️ Public API facade — the single finalized <see cref="IInput"/> surface exposed to all other engine modules.
        /// </summary>
        /// <remarks>
        ///     Internally implements delta mouse controls. Other modules consume input solely through this interface.
        /// </remarks>
        public IInput Input { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputModule"/> class.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared engine logger used for input lifecycle tracking.</i></param>
        public InputModule(ILogger logger)
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "InputModule constructed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Intentionally skipped. All data structures and logic subsystems require dependencies
        ///     resolved from the <see cref="Wire"/> phase.
        /// </remarks>
        public void Build()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Build started"
            );

            DeviceManager  = new InputDeviceManager(logger);
            State          = new InputState(logger);
            Analyzer       = new InputAnalyzer(State, logger);
            Registry       = new InputRegistry(logger);
            ContextManager = new InputMapSetManager(Registry, logger);
            Facade         = new InputFacade(
                Registry,
                ContextManager,
                State
            );

            Manager = new InputManager(
                logger,
                DeviceManager,
                State,
                Analyzer,
                Registry,
                Facade
            );

            Input = Facade;

            logger.Info(
                LogCategory,
                LogContext,
                "Build completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Intentionally skipped. Input behavior, binding defaults, and device configurations are fully
        ///     handled during runtime device attachment and contextual setup phases.
        /// </remarks>
        public void Config()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Config skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Constructs the full, platform-agnostic input stack including <see cref="State"/>, <see cref="Registry"/>,
        ///     <see cref="Analyzer"/>, and <see cref="Manager"/>. No device interaction or OS-level allocations occur here.
        /// </remarks>
        /// <param name="context">🧩 <i>Shared module context used to resolve the <see cref="WindowModule"/>.</i></param>
        /// <param name="services">🧷 <i>Shared service container used to resolve the backend service factory.</i></param>
        public void Wire(
            IModuleContext  context,
            IServiceContext services
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            var windowModule = context.Get<WindowModule>();

            windowContext    = windowModule.Context;

            backendServices  = services.Get<IInputBackendServices>();

            logger.Info(
                LogCategory,
                LogContext,
                "Wire completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Ensures that critical systems like <see cref="Manager"/> and <see cref="Facade"/> were instantiated successfully.
        /// </remarks>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );

            ArgumentNullException.ThrowIfNull(Manager,nameof(Manager));

            ArgumentNullException.ThrowIfNull(Facade,nameof(Facade));

            logger.Info(
                LogCategory,
                LogContext,
                "Validate completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Resolves the concrete device backend via <see cref="IInputBackendServices"/>, applying configuration
        ///     to enable the keyboard and mouse. Devices are initialized and attached to the <see cref="Manager"/>,
        ///     finalizing the <see cref="Input"/> facade mapping.
        /// </remarks>
        public void Activate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Activate started"
            );

            var resolver = backendServices.CreateResolver(
                windowContext.GetInput(),
                EngineConfig.InputConfig,
                logger
            );

            // ═══ Backend is resolved via abstraction — no direct API dependency
            var backend = resolver.Resolve(EngineConfig.InputSettings);

            // ═══ Initialize backend: creates SNInputContext + all devices
            backend.Initialize();

            DeviceManager.AttachDevices(backend.GetDevices());

            DeviceManager.AttachDeltaControl(backend.GetMouseResetDelta());

            logger.Info(
                LogCategory,
                LogContext,
                "Activate completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Registers <see cref="Manager"/> to run prior to updates (polling state) and after updates (resetting delta).
        /// </remarks>
        /// <param name="registry">📚 <i>Central runtime registry provided by the engine orchestrator.</i></param>
        public void Runtime(IRuntimeRegistry registry)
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

        // ════════════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Disposes the <see cref="Manager"/>, safely unhooking attached physical devices and clearing memory.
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
