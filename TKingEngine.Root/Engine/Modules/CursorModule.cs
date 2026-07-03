using TKingEngine.Abstractions.Infrastructure.Cursor.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;

using TKingEngine.Composition.Context;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;
using TKingEngine.Composition.Services;

using TKingEngine.Modules.Cursor;
using TKingEngine.Modules.Cursor.Facade;
using TKingEngine.Modules.Cursor.State;

using TKingEngine.Root.Engine.Config;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     ⚙️ Pure orchestration module for the cursor subsystem.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         CursorModule is a pure orchestration layer.
    ///         It does not reference Silk.NET types directly and has no knowledge
    ///         of platform-specific cursor APIs.
    ///     </para>
    ///
    ///     <para>
    ///         Responsibility is strictly limited to:
    ///     </para>
    ///
    ///     <list type="number">
    ///         <item>
    ///             Resolve module dependencies (Window, Input) during Wire phase.
    ///         </item>
    ///         <item>
    ///             Resolve the correct <see cref="ICursorBackend"/> via services during Activate.
    ///         </item>
    ///         <item>
    ///             Wrap the backend controller into a <see cref="CursorManager"/>.
    ///         </item>
    ///         <item>
    ///             Register the cursor manager in the runtime loop.
    ///         </item>
    ///         <item>
    ///             Dispose owned resources during shutdown.
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         Cursor backend switching is fully data-driven via
    ///         <see cref="EngineConfig.CursorBackend"/> without code changes.
    ///     </para>
    /// </remarks>
    internal sealed class CursorModule :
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
        private static readonly string      LogContext  = "CursorModule";

        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        // ═══ Window system used for cursor binding
        private WindowModule window = null!;
        // ═══ Input system — source of IInputMouseState + IInputMouseDeltaControl
        private InputModule  input  = null!;

        // ═══ Cursor backend service factory — stored in Wire(), consumed in Activate().
        private ICursorBackendServices cursorBackendServices = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string        Name    => "Cursor";

        /// <summary>???</summary>
        public CursorFacade  Cursor  { get; private set; } = null!;

        /// <summary>???</summary>
        public CursorState   State   { get; private set; } = null!;
        /// <summary>Cursor abstraction used by gameplay and UI systems.</summary>
        public CursorManager Manager { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the cursor module with a shared engine logger.
        /// </summary>
        /// <param name="logger">Shared engine logger.</param>
        public CursorModule(
            ILogger logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "CursorModule constructed"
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
        ///     Cursor module does not perform any build-time initialization.
        ///     All required dependencies are resolved during the Wire phase,
        ///     where access to the module context is available.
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
        ///     Cursor behavior is fully defined by runtime input state
        ///     and window binding during activation.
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
        ///     Resolves required module dependencies and constructs the cursor backend resolver.
        ///
        ///     No backend devices are created in this phase. State and Manager are
        ///     constructed during Activate once the backend is available.
        ///
        ///     <see cref="IInput"/> is passed directly as the delta control provider —
        ///     no cast or fallback is required because <see cref="IInput"/> already
        ///     implements <see cref="IInputMouseDeltaResetControl"/>.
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

            // ═══ Resolve window module
            window = context.Get<WindowModule>();
            input  = context.Get<InputModule>();

            // ═══ Store backend services — resolver is created in Activate()
            //     once input.InputContext is available
            cursorBackendServices =
                services.Get<ICursorBackendServices>();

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
        ///     Ensures that required dependencies (WindowModule, InputModule)
        ///     are correctly wired before activation.
        ///     
        ///     Missing dependencies indicate a broken bootstrap sequence.
        /// </remarks>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );

            ArgumentNullException.ThrowIfNull(window,                nameof(window));
            ArgumentNullException.ThrowIfNull(cursorBackendServices, nameof(cursorBackendServices));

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
        ///     Binds the cursor system to the active mouse device provided
        ///     by the input module.
        ///     
        ///     If no mouse device is available, the cursor system is safely disabled.
        ///     No runtime loop registration is performed here.
        /// </remarks>
        public void Activate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Activate started"
            );

            // ═══ Build the resolver now that both prerequisites are ready.
            var resolver =
                cursorBackendServices.CreateResolver(
                windowInputContext: window.InputContext,
                deltaControl: input.Input,
                logger: logger
            );

            // ═══ Backend is resolved via abstraction layer (no direct cursor API dependency)
            var backend = resolver.Resolve(
                EngineConfig.CursorBackend
            );

            // ═══ CursorState — IInput serves as both IInputMouseState and IInputMouseDeltaResetControl
            State = new CursorState(
                logger:       logger,
                mouseState:   input.Input,
                windowHost:   window.Facade,
                cursorDevice: backend.Device,
                input:        input.Input
            );

            Manager = new CursorManager(
                logger,
                State
            );

            Cursor = new CursorFacade(State);

            logger.Info(
                LogCategory,
                LogContext,
                "Activate completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Cursor module does not register any runtime systems.
        ///     All cursor updates are driven indirectly through input and window systems.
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

            registry.RegisterPreUpdate(Manager);

            logger.Info(
                LogCategory,
                LogContext,
                "Runtime completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Cursor module does not own unmanaged resources directly.
        ///     Disposal is handled implicitly by the underlying window and input systems.
        /// </remarks>
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Manager               = null!;
            window                = null!;
            cursorBackendServices = null!;

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
