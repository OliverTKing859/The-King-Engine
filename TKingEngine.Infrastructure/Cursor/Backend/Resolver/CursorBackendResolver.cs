using System;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Cursor.Backend.Context;
using TKingEngine.Infrastructure.Cursor.Integration.SilkNet;
using TKingEngine.Infrastructure.Cursor.Integration.SilkNet.Settings;
using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Internal.Cursor.Settings;

namespace TKingEngine.Infrastructure.Cursor.Backend.Resolver
{
    /// <summary>
    ///     🛠️ Resolves cursor settings into their corresponding concrete cursor backend implementations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 Implements <see cref="ICursorBackendResolver"/> as the composition boundary
    ///         between abstract cursor settings and their concrete backend implementations.
    ///     </para>
    ///
    ///     <para>
    ///         Backend instances are constructed with the shared <see cref="CursorBackendContext"/>
    ///         and logger required by the resolved implementation.
    ///     </para>
    ///
    ///     <para>
    ///         Currently supported backend settings include:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="SilkNetCursorSettings"/></term>
    ///                 <description>🛠️ <i>Resolves to <see cref="SilkNetCursorBackend"/>.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Unsupported settings types are rejected with a
    ///         <see cref="NotSupportedException"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="ICursorBackendResolver"/>
    ///         <seealso cref="CursorBackendContext"/>
    ///         <seealso cref="CursorSettings"/>
    ///         <seealso cref="SilkNetCursorSettings"/>
    ///         <seealso cref="SilkNetCursorBackend"/>
    ///     </para>
    /// </remarks>
    internal sealed class CursorBackendResolver : ICursorBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger used for backend resolution diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        /// <summary>📦 <i>Logging category assigned to cursor backend resolution.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        /// <summary>🧭 <i>Logging context identifying the cursor backend resolver.</i></summary>
        private static readonly string      LogContext  = nameof(CursorBackendResolver);

        /// <summary>📦 <i>Context containing the dependencies required for backend construction.</i></summary>
        private readonly CursorBackendContext _context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="CursorBackendResolver"/> class.
        /// </summary>
        /// <param name="context">📦 <i>Context providing the dependencies required for backend construction.</i></param>
        /// <param name="logger">🖨️ <i>Shared engine logger used for resolution diagnostics.</i></param>
        public CursorBackendResolver(
            CursorBackendContext context,
            ILogger              logger
            )
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(logger);

            this._context = context;
            this._logger  = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLVER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ICursorBackend Resolve(CursorSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            _logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving cursor backend for settings type: '{settings.GetType().Name}'"
            );

            ICursorBackend backend = settings switch
            {
                SilkNetCursorSettings =>
                    new SilkNetCursorBackend(
                        _context,
                        _logger
                    ),

                // GlfwCursorSettings =>
                //     new GlfwCursorBackend(...),

                _ => ThrowUnsupportedSettings(settings.GetType().Name)
            };

            _logger.Info(
                LogCategory,
                LogContext,
                $"Cursor backend resolved: '{backend.GetType().Name}'"
            );

            return backend;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     💥 Throws a <see cref="NotSupportedException"/> for an unregistered cursor settings type.
        /// </summary>
        /// <param name="settingsName">📄 <i>Name of the unsupported cursor settings type.</i></param>
        /// <returns>
        ///     💥 <i>Never returns; always throws a <see cref="NotSupportedException"/>.</i>
        /// </returns>
        /// <exception cref="NotSupportedException">
        ///     💥 <i>Thrown when no cursor backend is registered for the specified settings type.</i>
        /// </exception>
        private ICursorBackend ThrowUnsupportedSettings(string settingsName)
        {
            string message =
                $"No backend registered for settings type '{settingsName}'. " +
                $"Add the corresponding case to CursorBackendResolver.";

            _logger.Error(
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
