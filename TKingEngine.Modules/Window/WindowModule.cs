using System.Diagnostics;

using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Backend.Settings;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Context.InputContext;
using TKingEngine.Internal.Window.Device;

using TKingEngine.Core.Module;
using TKingEngine.Core.Services;

using TKingEngine.Infrastructure.Window.Backend;
using TKingEngine.Infrastructure.Window.Backend.Resolver;
using TKingEngine.Infrastructure.Window.Backend.Services;

using TKingEngine.Modules.Configuration.Contracts;
using TKingEngine.Modules.Window.Config;
using TKingEngine.Modules.Window.Contracts;
using TKingEngine.Modules.Window.Facade;
using TKingEngine.Modules.Window.Instance;
using TKingEngine.Modules.Window.Manager;
using TKingEngine.Modules.Window.Platform;
using TKingEngine.Modules.Window.Registry;

namespace TKingEngine.Modules.Window
{
    /// <summary>
    ///     🪟 <b>Window subsystem module</b> orchestrating window backend resolution,
    ///     dependency wiring, window context construction, facade creation, and disposal.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Coordinates the window subsystem across the module lifecycle by
    ///         resolving the configured <see cref="IWindowBackend"/>, creating the
    ///         corresponding <see cref="WindowContext"/> and <see cref="WindowFacade"/>,
    ///         and exposing the resulting window services to the engine.
    ///     </para>
    ///
    ///     <para>
    ///         The lifecycle proceeds through the module phases:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Build"/></term>
    ///                 <description>🏗️ <i>No construction operation is performed during this phase
    ///                 because the window subsystem requires no early buffer allocations or pre-initialization.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Config"/></term>
    ///                 <description>🛠️ <i>No configuration operation is performed during
    ///                 this phase; window configuration is consumed during <see cref="Wire"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Wire"/></term>
    ///                 <description>🔌 <i>Resolves <see cref="IWindowBackendServices"/>,
    ///                 creates the <see cref="IWindowBackendResolver"/>, resolves the
    ///                 configured <see cref="IWindowBackend"/>, and constructs the <see cref="WindowContext"/> and <see cref="WindowFacade"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Validate"/></term>
    ///                 <description>✅ <i>Verifies that the window backend has been
    ///                 successfully resolved during <see cref="Wire"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Activate"/></term>
    ///                 <description>🚀 <i>No activation operation is performed because
    ///                 window initialization and backend setup are completed during <see cref="Wire"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Runtime"/></term>
    ///                 <description>🔁 <i>No runtime registration is performed because
    ///                 window events and messaging loops are managed by the underlying window backend.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Clears the active backend reference during engine shutdown.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes and interfaces:</i>
    ///         <seealso cref="IWindowBackend"/>
    ///         <seealso cref="IWindowBackendResolver"/>
    ///         <seealso cref="IWindowBackendServices"/>
    ///         <seealso cref="IWindow"/>
    ///         <seealso cref="WindowFacade"/>
    ///         <seealso cref="WindowContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class WindowModule : IModule, IBackendServiceRegistrar,
        IWindowInputContract,
        ICursorWindowContract,
        IGraphicsWindowContract,
        IWindowPlatformContract,
        IWindowConfigurationContract,
        IConfigurationChangeConsumer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for window subsystem lifecycle diagnostics.</i></summary>
        private readonly ILogger _logger;
        private          long    _modeCallbackSequence;

        /// <summary>📦 <i>Logging category assigned to the window module.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;

        /// <summary>🧭 <i>Logging context identifying this window module.</i></summary>
        private static readonly string      LogContext  = nameof(WindowModule);

        /// <summary>
        ///     🪟 <i>Backend settings identifying the concrete window backend implementation
        ///     to be resolved during <see cref="Wire"/>.</i>
        /// </summary>
        private readonly WindowBackendSettings _backendSettings;

        /// <summary>
        ///     ⚙️ <i>Window configuration controlling window dimensions, title, and display mode.</i>
        /// </summary>
        private EngineWindowConfig _windowConfig;

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════════════════════════
        private IWindowBackendServices     _backendServices = null!;
        private IEngineThreadingContext    _threading = null!;
        private WindowPlatformCommandQueue _platformCommands = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        private WindowConfigurationService Configuration { get; set; } = null!;

        /// <inheritdoc />
        public string Name => "Window";

        public IReadOnlyCollection<string> Dependencies { get; } = ["Configuration"];
        public TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity DisposalAffinity
            => TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Platform;

        /// <summary>
        ///     🪟 <i>Window context exposing the window-related context supplied by
        ///     the active <see cref="IWindowBackend"/>.</i>
        /// </summary>
        /// <remarks>
        ///     The context is created during <see cref="Wire"/> from the backend's
        ///     window context.
        /// </remarks>

        /// <summary>
        ///     🛠️ <i>Active window backend instance resolved during the
        ///     <see cref="Wire"/> phase.</i>
        /// </summary>
        /// <summary>
        ///     🪟 <i>Low-level window interface exposed through the active
        ///     <see cref="WindowFacade"/>.</i>
        /// </summary>
        /// <remarks>
        ///     References the same facade instance assigned during <see cref="Wire"/>.
        /// </remarks>
        /// <summary>Owns and indexes all windows created by this module.</summary>
        public IWindowRegistry Registry { get; private set; } = null!;
        internal IWindowManager Manager { get; private set; } = null!;
        internal WindowInstanceFactory InstanceFactory { get; private set; } = null!;
        internal WindowPlatformCommandQueue PlatformCommands => _platformCommands;

        /// <summary>
        ///     Stable identifier for the Window instance owned by this game runtime.
        /// </summary>
        public WindowId WindowId { get; private set; }

        public IWindowContext Context
            => Registry.Get(WindowId).Context;

        public IWindow Window
            => Registry.Get(WindowId).Window;

        public IWindowDevice Device
            => Registry.Get(WindowId).Device;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="WindowModule"/> class
        ///     with the primary engine logging service.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared logging instance used for window subsystem diagnostics.</i></param>
        public WindowModule(
            ILogger               logger,
            WindowBackendSettings backendSettings,
            EngineWindowConfig    windowConfig
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(backendSettings);
            ArgumentNullException.ThrowIfNull(windowConfig);

            this._logger           = logger;
            this._backendSettings  = backendSettings;
            this._windowConfig     = windowConfig;

            logger.Debug(
                LogCategory,
                LogContext,
                "WindowModule constructed"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SERVICE REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void RegisterBackendServices(IServiceRegistry services)
            => services.Register<IWindowBackendServices>(new TKingEngine.Infrastructure.Window.Backend.Services.WindowBackendServices());

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🏗️ Intentionally skipped because the window subsystem requires no
        ///     early buffer allocations or pre-initialization.
        /// </remarks>
        public void Build()
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Build skipped"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🛠️ Intentionally skipped because window configuration parsing and
        ///     setup are deferred to the <see cref="Wire"/> phase.
        /// </remarks>
        public void Configure()
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Configuration preparation deferred to Wire"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🔌 Resolves <see cref="IWindowBackendServices"/> from the service context
        ///     and creates the corresponding <see cref="IWindowBackendResolver"/>.
        ///
        ///     <para>
        ///         The resolver uses the configured window and graphics settings to
        ///         resolve the concrete <see cref="IWindowBackend"/>.
        ///     </para>
        ///
        ///     <para>
        ///         After backend resolution, the module creates the
        ///         <see cref="WindowContext"/> from the backend window context and
        ///         creates the <see cref="WindowFacade"/> from the backend window.
        ///     </para>
        /// </remarks>
        /// <param name="context">🧩 <i>Shared module context used for module dependency resolution.</i></param>
        /// <param name="services">🧷 <i>Shared service container providing type-based service lookup.</i></param>
        public void Wire(IModuleContext modules, IServiceContext services)
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
                );

            IConfigurationContracts configuration = modules.GetContract<IConfigurationContracts>();
            Configuration = new WindowConfigurationService(
                _logger,
                () => configuration.Configuration,
                _windowConfig,
                configuration.PersistSection
                );
            _windowConfig = Configuration.Prepare();

            var backendServices = services.Get<IWindowBackendServices>();
            this._backendServices = backendServices;
            _threading = services.Get<IEngineThreadingContext>();
            _platformCommands = new WindowPlatformCommandQueue(_logger, _threading);
            Configuration.BindThreadingContext(_threading);
            Configuration.BindPlatformCommands(_platformCommands);

            Registry = new WindowRegistry(_ => throw new InvalidOperationException(
                "Window creation must use WindowInstanceFactory."
                )
            );
            Manager = new WindowManager(Registry);
            InstanceFactory = new WindowInstanceFactory(
                Registry,
                (creation, _) => backendServices
                    .CreateResolver(creation, _logger)
                    .Resolve(_backendSettings)
                );

            WindowId = InstanceFactory.Create(
                new WindowCreationData(
                    _windowConfig.Title,
                    new Vec2I<int>(_windowConfig.Width, _windowConfig.Height),
                    _windowConfig.Resizable
                    )
                ).Id;

            _platformCommands.BindCloseHandler(id =>
            {
                var device = Registry.Get(id).Device;
                if (device.IsOpen)
                    device.Close();
            }
            );

            Configuration.BindTransition(
                mode => Registry.Get(WindowId).Transition.Execute(mode)
                );
            _platformCommands.BindWindowModeHandler(mode =>
            {
                long sequence = Interlocked.Increment(ref _modeCallbackSequence);
                long start = Stopwatch.GetTimestamp();
                _logger.Debug(LogCategory, LogContext,
                    $"DIAGNOSTIC WINDOW MODE CALLBACK | Sequence={sequence} | Mode={mode} | " +
                    $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
                );
                Registry.Get(WindowId).Transition.Execute(mode);
                _logger.Debug(LogCategory, LogContext,
                    $"DIAGNOSTIC WINDOW MODE CALLBACK COMPLETE | Sequence={sequence} | Mode={mode} | " +
                    $"DurationMs={Stopwatch.GetElapsedTime(start).TotalMilliseconds:F3} | " +
                    $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
                );
            }
            );
            _platformCommands.BindWindowTitleHandler(title =>
                Registry.Get(WindowId).Device.SetTitle(title)
            );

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
        ///     🔍 Verifies that the window backend has been successfully resolved
        ///     and assigned during the <see cref="Wire"/> phase.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        ///     Thrown if <see cref="Backend"/> has not been initialized during
        ///     <see cref="Wire"/>.
        /// </exception>
        public void Validate()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Validate window module"
                );
            if (Registry is null || Registry.Windows.Count == 0)
                throw new InvalidOperationException(
                    "Window manager has no initialized window instances."
                    );

            var window = Registry.Get(WindowId);

            if (window.Context is null)
                throw new InvalidOperationException(
                    "Window context is not initialized."
                    );

            if (window.Facade is null)
                throw new InvalidOperationException(
                    "Window facade is not initialized."
                    );

            if (window.Window is null)
                throw new InvalidOperationException(
                    "Window instance is not initialized."
                    );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🚀 Intentionally skipped because window initialization and backend
        ///     setup are fully completed during the <see cref="Wire"/> phase.
        /// </remarks>
        public void Activate()
        {
            Configuration.Activate();

            _logger.Debug(
                LogCategory,
                LogContext,
                "Activate skipped (window already initialized in Wire phase)"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🔁 Intentionally skipped because the window subsystem does not register
        ///     systems into the engine execution loop directly.
        ///
        ///     <para>
        ///         Window events and messaging loops are managed by the underlying
        ///         window backend.
        ///     </para>
        /// </remarks>
        /// <param name="registry">📚 <i>Central runtime registry provided by the module orchestrator.</i></param>
        public void Runtime(IRuntimeRegistry registry)
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Runtime skipped"
                );
        }

        public IWindowInputContext GetInputContext()
            => Registry.Get(WindowId).Context.GetInput();

        public bool RequestCursorMode(CursorMode mode)
            => _platformCommands.RequestCursorMode(mode);

        public bool RequestCursorPosition(Vec2F<double> position)
            => _platformCommands.RequestCursorPosition(position);

        public bool ApplyExternalConfiguration(IGameConfiguration configuration)
            => Configuration.ApplyExternalConfiguration(configuration);

        public RuntimeSettingsChangeResult ApplyRuntimeSettings(WindowSettingsChange change)
            => Configuration.ApplyRuntimeSettings(change);

        public bool ApplyExternalConfigurationOnGameThread(WindowSettingsChange change)
            => Configuration.ApplyExternalConfigurationOnGameThread(change);

        public void BindGameThreadDispatcher(Func<WindowSettingsChange, bool> dispatcher)
            => Configuration.BindGameThreadDispatcher(dispatcher);

        public void ProcessPlatformCommands()
            => _platformCommands.ProcessPending();

        public void StopAcceptingPlatformCommands()
            => _platformCommands.StopAccepting();

        public bool RequestPlatformClose(WindowId id)
            => _platformCommands.RequestClose(id);

        public void BindCursorPlatformHandlers(
            Action<CursorMode>    applyMode,
            Action<Vec2F<double>> applyPosition
            )
            => _platformCommands.BindCursorHandlers(applyMode, applyPosition);

        public void UnbindCursorPlatformHandlers()
            => _platformCommands.UnbindCursorHandlers();

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🧹 Clears the active <see cref="Backend"/> reference.
        ///
        ///     <para>
        ///         Transitive backend disposal is handled by the backend system.
        ///     </para>
        /// </remarks>
        public void Shutdown()
            => _platformCommands?.StopAccepting();

        public void Disposed()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
                );

            _platformCommands?.StopAccepting();

            if (Manager is not null && _threading is not null)
            {
                using (_threading.EnterRole(ThreadRole.Platform))
                    Manager.Dispose();
            }

            Registry = null!;
            Manager = null!;

            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
                );
        }
    }
}
