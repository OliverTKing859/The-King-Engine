using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.InputContext;

using TKingEngine.Internal.Input.Backend.Config;

namespace TKingEngine.Infrastructure.Input.Backend.Context
{
    /// <summary>
    ///     📒 Deferred construction context providing initial configurations and handles for input backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Captures all essential runtime dependencies required during the engine lifecycle execution phase
    ///         to construct concrete input backend instances dynamically.
    ///     </para>
    ///
    ///     <para>
    ///         The native window input context is encapsulated through a deferred provider handle because the underlying
    ///         windowing subsystem might not be fully instantiated or bound during initial composition.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IWindowInputContext"/>
    ///         <seealso cref="InputConfig"/>
    ///         <seealso cref="ILogger"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputBackendContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 Native window input context used during backend construction.</summary>
        public IWindowInputContext WindowInputContext { get; }

        /// <summary>📦 Device configuration settings controlling enabled hardware input types.</summary>
        public InputConfig         DeviceConfig       { get; }

        /// <summary>🖨️ Shared engine logger instance for input infrastructure diagnostics.</summary>
        public ILogger             Logger             { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputBackendContext"/> class
        ///     with required execution parameters, device configurations, and logging functionality.
        /// </summary>
        /// <param name="windowInputContext">🪟 <i>Native window input context instance.</i></param>
        /// <param name="deviceConfig">📦 <i>Hardware device activation and capability configuration.</i></param>
        /// <param name="logger">🖨️ <i>Central diagnostic logging service provider.</i></param>
        public InputBackendContext(
            IWindowInputContext windowInputContext,
            InputConfig         deviceConfig,
            ILogger             logger
            )
        {
            WindowInputContext = windowInputContext;
            DeviceConfig       = deviceConfig;
            Logger             = logger;
        }
    }
}
