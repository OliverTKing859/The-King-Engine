using System;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Input.API.SilkNet;
using TKingEngine.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Input.Backend.Context;

using TKingEngine.Internal.Input.Backend;
using TKingEngine.Internal.Input.Backend.Settings;

namespace TKingEngine.Infrastructure.Input.Backend.Resolver
{
    /// <summary>
    ///     🛠️ Concrete resolver responsible for selecting and creating the input backend
    ///     implementation matching the provided input settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 Acts as the infrastructure composition boundary between abstract input
    ///         backend settings and their concrete hardware API implementations.
    ///     </para>
    ///
    ///     <para>
    ///         The resolver selects the backend implementation by matching the runtime type
    ///         of the supplied <see cref="InputSettings"/> instance.
    ///         Currently supported settings resolve to:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="SilkNetInputSettings"/></term>
    ///                 <description>🖥️ <i>Creates a <see cref="SilkNetInputBackend"/> instance.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         💥 An unsupported settings type results in a <see cref="NotSupportedException"/>
    ///         because no corresponding input backend implementation is registered.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IInputBackendResolver"/>
    ///         <seealso cref="InputBackendContext"/>
    ///         <seealso cref="IInputBackend"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputBackendResolver : IInputBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Central diagnostic logger instance.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category assigned to input backend resolution diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Backend;
        /// <summary>🧭 <i>Logging context identifier used for input backend resolution diagnostics.</i></summary>
        private static readonly string      LogContext  = "InputBackendResolver";

        /// <summary>📒 <i>Deferred construction context required to create input backend instances.</i></summary>
        private readonly InputBackendContext context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputBackendResolver"/> class
        ///     with the required backend construction context and diagnostic logger.
        /// </summary>
        /// <param name="context">📒 <i>Deferred context providing the dependencies required for backend construction.</i></param>
        /// <param name="logger">🖨️ <i>Shared logger used for backend resolution diagnostics.</i></param>
        public InputBackendResolver(
            InputBackendContext context,
            ILogger             logger
            )
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(logger);

            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLVER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🛠️ Selects the concrete input backend by matching the runtime type of the
        ///     supplied <paramref name="settings"/> and creates the corresponding backend instance.
        /// </remarks>
        /// <param name="settings">📦 <i>Input backend settings identifying the required backend implementation.</i></param>
        /// <returns>🛠️ <i>Fully initialized concrete <see cref="IInputBackend"/> instance.</i></returns>
        /// <exception cref="ArgumentNullException">💥 <i>Thrown when <paramref name="settings"/> is <see langword="null"/>.</i></exception>
        /// <exception cref="NotSupportedException">💥 <i>Thrown when no backend implementation is registered for the provided settings type.</i></exception>
        public IInputBackend Resolve(InputSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving input backend for settings type: '{settings.GetType().Name}'"
            );

            IInputBackend backend = settings switch
            {
                SilkNetInputSettings =>
                    new SilkNetInputBackend(context),

                // SDLInputSettings =>
                //     new SDLInputBackend(context),

                _ => ThrowUnsupportedSettings(settings.GetType().Name)
            };

            logger.Info(
                LogCategory,
                LogContext,
                $"Input backend resolved: '{backend.GetType().Name}'"
            );

            return backend;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     💥 Creates and throws a <see cref="NotSupportedException"/> for an input settings type
        ///     without a corresponding registered backend implementation.
        /// </summary>
        /// <param name="settingsName">📄 <i>Name of the unsupported input settings type.</i></param>
        /// <returns>Never returns because the method always throws a <see cref="NotSupportedException"/>.</returns>
        /// <exception cref="NotSupportedException">💥 <i>Always thrown because no backend is registered for the specified settings type.</i></exception>
        private IInputBackend ThrowUnsupportedSettings(string settingsName)
        {
            string message =
                $"No input backend registered for settings type '{settingsName}'. " +
                $"Add the corresponding case to InputBackendResolver.";

            logger.Error(
                LogCategory,
                LogContext,
                message
            );

            throw new NotSupportedException(
                $"{LogCategory}:{LogContext} {message}"
            );
        }
    }
}
