using System;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Window.Backend.Context;

using TKingEngine.Internal.Window.Backend.Settings;
using TKingEngine.Infrastructure.Window.Integration.SilkNet.Settings;

namespace TKingEngine.Infrastructure.Window.Backend.Resolver
{
    /// <summary>Selects the configured technical Window provider.</summary>
    internal sealed class WindowBackendResolver : IWindowBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Backend;
        private static readonly string      LogContext  = nameof(WindowBackendResolver);

        private readonly WindowBackendContext _context;
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowBackendResolver(
            ILogger              logger,
            WindowBackendContext context
            )
        {
            this._logger  = logger  ?? throw new ArgumentNullException(nameof(logger));
            this._context = context ?? throw new ArgumentNullException(nameof(context));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLUTION
        // ════════════════════════════════════════════════════════════════════════════════
        public IWindowBackend Resolve(WindowBackendSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            _logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving window backend for settings type: '{settings.GetType().Name}'"
            );

            IWindowBackend backend = settings switch
            {
                SilkNetWindowSettings =>
                    new Integration.SilkNet.SilkNetWindowBackend(_context.Creation),
                _ => ThrowUnsupportedSettings(settings.GetType().Name)
            };

            _logger.Info(
                LogCategory,
                LogContext,
                $"Window backend resolved: '{backend.GetType().Name}'");

            return backend;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOLUTION ERROR HANDLING
        // ════════════════════════════════════════════════════════════════════════════════
        private IWindowBackend ThrowUnsupportedSettings(string settingsName)
        {
            string message =
                $"No window backend registered for settings type '{settingsName}'. " +
                $"Add the corresponding case to {nameof(WindowBackendResolver)}.";

            _logger.Error(
                LogCategory,
                LogContext,
                message
            );

            throw new NotSupportedException($"{LogCategory}:{LogContext} {message}");
        }
    }
}
