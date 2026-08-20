using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor;
using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Window;

using TKingEngine.Composition.Context.Modules;
using TKingEngine.Composition.Context.Services;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;

using TKingEngine.Internal.Composition.Module;
using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Internal.Cursor.Device;
using TKingEngine.Internal.Window;

using TKingEngine.Modules.Cursor.Device;
using TKingEngine.Modules.Cursor.Facade;
using TKingEngine.Modules.Cursor.Manager;
using TKingEngine.Modules.Cursor.State;

using TKingEngine.Root.Engine.Config;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     🖱️ Pure orchestration module responsible for managing the <b>cursor subsystem lifecycle</b>,
    ///     backend resolution, mode states, and visibility context updates.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <b>CursorModule</b> acts as a high-level orchestration layer over OS and window cursor controls.
    ///         It abstracts platform-specific APIs and avoids direct references to underlying windowing frameworks (e.g. Silk.NET).
    ///     </para>
    ///
    ///     <para>
    ///         The primary responsibilities of this module include:
    ///         <list type="number">
    ///             <item>
    ///                 <term>Dependency Resolution</term>
    ///                 <description>🛠️ <i>Resolves prerequisite modules (<see cref="WindowModule"/>, <see cref="InputModule"/>) during <see cref="Wire"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Backend Activation</term>
    ///                 <description>🚀 <i>Resolves the concrete <see cref="ICursorBackend"/> via backend services during <see cref="Activate"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Manager Instantiation</term>
    ///                 <description>🧠 <i>Wraps cursor state and native device controls into a unified <see cref="CursorManager"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Runtime Execution</term>
    ///                 <description>🔁 <i>Hooks cursor mode/visibility update checks into the engine pre-update phase via <see cref="Runtime"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Resource Cleanup</term>
    ///                 <description>🧹 <i>Clears subsystem references safely upon shutdown via <see cref="Dispose"/>.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Cursor backend selection is fully data-driven via <see cref="EngineConfig.CursorSettings"/>,
    ///         allowing runtime or configuration switching without code modifications.
    ///     </para>
    ///
    ///     <para>
    ///         ⚙️ <i>Related classes:</i>
    ///         <seealso cref="CursorManager"/>
    ///         <seealso cref="CursorState"/>
    ///         <seealso cref="CursorFacade"/>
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
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "CursorModule";

        /// <summary>🏭 <i>Cursor backend service factory resolved in Wire phase and consumed in Activate phase.</i></summary>
        private ICursorBackendServices cursorBackendServices = null!;

        /// <summary>🪟 <i></i></summary>
        private IWindowContext windowContext = null!;

        /// <summary>🪟 <i></i></summary>
        private IWindow window = null!;

        /// <summary>🎮 <i>Wired dependency providing mouse state and delta reset controls.</i></summary>
        private IInput  input  = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string        Name    => "Cursor";

        /// <summary>🧩 Internal cursor device lifecycle manager.</summary>
        public CursorDeviceManager DeviceManager { get; private set; } = null!;
        /// <summary>🎯 Safe facade exposing high-level cursor manipulation (modes, position, visibility) to gameplay code.</summary>
        public CursorFacade        Facade        { get; private set; } = null!;
        /// <summary>💾 Central cursor state holding active modes, positional offsets, and hardware capabilities.</summary>
        public ICursorState        State         { get; private set; } = null!;
        /// <summary>🧠 Subsystem manager driving per-frame cursor processing and hardware synchronization.</summary>
        public ICursorManager      Manager       { get; private set; } = null!;
        /// <summary>💾 Central cursor state holding active modes, positional offsets, and hardware capabilities.</summary>
        public ICursorDevice       Device { get; private set; } = null!;

        /// <summary>
        ///     🛡️ Public API facade — the single finalized <see cref="IInput"/> surface exposed to all other engine modules.
        /// </summary>
        /// <remarks>
        ///     Internally implements delta mouse controls. Other modules consume input solely through this interface.
        /// </remarks>
        public ICursor Cursor { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="CursorModule"/> class.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared engine logger used for cursor lifecycle tracking.</i></param>
        public CursorModule(ILogger logger)
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "CursorModule constructed"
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
        ///     Intentionally skipped. All module dependencies are resolved during the <see cref="Wire"/> phase.
        /// </remarks>
        public void Build()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Build started"
            );

            // ═══ Create internal device manager.
            //     No concrete hardware device exists yet.
            DeviceManager = new CursorDeviceManager(logger, Device);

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
        ///     Intentionally skipped. Cursor behavior is dynamically driven by runtime input states
        ///     and window context attachments during activation.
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
        ///     Resolves required <see cref="WindowModule"/> and <see cref="InputModule"/> dependencies,
        ///     alongside the <see cref="ICursorBackendServices"/> factory. No native devices or state instances are created yet.
        /// </remarks>
        /// <param name="context">🧩 <i>Shared module context used to resolve dependent modules.</i></param>
        /// <param name="services">🧷 <i>Shared service container used to resolve backend services.</i></param>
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

            // ═══ Wired Modules
            var inputModule = context.Get<InputModule>();
            input = inputModule.Input;

            var windowModule = context.Get<WindowModule>();

            windowContext = windowModule.Context;
            window        = windowModule.Window;

            // ═══ CursorState — IInput serves as both IInputMouseState and IInputMouseDeltaResetControl
            State = new CursorState(
                logger,
                input,
                windowContext,
                window,
                DeviceManager,
                input
            );

            Manager = new CursorManager(State, DeviceManager);

            Facade = new CursorFacade(State);

            Cursor = Facade;

            // ═══ Store backend services — resolver is created in Activate()
            //     once input.InputContext is available
            cursorBackendServices = services.Get<ICursorBackendServices>();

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
        ///     Verifies that <see cref="WindowModule"/> and <see cref="ICursorBackendServices"/> were successfully resolved.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Thrown if any mandatory structural dependency is missing.</exception>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );

            ArgumentNullException.ThrowIfNull(input,                 nameof(input));
            ArgumentNullException.ThrowIfNull(cursorBackendServices, nameof(cursorBackendServices));
            ArgumentNullException.ThrowIfNull(DeviceManager,         nameof(DeviceManager));
            ArgumentNullException.ThrowIfNull(State,                 nameof(State));
            ArgumentNullException.ThrowIfNull(Manager,               nameof(Manager));
            ArgumentNullException.ThrowIfNull(Facade,                nameof(Facade));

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
        ///     Creates the backend resolver using window and input contexts, resolves the configured <see cref="ICursorBackend"/>,
        ///     and initializes <see cref="State"/>, <see cref="Manager"/>, and <see cref="Cursor"/>.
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
                windowContext,
                input,
                logger
            );

            // ═══ Backend is resolved via abstraction layer (no direct cursor API dependency)
            var backend = resolver.Resolve(EngineConfig.CursorSettings);

            // ═══ Supply the concrete hardware device to the device manager.
            //     CursorState remains completely unaware of the backend.
            DeviceManager.AttachDevice(backend.GetDevice());

            logger.Info(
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
        ///     Registers <see cref="Manager"/> to execute during the pre-update frame phase to apply pending mode or lock changes.
        /// </remarks>
        /// <param name="registry">📚 <i>Central runtime registry provided by the engine orchestrator.</i></param>
        public void Runtime(IRuntimeRegistry registry)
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

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Clears internal manager and service references. Hardware resource cleanup is handled
        ///     transitively by the parent window/input backend systems.
        /// </remarks>
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Manager.Dispose();

            Facade        = null!;
            State         = null!;
            Manager       = null!;
            Cursor        = null!;
            DeviceManager = null!;

            windowContext = null!;
            input         = null!;

            cursorBackendServices = null!;

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
