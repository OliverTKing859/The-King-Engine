using System;

using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Input.Backend;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Input;

using TKingEngine.Infrastructure.Input.API.SilkNet;
using TKingEngine.Infrastructure.Windowing.SilkNet;

namespace TKingEngine.Infrastructure.Input.API
{
    /// <summary>
    ///     ⚙️ Creates input backend implementations for the
    ///     configured input system and window context.
    /// </summary>
    /// <remarks>
    ///     The factory validates backend and window compatibility
    ///     before constructing the corresponding backend device provider.
    /// </remarks>
    public sealed class InputBackendFactory
        : IInputBackendFactory
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly        ILogger     logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext = "InputBackendFactory";

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the
        ///     <see cref="InputBackendFactory"/> class.
        /// </summary>
        /// <param name="logger">
        ///     Engine logger used for diagnostics and backend creation.
        /// </param>
        public InputBackendFactory(
            ILogger logger
        )
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // BACKEND CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates an input backend device provider for the
        ///     specified backend configuration and window context.
        /// </summary>
        /// <param name="settings">
        ///     Input backend configuration.
        /// </param>
        /// <param name="context">
        ///     Window input context used by the backend.
        /// </param>
        /// <returns>
        ///     A backend device provider capable of creating
        ///     engine input devices.
        /// </returns>
        /// <exception cref="NotSupportedException">
        ///     Thrown when the backend settings and window context
        ///     combination is not supported.
        /// </exception>
        public IInputBackendDevice Create(
            InputBackendSettings settings,
            IWindowInputContext  context
            )
        {
            return settings switch
            {
                SilkNetInputSettings silkSettings
                    when context is SilkNetWindowInputContext silkContext
                        => new SilkNetInputBackendDevice(
                            silkContext.Native,
                            silkSettings,
                            logger
                        ), 

                _ => throw CreateUnsupportedBackendException(
                    settings,
                    context
                )
            };
        }

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        private Exception CreateUnsupportedBackendException(
            InputBackendSettings settings,
            IWindowInputContext context)
        {
            logger.Error(
                LogCategory,
                LogContext,
                "Unsupported backend/context combination detected. " +
                $"Backend='{settings.GetType().Name}', Context='{context.GetType().Name}'."
            );

            return new NotSupportedException(
                $"Unsupported backend/context combination: {settings.GetType().Name} / {context.GetType().Name}"
            );
        }
    }
}
