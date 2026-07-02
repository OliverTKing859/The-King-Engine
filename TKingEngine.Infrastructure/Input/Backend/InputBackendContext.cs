using System;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.WindowInputContext;

namespace TKingEngine.Infrastructure.Input.Backend
{
    /// <summary>
    ///     ⚙️ Deferred construction context for initializing an input backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Captures all required dependencies for input backend creation
    ///         during the engine Activate phase.
    ///     </para>
    ///
    ///     <para>
    ///         The window input context is provided via a deferred delegate
    ///         because it is not valid until the window system has completed loading.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c>
    ///     </para>
    /// </remarks>
    public sealed class InputBackendContext
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>🪟 Deferred native window input context provider.</summary>
        public Func<IWindowInputContext> WindowInputContextProvider { get; }

        /// <summary>📦 Device configuration controlling enabled hardware types.</summary>
        public InputDeviceConfig DeviceConfig { get; }

        /// <summary>🧠 Shared engine logger for diagnostics.</summary>
        public ILogger Logger { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of <see cref="InputBackendContext"/>.
        /// </summary>
        public InputBackendContext(
            Func<IWindowInputContext> windowInputContextProvider,
            InputDeviceConfig         deviceConfig,
            ILogger                   logger
            )
        {
            WindowInputContextProvider = windowInputContextProvider;
            DeviceConfig               = deviceConfig;
            Logger                     = logger;
        }
    }
}
