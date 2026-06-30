using System.Collections.Generic;

using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Abstractions.Infrastructure.Input.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;

using SilkInputContext = Silk.NET.Input.IInputContext;
using SilkInputDevice = Silk.NET.Input.IInputDevice;

using EngineInputContext = TKingEngine.Abstractions.Module.Input.Context.IInputContext;
using EngineInputDevice = TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Devices.IInputDevice;

namespace TKingEngine.Infrastructure.Input.API.SilkNet
{
    /// <summary>
    ///     ⚙️ Creates engine input device wrappers from a Silk.NET
    ///     input context and exposes them through the backend device API.
    /// </summary>
    internal sealed class SilkNetInputBackendDevice
        : IInputBackendDevice
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Native Silk.NET input context
        private readonly SilkInputContext     context;
        // ═══ Backend device creation settings
        private readonly SilkNetInputSettings settings;
        // ═══ Engine logger
        private readonly ILogger              logger;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new Silk.NET backend device provider.
        /// </summary>
        /// <param name="context">
        ///     Native Silk.NET input context used for device discovery.
        /// </param>
        /// <param name="settings">
        ///     Input backend configuration settings.
        /// </param>
        /// <param name="logger">
        ///     Engine logger used for diagnostics and device creation reporting.
        /// </param>
        public SilkNetInputBackendDevice(
            SilkInputContext     context,
            SilkNetInputSettings settings,
            ILogger              logger
            )
        {
            this.context  = context;
            this.settings = settings;
            this.logger   = logger;
        }

        // ════════════════════════════════════════════════════════════
        // DEVICE CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates all supported engine input devices from the
        ///     underlying Silk.NET input context.
        /// </summary>
        /// <returns>
        ///     A read-only collection containing all successfully
        ///     created engine input devices.
        /// </returns>
        public IReadOnlyList<EngineInputDevice> CreateDevices()
            => SilkNetInputBackendFactory.Create(
                context,
                logger,
                settings.DeviceConfig
        );
    }
}
