using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor;
using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Configuration;
using TKingEngine.Internal.Cursor.Device;
using TKingEngine.Internal.Cursor.Settings;
using TKingEngine.Internal.Window;

using TKingEngine.Core.Module;
using TKingEngine.Core.Services;

using TKingEngine.Infrastructure.Cursor.Backend;
using TKingEngine.Infrastructure.Cursor.Backend.Services;

using TKingEngine.Modules.Cursor.Contracts;
using TKingEngine.Modules.Cursor.Device;
using TKingEngine.Modules.Cursor.Facade;
using TKingEngine.Modules.Cursor.Manager;
using TKingEngine.Modules.Cursor.State;
using TKingEngine.Modules.Input.Contracts;
using TKingEngine.Modules.Window.Contracts;

namespace TKingEngine.Modules.Cursor
{
    /// <summary>
    ///     🖱️ <b>Cursor subsystem module</b> orchestrating cursor construction,
    ///     dependency wiring, backend activation, runtime registration, and disposal.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Coordinates the cursor subsystem across the module lifecycle by
    ///         resolving required window, input, and backend services and constructing
    ///         the corresponding cursor state, device, manager, and facade components.
    ///     </para>
    ///
    ///     <para>
    ///         The lifecycle proceeds through the module phases:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Build"/></term>
    ///                 <description>🏗️ <i>Creates the internal cursor device manager.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Config"/></term>
    ///                 <description>🛠️ <i>No configuration operation is performed.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Wire"/></term>
    ///                 <description>🔌 <i>Resolves window, input, and backend service dependencies and creates cursor-facing components.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Validate"/></term>
    ///                 <description>✅ <i>Verifies required cursor subsystem dependencies and components.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Activate"/></term>
    ///                 <description>🚀 <i>Resolves the configured cursor backend and attaches its device.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Runtime"/></term>
    ///                 <description>🔁 <i>Registers the cursor manager into the pre-update execution phase.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Disposes the cursor manager and clears subsystem references.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes and interfaces:</i>
    ///         <seealso cref="CursorDeviceManager"/>
    ///         <seealso cref="CursorFacade"/>
    ///         <seealso cref="CursorManager"/>
    ///         <seealso cref="CursorState"/>
    ///         <seealso cref="ICursor"/>
    ///         <seealso cref="ICursorDevice"/>
    ///         <seealso cref="ICursorManager"/>
    ///         <seealso cref="ICursorState"/>
    ///         <seealso cref="ICursorBackendServices"/>
    ///         <seealso cref="IWindowContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class CursorModule :
        IModule,
        IBackendServiceRegistrar,
        ICursorContract
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger instance used for cursor module lifecycle diagnostics.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging category associated with root-level engine module operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;

        /// <summary>🧭 <i>Logging context identifier for the cursor module.</i></summary>
        private static readonly string      LogContext  = nameof(CursorModule);

        /// <summary>
        ///     🖱️ <i>Backend settings identifying the concrete cursor backend implementation
        ///     to be resolved during <see cref="Activate"/>.</i>
        /// </summary>
        private readonly CursorSettings     _cursorSettings;
        private readonly ConfigurationData? _engineConfiguration;
        private          ConfigurationData? _configuredEngineConfiguration;

        /// <summary>
        ///     🛠️ <i>Owned concrete cursor backend resolved during <see cref="Activate"/>.
        ///     Retained for the module lifetime to ensure the backend and its underlying
        ///     cursor context remain valid while the cursor device is in use.</i>
        /// </summary>
        private ICursorBackend?        _cursorBackend;

        /// <summary>🏭 <i>Cursor backend service factory resolved during the wire phase and consumed during activation.</i></summary>
        private ICursorBackendServices _cursorBackendServices = null!;

        /// <summary>🪟 <i>Window context required for cursor backend resolution and cursor state construction.</i></summary>
        private IWindowContext         _windowContext = null!;
        private ICursorWindowContract? _windowServices;

        /// <summary>🪟 <i>Window abstraction associated with the active cursor subsystem.</i></summary>
        private IWindow _window = null!;

        /// <summary>🎮 <i>Input service providing mouse state and delta reset functionality.</i></summary>
        private IInput  _input  = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name    => "Cursor";

        public IReadOnlyCollection<string> Dependencies { get; } = ["Window", "Input"];
        public TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity DisposalAffinity
            => TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Platform;

        /// <summary>🧩 Internal cursor device lifecycle manager.</summary>
        public CursorDeviceManager DeviceManager { get; private set; } = null!;

        /// <summary>💾 Cursor state containing active cursor state and subsystem references.</summary>
        public ICursorState        State         { get; private set; } = null!;

        /// <summary>🧠 Cursor manager responsible for runtime cursor processing.</summary>
        public ICursorManager      Manager       { get; private set; } = null!;

        /// <summary>🎯 Cursor facade exposing high-level cursor operations.</summary>
        public CursorFacade        Facade        { get; private set; } = null!;

        /// <summary>
        ///     🛡️ <b>Public cursor API surface</b> exposed to other engine modules.
        /// </summary>
        /// <remarks>
        ///     Other modules access cursor functionality through this interface
        ///     rather than the internal cursor implementation.
        /// </remarks>
        public ICursor Cursor => Facade;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="CursorModule"/> class.
        /// </summary>
        /// <param name="logger">
        ///     🖨️ <i>Shared engine logger used for cursor module diagnostics.</i>
        /// </param>
        public CursorModule(
            ILogger            logger,
            CursorSettings     cursorSettings,
            ConfigurationData? engineConfiguration = null
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(cursorSettings);

            this._logger              = logger;
            this._cursorSettings      = cursorSettings;
            this._engineConfiguration = engineConfiguration;

            logger.Debug(
                LogCategory,
                LogContext,
                "CursorModule constructed"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SERVICE REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void RegisterBackendServices(IServiceRegistry services)
            => services.Register<ICursorBackendServices>(new TKingEngine.Infrastructure.Cursor.Backend.Services.CursorBackendServices());

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Creates the internal <see cref="CursorDeviceManager"/>.
        ///     No concrete cursor hardware device is attached during this phase.
        /// </remarks>
        public void Build()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Build started"
                );

            // ═══ Create internal device manager.
            // ═══ No concrete hardware device exists yet.
            DeviceManager = new CursorDeviceManager(_logger);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     No configuration operation is performed during this phase.
        ///     Cursor behavior is established through the resolved runtime state
        ///     and window context.
        /// </remarks>
        public void Configure()
        {
            _configuredEngineConfiguration = _engineConfiguration;

            _logger.Debug(
                LogCategory,
                LogContext,
                "Cursor configuration accepted"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Resolves the required window and input module dependencies together
        ///     with the <see cref="ICursorBackendServices"/> service.
        ///
        ///     <para>
        ///         The cursor state, manager, facade, and public cursor surface
        ///         are created from the resolved dependencies.
        ///     </para>
        /// </remarks>
        /// <param name="context">🧩 <i>Module context used to resolve dependent modules.</i></param>
        /// <param name="services">🧷 <i>Service context used to resolve cursor backend services.</i></param>
        public void Wire(IModuleContext modules, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(services);

            _logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
                );

            // ═══ Wired Modules
            IInputPlatformContract inputServices = modules.GetContract<IInputPlatformContract>();
            ICursorWindowContract windowServices = modules.GetContract<ICursorWindowContract>();
            _windowServices = windowServices;

            _windowContext = windowServices.Context;
            _window        = windowServices.Window;
            _input         = inputServices.Input;

            // ═══ Store backend services — resolver is created in Activate()
            // ═══ once input. InputContext is available
            _cursorBackendServices = services.Get<ICursorBackendServices>();

            // ═══ CursorState — IInput serves as both IInputMouseState and IInputMouseDeltaResetControl
            State   = new CursorState(
                _logger,
                _input,
                _window,
                DeviceManager,
                _input,
                windowServices.RequestCursorMode,
                windowServices.RequestCursorPosition
                );
            Manager = new CursorManager(
                State,
                DeviceManager
                );
            Facade  = new CursorFacade(windowServices.WindowId, State);

            _logger.Info(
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
        ///     Verifies that the required input dependency, backend services,
        ///     device manager, cursor state, manager, and facade are available.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when a mandatory cursor subsystem dependency or component is missing.
        /// </exception>
        public void Validate()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Validating cursor module."
                );

            if (_input is null)
                throw new InvalidOperationException(
                    "Cursor input dependency is not initialized."
                    );

            if (_cursorBackendServices is null)
                throw new InvalidOperationException(
                    "Cursor backend services are not initialized."
                    );

            if (DeviceManager is null)
                throw new InvalidOperationException(
                    "Cursor device manager is not initialized."
                    );

            if (State is null)
                throw new InvalidOperationException(
                    "Cursor state is not initialized."
                    );

            if (Manager is null)
                throw new InvalidOperationException(
                    "Cursor manager is not initialized."
                    );

            if (Facade is null)
                throw new InvalidOperationException(
                    "Cursor facade is not initialized."
                    );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Creates the cursor backend resolver from the resolved window and input
        ///     dependencies, resolves the configured cursor backend, and attaches its
        ///     device to the <see cref="DeviceManager"/>.
        /// </remarks>
        public void Activate()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Activate started"
                );

            // ═══ Build the resolver now that both prerequisites are ready.
            var resolver =
                _cursorBackendServices.CreateResolver(
                    _windowContext,
                    _input,
                    _logger
                    );

            // ═══ Backend is resolved via abstraction layer (no direct cursor API dependency)
            _cursorBackend = resolver.Resolve(_cursorSettings);

            // ═══ Supply the concrete hardware device to the device manager.
            // ═══ CursorState remains completely unaware of the backend.
            DeviceManager.AttachDevice(_cursorBackend.GetDevice());
            _windowServices!.BindCursorPlatformHandlers(
                State.ApplyPlatformMode,
                State.ApplyPlatformPosition
                );

            _logger.Info(
                LogCategory,
                LogContext,
                "Activate completed"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Registers the <see cref="Manager"/> for execution during the
        ///     engine pre-update phase.
        /// </remarks>
        /// <param name="registry">
        ///     📚 <i>Runtime registry used to register cursor execution.</i>
        /// </param>
        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            _logger.Info(
                LogCategory,
                LogContext,
                "Runtime started"
                );

            registry.RegisterPreUpdate(Manager);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Disposes the cursor manager and clears the references maintained
        ///     by the module.
        /// </remarks>
        public void Shutdown()
            => _windowServices?.UnbindCursorPlatformHandlers();

        public void Disposed()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
                );

            _windowServices?.UnbindCursorPlatformHandlers();
            Manager?.Dispose();

            Facade        = null!;
            State         = null!;
            Manager       = null!;
            DeviceManager = null!;

            _windowContext = null!;
            _input         = null!;

            _cursorBackend         = null!;
            _cursorBackendServices = null!;
            _windowServices = null;

            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONTRACT SURFACE
        // ════════════════════════════════════════════════════════════════════════════════
        ICursor ICursorContract.Cursor => Cursor;
    }
}
