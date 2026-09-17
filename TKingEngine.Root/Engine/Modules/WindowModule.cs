using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Window;

using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Modules.Lifecycle;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;

using TKingEngine.Infrastructure.Window.Backend;
using TKingEngine.Infrastructure.Window.Backend.Resolver;
using TKingEngine.Infrastructure.Window.Backend.Services;
using TKingEngine.Internal.Configuration;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Settings;

using TKingEngine.Modules.Window.Context;
using TKingEngine.Modules.Window.Facade;
using TKingEngine.Modules.Window.Registry;
using TKingEngine.Internal.Window;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Root.Engine.Modules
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
    internal sealed class WindowModule : IModule
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for window subsystem lifecycle diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category assigned to the window module.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifying this window module.</i></summary>
        private static readonly string      LogContext  = nameof(WindowModule);

        /// <summary>
        ///     🪟 <i>Backend settings identifying the concrete window backend implementation
        ///     to be resolved during <see cref="Wire"/>.</i>
        /// </summary>
        private readonly WindowBackendConfig backendSettings;
        private readonly WindowSettings windowSettings = new();
        /// <summary>
        ///     ⚙️ <i>Window configuration controlling window dimensions, title, and display mode.</i>
        /// </summary>
        private WindowConfig              windowConfig;

        /// <summary>
        ///     🖥️ <i>Graphics backend settings forwarded to the window backend resolver
        ///     for surface compatibility checks.</i>
        /// </summary>
        private readonly GraphicsSettings graphicsSettings;
        /// <summary>
        ///     ⚙️ <i>Graphics configuration controlling renderer options such as VSync.</i>
        /// </summary>
        private GraphicsConfig             graphicsConfig;
        private readonly ConfigurationData? engineConfiguration;
        private readonly ConfigurationData? engineSettings;
        private ConfigurationData? configuredEngineConfiguration;
        private ConfigurationData? configuredEngineSettings;

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🛠️ <i>Resolver strategy responsible for creating the configured window backend.</i></summary>
        private IWindowBackendResolver resolver = null!;
        
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string         Name => "Window";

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
        public WindowRegistry Registry { get; private set; } = null!;

        /// <summary>
        ///     ID used only by the current legacy bootstrap path until GameInstance composition exists.
        /// </summary>
        public WindowId WindowId { get; private set; }

        internal ConfigurationData ExportSettings()
        {
            if (windowSettings.Width <= 0 || windowSettings.Height <= 0)
                throw new InvalidOperationException(
                    "Window settings must have positive width and height before saving.");

            return new ConfigurationData(
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["Window"] = new Dictionary<string, object?>(StringComparer.Ordinal)
                    {
                        ["Title"] = windowSettings.Title,
                        ["Width"] = windowSettings.Width,
                        ["Height"] = windowSettings.Height,
                        ["Resizable"] = windowSettings.Resizable,
                        ["Mode"] = Registry is null
                            ? windowSettings.Mode.ToString()
                            : Registry.Get(WindowId).Window.Mode.ToString()
                    }
                });
        }

        internal bool ReloadSettings(ConfigurationData data)
        {
            ArgumentNullException.ThrowIfNull(data);

            var candidate = new WindowSettings();

            data.TryGet("Window", "Title", out string title);
            data.TryGet("Window", "Width", out int width);
            data.TryGet("Window", "Height", out int height);
            data.TryGet("Window", "Resizable", out bool resizable);
            data.TryGet("Window", "Mode", out string modeName);

            if (!string.IsNullOrWhiteSpace(title)) candidate.Title = title;
            if (width > 0) candidate.Width = width;
            if (height > 0) candidate.Height = height;
            candidate.Resizable = resizable;
            if (!string.IsNullOrWhiteSpace(modeName))
            {
                if (!Enum.TryParse(modeName, true, out WindowMode mode))
                    throw new InvalidOperationException($"Unsupported window mode '{modeName}'.");
                candidate.Mode = mode;
            }

            if (candidate.Width <= 0 || candidate.Height <= 0)
                throw new InvalidOperationException(
                    "Window settings require positive dimensions.");

            if (candidate.Title == windowSettings.Title
                && candidate.Width == windowSettings.Width
                && candidate.Height == windowSettings.Height
                && candidate.Resizable == windowSettings.Resizable
                && candidate.Mode == windowSettings.Mode)
                return false;

            var currentWindow = Registry.Get(WindowId).Window;
            if (currentWindow is IWindowSettingsApplier applier)
                applier.Apply(candidate);

            windowSettings.Title = candidate.Title;
            windowSettings.Width = candidate.Width;
            windowSettings.Height = candidate.Height;
            windowSettings.Resizable = candidate.Resizable;
            windowSettings.Mode = candidate.Mode;
            windowConfig = windowConfig with
            {
                Title = candidate.Title,
                Width = candidate.Width,
                Height = candidate.Height,
                Resizable = candidate.Resizable,
                Mode = candidate.Mode
            };

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="WindowModule"/> class
        ///     with the primary engine logging service.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared logging instance used for window subsystem diagnostics.</i></param>
        public WindowModule(
            ILogger          logger,
            WindowBackendConfig windowSettings,
            WindowConfig     windowConfig,
            GraphicsSettings graphicsSettings,
            GraphicsConfig   graphicsConfig,
            ConfigurationData? engineConfiguration = null,
            ConfigurationData? engineSettings = null)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(windowSettings);
            ArgumentNullException.ThrowIfNull(windowConfig);
            ArgumentNullException.ThrowIfNull(graphicsSettings);
            ArgumentNullException.ThrowIfNull(graphicsConfig);

            this.logger           = logger;
            this.backendSettings  = windowSettings;
            this.windowConfig     = windowConfig;
            this.graphicsSettings = graphicsSettings;
            this.graphicsConfig   = graphicsConfig;
            this.engineConfiguration = engineConfiguration;
            this.engineSettings = engineSettings;

            logger.Debug(
                LogCategory,
                LogContext,
                "WindowModule constructed"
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
        ///     🏗️ Intentionally skipped because the window subsystem requires no
        ///     early buffer allocations or pre-initialization.
        /// </remarks>
        public void Build()
        {
            logger.Debug(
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
        public void Config()
        {
            configuredEngineConfiguration = engineConfiguration;
            configuredEngineSettings = engineSettings;

            if (configuredEngineSettings is not null)
            {
                configuredEngineSettings.TryGet("Window", "Title", out string title);
                configuredEngineSettings.TryGet("Window", "Width", out int width);
                configuredEngineSettings.TryGet("Window", "Height", out int height);
                configuredEngineSettings.TryGet("Window", "Resizable", out bool resizable);
                configuredEngineSettings.TryGet("Window", "Mode", out string modeName);

                if (!string.IsNullOrWhiteSpace(title)) windowSettings.Title = title;
                if (width > 0) windowSettings.Width = width;
                if (height > 0) windowSettings.Height = height;
                windowSettings.Resizable = resizable;
                if (!string.IsNullOrWhiteSpace(modeName))
                {
                    if (!Enum.TryParse(modeName, true, out WindowMode mode))
                        throw new InvalidOperationException($"Unsupported window mode '{modeName}'.");
                    windowSettings.Mode = mode;
                }

                windowConfig = windowConfig with
                {
                    Title = windowSettings.Title,
                    Width = windowSettings.Width,
                    Height = windowSettings.Height,
                    Resizable = windowSettings.Resizable,
                    Mode = windowSettings.Mode
                };

                if (configuredEngineSettings.TryGet("Graphics", "VSync", out bool vsync))
                    graphicsConfig = graphicsConfig with { VSync = vsync };
            }

            logger.Debug(
                LogCategory,
                LogContext,
                "Window configuration accepted"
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

            var backendServices = services.Get<IWindowBackendServices>();

            resolver = backendServices.CreateResolver(
                windowConfig,
                graphicsConfig,
                graphicsSettings,
                logger
            );

            Registry = new WindowRegistry(id => resolver.Resolve(id, backendSettings, windowConfig));
            WindowId = Registry.Create().Id;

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
        ///     🔍 Verifies that the window backend has been successfully resolved
        ///     and assigned during the <see cref="Wire"/> phase.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        ///     Thrown if <see cref="Backend"/> has not been initialized during
        ///     <see cref="Wire"/>.
        /// </exception>
        public void Validate()
        {
            logger.Info(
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
            logger.Debug(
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
            logger.Debug(
                LogCategory,
                LogContext,
                "Runtime skipped"
            );
        }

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
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Registry?.Dispose();
            Registry = null!;

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
