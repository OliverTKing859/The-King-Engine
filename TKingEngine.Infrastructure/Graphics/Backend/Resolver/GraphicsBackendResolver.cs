using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Graphics.Backend;
using TKingEngine.Infrastructure.Graphics.Backend.Context;
using TKingEngine.Infrastructure.Graphics.Backend.Resolver;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.Settings;
using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Infrastructure.Graphics.Backend.Resolver
{
    /// <summary>
    ///     🛠️ Concrete resolver responsible for selecting and creating the graphics backend
    ///     implementation matching the provided graphics settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 Acts as the infrastructure composition boundary between abstract graphics
    ///         backend settings and their concrete API implementations.
    ///     </para>
    ///
    ///     <para>
    ///         The resolver selects the backend implementation by matching the runtime type
    ///         of the supplied <see cref="GraphicsSettings"/> instance.
    ///         Currently supported settings resolve to:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="VulkanSettings"/></term>
    ///                 <description>🖥️ <i>Creates a <see cref="VulkanBackend"/> instance.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         💥 An unsupported settings type results in a <see cref="NotSupportedException"/>
    ///         because no corresponding graphics backend implementation is registered.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IGraphicsBackendResolver"/>
    ///         <seealso cref="GraphicsBackendContext"/>
    ///         <seealso cref="IGraphicsBackend"/>
    ///     </para>
    /// </remarks>
    internal sealed class GraphicsBackendResolver : IGraphicsBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ Shared engine logger used for graphics infrastructure diagnostics.</summary>
        private readonly        ILogger     _logger;
        /// <summary>📦 <i>Logging category assigned to graphics backend resolution diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Backend;
        /// <summary>🧭 <i>Logging context identifier used for graphics backend resolution diagnostics.</i></summary>
        private static readonly string      LogContext  = nameof(GraphicsBackendResolver);

        /// <summary>📒 <i>Deferred construction context required to create graphics backend instances.</i></summary>
        private readonly GraphicsBackendContext _context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GraphicsBackendResolver"/> class
        ///     with the required backend construction context and diagnostic logger.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared logger used for backend resolution diagnostics.</i></param>
        /// <param name="context">📒 <i>Deferred context providing the dependencies required for backend construction.</i></param>
        public GraphicsBackendResolver(
            ILogger                logger,
            GraphicsBackendContext context
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(context);

            this._logger  = logger;
            this._context = context;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLUTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🛠️ Selects the concrete graphics backend by matching the runtime type of the
        ///     supplied <paramref name="settings"/> and creates the corresponding backend instance.
        /// </remarks>
        /// <param name="settings">📦 <i>Graphics backend settings identifying the required backend implementation.</i></param>
        /// <returns>🛠️ <i>Fully initialized concrete <see cref="IGraphicsBackend"/> instance.</i></returns>
        /// <exception cref="ArgumentNullException">💥 <i>Thrown when <paramref name="settings"/> is <see langword="null"/>.</i></exception>
        /// <exception cref="NotSupportedException">💥 <i>Thrown when no backend implementation is registered for the provided settings type.</i></exception>
        public IGraphicsBackend Resolve(GraphicsSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            _logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving graphics backend for settings type: '{settings.GetType().Name}'"
            );

            IGraphicsBackend backend = settings switch
            {
                VulkanSettings vulkan =>
                    new VulkanBackend(
                        _context.Surface,
                        _context.Config,
                        vulkan,
                        _logger
                    ),

                _ => ThrowUnsupportedSettings(settings.GetType().Name)
            };

            _logger.Info(
                LogCategory,
                LogContext,
                $"Graphics backend resolved: '{backend.GetType().Name}'"
            );

            return backend;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     💥 Creates and throws a <see cref="NotSupportedException"/> for a graphics settings type
        ///     without a corresponding registered backend implementation.
        /// </summary>
        /// <param name="settingsName">📄 <i>Name of the unsupported graphics settings type.</i></param>
        /// <returns>Never returns because the method always throws a <see cref="NotSupportedException"/>.</returns>
        /// <exception cref="NotSupportedException">💥 <i>Always thrown because no backend is registered for the specified settings type.</i></exception>
        private IGraphicsBackend ThrowUnsupportedSettings(string settingsName)
        {
            string message =
                $"No graphics backend registered for settings type '{settingsName}'. " +
                $"Add the corresponding case to {nameof(GraphicsBackendResolver)}.";

            _logger.Error(
                LogCategory,
                LogContext,
                message
            );

            throw new NotSupportedException($"{LogCategory}:{LogContext} {message}");
        }
    }
}
