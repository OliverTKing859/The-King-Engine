using System;

using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Input.Backend;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Infrastructure.Input.API;

namespace TKingEngine.Infrastructure.Input
{
    /// <summary>
    ///     ⚙️ Resolves the appropriate input backend factory
    ///     for a given backend configuration.
    /// </summary>
    /// <remarks>
    ///     This resolver acts as the central registration point
    ///     for all supported input backend implementations.
    /// </remarks>
    public sealed class InputBackendResolver
        : IInputBackendResolver
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly        ILogger     logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "InputBackendResolver";

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the
        ///     <see cref="InputBackendResolver"/> class.
        /// </summary>
        /// <param name="logger">
        ///     Engine logger used for diagnostics.
        /// </param>
        public InputBackendResolver(
            ILogger logger
            )
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // BACKEND RESOLUTION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Resolves the backend factory responsible for
        ///     creating input backend implementations.
        /// </summary>
        /// <param name="settings">
        ///     Backend settings used to determine the appropriate
        ///     backend implementation.
        /// </param>
        /// <returns>
        ///     The backend factory associated with the specified
        ///     backend settings type.
        /// </returns>
        /// <exception cref="NotSupportedException">
        ///     Thrown when no backend factory has been registered
        ///     for the supplied settings type.
        /// </exception>
        public IInputBackendFactory Resolve(
            InputBackendSettings settings
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"Resolving input backend for settings type: '{settings.GetType().Name}'"
            );

            return settings switch
            {
                SilkNetInputSettings =>
                    new InputBackendFactory(
                        logger
                        ),

                // ═══ SilkNetInputSettings silkSettings when wrapped is SilkNetWindowInputContext silkContext =>
                // ═══ new SilkNetInputBackendDevice(silkContext.Native, silkSettings, logger),

                // ═══ GLFWInputSettings

                _ => ThrowUnsupportedSettings(
                    settings.GetType().Name
                )
            };
        }

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        private IInputBackendFactory ThrowUnsupportedSettings(
            string settingsName
            )
        {
            string message =
                $"No input backend registered for settings type '{settingsName.GetType().Name}'. " +
                $"Add the corresponding case to InputBackendResolver.";

            logger.Error(
                LogCategory,
                LogContext,
                message
            );

            throw new NotSupportedException($"{LogCategory}:{LogContext} {message}");
        }
    }
}
