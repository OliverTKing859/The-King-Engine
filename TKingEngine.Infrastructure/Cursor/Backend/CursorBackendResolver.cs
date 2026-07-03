using System;

using TKingEngine.Abstractions.Infrastructure.Cursor.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Infrastructure.Cursor.API.SilkNet;

namespace TKingEngine.Infrastructure.Cursor.Backend
{
    /// <summary>
    ///     ⚙️ Resolves a concrete cursor backend from abstract cursor settings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="CursorBackendResolver"/> is the single intentional seam
    ///         between <c>TKingEngine.Root</c> and <c>TKingEngine.Infrastructure</c>.
    ///     </para>
    ///
    ///     <para>
    ///         It maps <see cref="CursorBackendSettings"/> directly to a concrete
    ///         <see cref="ICursorBackend"/> — no factory layer in between.
    ///     </para>
    ///
    ///     <para>
    ///         All construction-time dependencies are provided via
    ///         <see cref="CursorBackendContext"/> and resolved lazily during the Activate phase.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (composition seam boundary).
    ///     </para>
    /// </remarks>
    public sealed class CursorBackendResolver :
        ICursorBackendResolver
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly        ILogger     logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "CursorBackendResolver";

        // ═══ ⚙️ Deferred backend construction context
        private readonly CursorBackendContext context;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of <see cref="CursorBackendResolver"/>.
        /// </summary>
        /// <param name="context">
        ///     Deferred backend construction context (input context, logger).
        /// </param>
        /// <param name="logger">Shared engine logger.</param>
        public CursorBackendResolver(
            CursorBackendContext context,
            ILogger              logger
            )
        {
            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════
        // BACKEND RESOLVER
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ICursorBackend Resolve(
            CursorBackendSettings settings
            )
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

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        /// <summary>❌ Throws an exception for unsupported backend settings types.</summary>
        private ICursorBackend ThrowUnsupportedSettings(
            string settingsName
            )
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
