using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Config;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Settings
{
    /// <summary>
    ///     ⚙️ Silk.NET specific input backend configuration container.
    /// </summary>
    /// <remarks>
    ///     Extends <see cref="InputBackendSettings"/> and provides Silk.NET-specific
    ///     device configuration through <see cref="InputDeviceConfig"/>.
    /// </remarks>
    public sealed class SilkNetInputSettings : InputBackendSettings
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Gets or sets the device configuration used to control
        ///     which input devices are enabled at engine startup.
        /// </summary>
        public InputDeviceConfig DeviceConfig { get; init; } = new();
    }
}
