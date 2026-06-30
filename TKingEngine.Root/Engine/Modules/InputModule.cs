using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Config;
using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Input.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Manager;

using TKingEngine.Composition.Context;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;
using TKingEngine.Composition.Services;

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
        private WindowModule window = null!;

        // ═══ 
        private IInputManager manager = null!;
        // ═══ 
        private IInput facade  = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string              Name => "Input";

        /// <summary>
        /// 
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
            IModuleContext context
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            window = context.Get<WindowModule>();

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

            //ArgumentNullException.ThrowIfNull(manager, nameof(manager));
            //ArgumentNullException.ThrowIfNull(facade, nameof(facade));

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
        public void Activate(
            IModuleServices services
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Activate started"
            );

            var backendServices =
                services.Get<IInputBackendServices>();

            var resolver =
                backendServices.CreateResolver(
                    logger: logger
            );

            var settings =
                new SilkNetInputSettings
                {
                    DeviceConfig = new InputDeviceConfig
                    {
                        EnableKeyboard = true,
                        EnableMouse = true,
                        EnableGamepad = false
                    }
                };

            var factory =
                resolver.Resolve(
                    settings
                );

            var backend =
                factory.Create(
                    settings,
                    window.Manager.CreateInput()
                );

            var devices =
                backend.CreateDevices();

            var inputService =
                services.Get<IInputService>();

            var runtime =
                inputService.Create(logger);

            manager =
                runtime.Manager;
            facade =
                runtime.Facade;

            Input = facade;

            manager.AttachDevices(devices);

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
        public void Runtime(IRuntimeRegistry registry)
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Runtime started"
            );

            registry.RegisterInitializable(manager);
            registry.RegisterPreUpdate(manager);
            registry.RegisterPostUpdate(manager);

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

            manager?.Dispose();

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
