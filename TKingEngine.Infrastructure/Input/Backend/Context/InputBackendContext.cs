using System;

using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Input.Backend.Config;
using TKingEngine.Internal.Window.Context.InputContext;

namespace TKingEngine.Infrastructure.Input.Backend.Context
{
    /// <summary>
    ///     📒 Deferred construction context providing the dependencies required to create
    ///     concrete input backend instances during engine execution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 Stores the native window input context, device configuration, and shared
    ///         engine logger required by the input backend construction process.
    ///     </para>
    ///
    ///     <para>
    ///         The <see cref="WindowInputContext"/> is provided as a deferred input context,
    ///         allowing backend construction to access the native windowing state when required
    ///         without requiring the window subsystem to be resolved directly during composition.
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
        /// <summary>🪟 Native window input context available to the input backend.</summary>
        public IWindowInputContext WindowInputContext { get; }

        /// <summary>📦 Input device configuration used during backend construction.</summary>
        public InputConfig         DeviceConfig       { get; }

        /// <summary>🖨️ Shared engine logger used for input infrastructure diagnostics.</summary>
        public ILogger             Logger             { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputBackendContext"/> class
        ///     with the required window input context, device configuration, and logger.
        /// </summary>
        /// <param name="windowInputContext">🪟 <i>Native window input context used by the input backend.</i></param>
        /// <param name="deviceConfig">📦 <i>Input device configuration supplied to the backend construction process.</i></param>
        /// <param name="logger">🖨️ <i>Shared engine logger used for input infrastructure diagnostics.</i></param>
        public InputBackendContext(
            IWindowInputContext windowInputContext,
            InputConfig         deviceConfig,
            ILogger             logger
            )
        {
            ArgumentNullException.ThrowIfNull(windowInputContext);
            ArgumentNullException.ThrowIfNull(deviceConfig);
            ArgumentNullException.ThrowIfNull(logger);

            WindowInputContext = windowInputContext;
            DeviceConfig       = deviceConfig;
            Logger             = logger;
        }
    }
}
