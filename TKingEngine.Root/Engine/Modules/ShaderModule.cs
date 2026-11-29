using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Modules.Shader.Facade;
using TKingEngine.Modules.Shader.Loader;
using TKingEngine.Modules.Shader.Manager;
using TKingEngine.Modules.Shader.Registry;
using TKingEngine.Modules.Shader.Stage;
using TKingEngine.Infrastructure.Graphics.ShaderCompiler;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Owns the current shader-domain entry points used by the engine.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The module currently exposes shader binaries through the existing graphics runtime path.
    ///         This coupling is transitional and will be separated in a later migration phase.
    ///     </para>
    ///
    ///     <para>
    ///     </para>
    ///
    ///     <para>
    ///         The lifecycle proceeds through the module phases:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Build"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Config"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Wire"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Validate"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Activate"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Runtime"/></term>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes and interfaces:</i>
    ///         <seealso cref=""/>
    ///     </para>
    /// </remarks>
    internal sealed class ShaderModule : IModule
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for assets subsystem lifecycle diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        /// <summary>📦 <i>Logging category assigned to the input module.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifying this assets module.</i></summary>
        private static readonly string      LogContext  = nameof(ShaderModule);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "Shader";

        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public IShaderManager Manager { get; private set; } = null!;
        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public IShaderRegistry Registry { get; private set; } = null!;
        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public IShaderLoader Loader { get; private set; } = null!;
        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public ShaderFacade Facade { get; private set; } = null!;

        /// <summary>
        /// </summary>
        /// <remarks>
        /// </remarks>
        public ShaderFacade Shader => Facade;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        public ShaderModule(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this._logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🏗️ Constructs the platform-agnostic shader processing stack.
        ///
        ///     <para>
        ///     </para>
        ///
        ///     <para>
        ///     </para>
        /// </remarks>
        public void Build()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Build started"
            );

            Manager  = new ShaderManager();
            Registry = new ShaderRegistry(Manager);
            Facade   = new ShaderFacade();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        public void Config()
        {
            _logger.Debug(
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
        ///     <para>
        ///     </para>
        /// </remarks>
        /// <param name="context">🧩 <i></i></param>
        /// <param name="services">🧷 <i>Shared service container used to resolve the assets backend service factory.</i></param>
        public void Wire(
            IModuleContext context,
            IServiceContext services
            )
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(services);

            _logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            AssetsModule assetsModule = context.Get<AssetsModule>();
            
            Loader = new ShaderLoader(
                _logger,
                assetsModule.Loader,
                Registry,
                new ShaderStageResolver(),
                new ShadercShaderCompiler()
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        /// </exception>
        public void Validate()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Validate shader module"
            );

            if (Manager is null)
                throw new InvalidOperationException(
                    "Shader manager is not initialized."
            );

            if (Registry is null)
                throw new InvalidOperationException(
                    "Shader registry is not initialized."
            );

            if (Loader is null)
                throw new InvalidOperationException(
                    "Shader loader is not initialized."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// </remarks>
        public void Activate()
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Activate skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///     </para>
        /// </remarks>
        /// <param name="registry">📚 <i>Central runtime registry provided by the engine orchestrator.</i></param>
        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            _logger.Debug(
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
        /// </remarks>
        public void Shutdown()
        {
            // Shaders do not own independent runtime activity.
        }

        public void Dispose()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Registry?.Clear();
            Manager?.Dispose();

            Manager  = null!;
            Registry = null!;
            Loader   = null!;

            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
