using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Cursor.API.SilkNet;
using TKingEngine.Infrastructure.Cursor.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Cursor.Backend.Context;

using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Internal.Cursor.Device;
using TKingEngine.Internal.Cursor.Settings;

namespace TKingEngine.Infrastructure.Cursor.Backend.Resolver
{
    /// <summary>
    ///     🛠️ Concrete resolver responsible for mapping cursor settings to platform backend implementations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as a direct composition boundary between engine configuration and 
    ///         low-level graphics/windowing cursor backends.
    ///     </para>
    ///     <para>
    ///         Utilizes an internal <see cref="CursorBackendContext"/> to inject required deferred 
    ///         dependencies directly into newly created backend instances.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="ICursorBackendResolver"/>
    ///         <seealso cref="CursorBackendContext"/>
    ///         <seealso cref="CursorSettings"/>
    ///     </para>
    /// </remarks>
    internal sealed class CursorBackendResolver : ICursorBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "CursorBackendResolver";

        /// <summary>📦 <i>Deferred backend construction context.</i></summary>
        private readonly CursorBackendContext context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="CursorBackendResolver"/> class.
        /// </summary>
        /// <param name="context">📦 <i>Deferred construction context providing backend dependencies.</i></param>
        /// <param name="logger">🖨️ <i>Shared engine logger for diagnostic output.</i></param>
        public CursorBackendResolver(
            CursorBackendContext context,
            ILogger              logger
            )
        {
            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLVER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ICursorBackend Resolve(CursorSettings settings)
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving cursor backend for settings type: '{settings.GetType().Name}'"
            );

            ICursorBackend backend = settings switch
            {
                SilkNetCursorSettings =>
                    new SilkNetCursorBackend(
                        context,
                        context.Logger
                    ),

                // GlfwCursorSettings =>
                //     new GlfwCursorBackend(...),

                _ => ThrowUnsupportedSettings(settings.GetType().Name)
            };

            logger.Info(
                LogCategory,
                LogContext,
                $"Cursor backend resolved: '{backend.GetType().Name}'"
            );

            return backend;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>💥 Throws an exception when encountering an unsupported settings type.</summary>
        private ICursorBackend ThrowUnsupportedSettings(string settingsName)
        {
            string message =
                $"No backend registered for settings type '{settingsName}'. " +
                $"Add the corresponding case to CursorBackendResolver.";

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
