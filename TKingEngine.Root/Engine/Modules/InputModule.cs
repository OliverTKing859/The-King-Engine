using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Window;

using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

using TKingEngine.Infrastructure.Input.Backend.Services;
using TKingEngine.Internal.Configuration;

using TKingEngine.Internal.Input.Backend;
using TKingEngine.Internal.Input.Backend.Config;
using TKingEngine.Internal.Input.Backend.Settings;
using TKingEngine.Internal.Window;

using TKingEngine.Modules.Input.ActionMap.Set.Manager;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Device;
using TKingEngine.Modules.Input.Facade;
using TKingEngine.Modules.Input.Manager;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     🎮 <b>Input subsystem module</b> orchestrating input stack construction,
    ///     dependency wiring, device backend activation, runtime processing, and disposal.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Coordinates the input subsystem across the module lifecycle by
    ///         constructing the platform-agnostic input state and processing stack,
    ///         resolving the required window input context and backend services,
    ///         attaching concrete input devices, and exposing the finalized
    ///         <see cref="IInput"/> interface to the engine.
    ///     </para>
    ///
    ///     <para>
    ///         The input stack consists of dedicated components for device management,
    ///         state tracking, transition analysis, action registry management,
    ///         contextual input mapping, and per-frame lifecycle processing.
    ///     </para>
    ///
    ///     <para>
    ///         The lifecycle proceeds through the module phases:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Build"/></term>
    ///                 <description>🏗️ <i>Constructs the input device manager, state container,
    ///                 analyzer, registry, context manager, facade, and main input manager,
    ///                 then exposes the facade through <see cref="Input"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Config"/></term>
    ///                 <description>🛠️ <i>No configuration operation is performed during this phase;
    ///                 input behavior, bindings, and device configuration are handled during device
    ///                 attachment and contextual setup.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Wire"/></term>
    ///                 <description>🔌 <i>Resolves the <see cref="WindowModule"/> input context
    ///                 and <see cref="IInputBackendServices"/> required for device backend creation
    ///                 without performing device interaction.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Validate"/></term>
    ///                 <description>✅ <i>Verifies that the main <see cref="Manager"/> and
    ///                 <see cref="Facade"/> were successfully constructed.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Activate"/></term>
    ///                 <description>🚀 <i>Creates the configured input backend resolver,
    ///                 resolves and initializes the concrete device backend, and attaches
    ///                 the resulting devices to the <see cref="DeviceManager"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Runtime"/></term>
    ///                 <description>🔁 <i>Registers the <see cref="Manager"/> for initialization,
    ///                 pre-update input polling, and post-update input processing through the <see cref="IRuntimeRegistry"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Disposes the <see cref="Manager"/>, allowing attached
    ///                 physical input devices and associated runtime resources to be released.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🎮 <i>Input data flows through the subsystem from native device backends
    ///         into the device manager and state container, where it can be analyzed,
    ///         registered, contextualized, and consumed through the public
    ///         <see cref="IInput"/> facade.</i>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes and interfaces:</i>
    ///         <seealso cref="InputManager"/>
    ///         <seealso cref="InputDeviceManager"/>
    ///         <seealso cref="InputState"/>
    ///         <seealso cref="InputAnalyzer"/>
    ///         <seealso cref="InputRegistry"/>
    ///         <seealso cref="InputMapSetManager"/>
    ///         <seealso cref="InputFacade"/>
    ///         <seealso cref="IInput"/>
    ///         <seealso cref="IInputManager"/>
    ///         <seealso cref="IInputDeviceManager"/>
    ///         <seealso cref="IInputState"/>
    ///         <seealso cref="IInputAnalyzer"/>
    ///         <seealso cref="IInputRegistry"/>
    ///         <seealso cref="IInputMapSetManager"/>
    ///         <seealso cref="IInputBackendServices"/>
    ///         <seealso cref="IWindowContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputModule : IModule
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for input subsystem lifecycle diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category assigned to the input module.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifying this input module.</i></summary>
        private static readonly string      LogContext  = nameof(InputModule);

        /// <summary>
        ///     🎮 <i>Input backend settings identifying the concrete backend implementation
        ///     to be resolved during <see cref="Activate"/>.</i>
        /// </summary>
        private readonly InputSettings inputSettings;

        /// <summary>
        ///     📦 <i>Input device configuration controlling which device types are activated
        ///     during <see cref="Activate"/>.</i>
        /// </summary>
        private InputConfig inputConfig;
        private readonly ConfigurationData? engineConfiguration;
        private readonly ConfigurationData? engineSettings;
        private ConfigurationData? configuredEngineConfiguration;
        private ConfigurationData? configuredEngineSettings;

        /// <summary>
        ///     🛠️ <i>Owned concrete input backend resolved and initialized during <see cref="Activate"/>.
        ///     Disposed during <see cref="Dispose"/>.</i>
        /// </summary>
        private IInputBackend?        inputBackend;
        /// <summary>
        ///     🏭 <i>Input backend service factory resolved during the <see cref="Wire"/>
        ///     phase and consumed during <see cref="Activate"/>.</i>
        /// </summary>
        private IInputBackendServices backendServices = null!;

        /// <summary>
        ///     🪟 <i>Wired window input context providing the native input context
        ///     required for input device backend creation.</i>
        /// </summary>
        private IWindowContext        windowContext   = null!;
        private WindowModule          windowModule    = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "Input";

        /// <summary>
        ///     🔍 <i>Input processing layer responsible for detecting input transitions
        ///     such as pressed and released states.</i>
        /// </summary>
        /// <remarks>
        ///     Processes input state information supplied by <see cref="State"/>.
        /// </remarks>
        public IInputAnalyzer      Analyzer       { get; private set; } = null!;
        /// <summary>
        ///     🔀 <i>Input context manager responsible for active input contexts,
        ///     state isolation, and dynamic context switching.</i>
        /// </summary>
        /// <remarks>
        ///     Operates on the registered input mappings provided by <see cref="Registry"/>.
        /// </remarks>
        public IInputMapSetManager MapManager { get; private set; } = null!;
        /// <summary>
        ///     🎮 <i>Internal device manager responsible for input device lifecycle
        ///     and backend device integration.</i>
        /// </summary>
        public IInputDeviceManager DeviceManager  { get; private set; } = null!;
        /// <summary>
        ///     🧠 <i>Main input lifecycle manager driving per-frame device polling
        ///     and input update processing.</i>
        /// </summary>
        /// <remarks>
        ///     The manager is registered with the runtime system during <see cref="Runtime"/>.
        /// </remarks>
        public IInputManager       Manager        { get; private set; } = null!;
        /// <summary>
        ///     💾 <i>Raw input state container tracking current-frame input data
        ///     across the attached input devices.</i>
        /// </summary>
        public IInputState         State          { get; private set; } = null!;
        /// <summary>
        ///     📚 <i>Input registry maintaining abstract input bindings and
        ///     user-defined action mappings.</i>
        /// </summary>
        public IInputRegistry      Registry       { get; private set; } = null!;
        /// <summary>
        ///     🎮 <i>Internal input facade providing unified access to the
        ///     configured input state and mappings.</i>
        /// </summary>
        /// <remarks>
        ///     The facade is constructed from <see cref="Registry"/>,
        ///     <see cref="MapManager"/>, and <see cref="State"/>.
        /// </remarks>
        public InputFacade         Facade         { get; private set; } = null!;
        
        /// <summary>
        ///     🛡️ <i>Public input API surface exposed to other engine modules.</i>
        /// </summary>
        /// <remarks>
        ///     References the finalized <see cref="InputFacade"/> implementation
        ///     and provides the unified <see cref="IInput"/> interface consumed
        ///     by the rest of the engine.
        /// </remarks>
        public IInput Input => Facade;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputModule"/> class
        ///     with the primary engine logging service.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared engine logger used for input subsystem lifecycle tracking.</i></param>
        public InputModule(
            ILogger       logger,
            InputSettings inputSettings,
            InputConfig   inputConfig,
            ConfigurationData? engineConfiguration = null,
            ConfigurationData? engineSettings = null
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(inputSettings);
            ArgumentNullException.ThrowIfNull(inputConfig);

            this.logger        = logger;
            this.inputSettings = inputSettings;
            this.inputConfig   = inputConfig;
            this.engineConfiguration = engineConfiguration;
            this.engineSettings = engineSettings;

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
        ///     🏗️ Constructs the platform-agnostic input processing stack.
        ///
        ///     <para>
        ///         Creates the <see cref="InputDeviceManager"/>, <see cref="InputState"/>,
        ///         <see cref="InputAnalyzer"/>, <see cref="InputRegistry"/>,
        ///         <see cref="InputMapSetManager"/>, and <see cref="InputFacade"/>.
        ///     </para>
        ///
        ///     <para>
        ///         The <see cref="InputManager"/> is then constructed from these
        ///         components and assigned as the main lifecycle manager.
        ///     </para>
        /// </remarks>
        public void Build()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Build started"
            );

            DeviceManager = new InputDeviceManager(logger);

            State = new InputState(logger);

            Analyzer = new InputAnalyzer(
                State,
                logger
            );

            Registry = new InputRegistry(logger);

            MapManager = new InputMapSetManager(
                Registry,
                logger
            );

            Facade = new InputFacade(
                Registry,
                MapManager,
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
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🛠️ Intentionally skipped because input behavior, binding defaults,
        ///     and device configuration are handled during runtime device attachment
        ///     and contextual setup phases.
        /// </remarks>
        public void Config()
        {
            configuredEngineConfiguration = engineConfiguration;
            configuredEngineSettings = engineSettings;

            if (configuredEngineConfiguration is not null)
            {
                bool keyboard = inputConfig.EnableKeyboard;
                bool mouse = inputConfig.EnableMouse;
                bool gamepad = inputConfig.EnableGamepad;

                configuredEngineConfiguration.TryGet("Input", "EnableKeyboard", out keyboard);
                configuredEngineConfiguration.TryGet("Input", "EnableMouse", out mouse);
                configuredEngineConfiguration.TryGet("Input", "EnableGamepad", out gamepad);

                inputConfig = new InputConfig
                {
                    EnableKeyboard = keyboard,
                    EnableMouse = mouse,
                    EnableGamepad = gamepad
                };
            }

            logger.Debug(
                LogCategory,
                LogContext,
                "Input configuration accepted"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🔌 Resolves the window input context from the <see cref="WindowModule"/>
        ///     and obtains the <see cref="IInputBackendServices"/> required to create
        ///     the concrete input backend during <see cref="Activate"/>.
        ///
        ///     <para>
        ///         No device interaction or operating-system-level input allocation
        ///         is performed during this phase.
        ///     </para>
        /// </remarks>
        /// <param name="context">🧩 <i>Shared module context used to resolve the <see cref="WindowModule"/> dependency.</i></param>
        /// <param name="services">🧷 <i>Shared service container used to resolve the input backend service factory.</i></param>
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
            this.windowModule = windowModule;

            var window = windowModule.Registry.Get(windowModule.WindowId);
            windowContext    = window.Context;
            Facade.Associate(window.Id);

            backendServices  = services.Get<IInputBackendServices>();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🔍 Verifies that the primary <see cref="Manager"/> and
        ///     <see cref="Facade"/> components have been successfully constructed
        ///     during <see cref="Build"/>.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     Thrown if <see cref="Manager"/> or <see cref="Facade"/> has not
        ///     been initialized.
        /// </exception>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate input module"
            );

            ArgumentNullException.ThrowIfNull(windowContext);
            ArgumentNullException.ThrowIfNull(backendServices);

            if (DeviceManager is null)
                throw new InvalidOperationException(
                    "Input device manager is not initialized."
            );

            if (State is null)
                throw new InvalidOperationException(
                    "Input state is not initialized."
            );

            if (Analyzer is null)
                throw new InvalidOperationException(
                    "Input analyzer is not initialized."
            );

            if (Registry is null)
                throw new InvalidOperationException(
                    "Input registry is not initialized."
            );

            if (MapManager is null)
                throw new InvalidOperationException(
                    "Input context manager is not initialized."
            );

            if (Facade is null)
                throw new InvalidOperationException(
                    "Input facade is not initialized."
            );

            if (Manager is null)
                throw new InvalidOperationException(
                    "Input manager is not initialized."
            );

            if (Input is null)
                throw new InvalidOperationException(
                    "Input dependency is not initialized."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🚀 Creates the configured input backend resolver using the wired
        ///     window input context and engine input configuration.
        ///
        ///     <para>
        ///         The resolved backend is initialized and its devices are attached
        ///         to the <see cref="DeviceManager"/>.
        ///     </para>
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
                inputConfig,
                logger
            );

            // ═══ Backend is resolved via abstraction — no direct API dependency
            inputBackend = resolver.Resolve(inputSettings);

            // ═══ Initialize backend: creates SNInputContext + all devices
            inputBackend.Initialize();

            DeviceManager.AttachDevices(inputBackend.GetDevices());

            //DeviceManager.AttachDeltaControl(backend.GetMouseResetDelta());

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
        ///     🔁 Registers the <see cref="Manager"/> with the runtime registry
        ///     for input initialization, pre-update polling, and post-update processing.
        ///
        ///     <para>
        ///         The pre-update phase is used for polling input state, while the
        ///         post-update phase provides the corresponding input update processing.
        ///     </para>
        /// </remarks>
        /// <param name="registry">📚 <i>Central runtime registry provided by the engine orchestrator.</i></param>
        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            logger.Info(
                LogCategory,
                LogContext,
                "Runtime started"
            );

            registry.RegisterInitializable(Manager);
            registry.RegisterPreUpdate(Manager);
            registry.RegisterPreUpdate(new WindowModeDeltaControl(windowModule, Input));
            registry.RegisterPostUpdate(Manager);
        }

        private sealed class WindowModeDeltaControl : IPreTickable
        {
            private readonly IWindow window;
            private readonly IMouseDeltaControl deltaControl;
            private WindowMode lastMode;

            public WindowModeDeltaControl(WindowModule windowModule, IInput input)
            {
                var instance = windowModule.Registry.Get(windowModule.WindowId);
                window = instance.Window;
                deltaControl = input;
                lastMode = window.Mode;
            }

            public void PreTick(double preDeltaTime)
            {
                if (window.Mode == lastMode)
                    return;

                lastMode = window.Mode;
                deltaControl.MouseDeltaControl();
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🧹 Disposes the <see cref="Manager"/>, allowing the input lifecycle
        ///     manager to release attached physical device resources and associated
        ///     runtime state.
        /// </remarks>
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Manager?.Dispose();
            inputBackend?.Dispose();

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
