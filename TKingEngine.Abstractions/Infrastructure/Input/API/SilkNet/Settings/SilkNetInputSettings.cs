using TKingEngine.Abstractions.Infrastructure.Input.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Settings
{
    /// <summary>
    ///     ⚙️ Marker type that selects the Silk.NET input backend.
    /// </summary>
    /// <remarks>
    ///     Device configuration is provided separately via
    ///     <c>InputBackendContext.DeviceConfig</c>.
    ///
    ///     Layer: <c>TKingEngine.Abstractions</c>
    /// </remarks>
    public sealed class SilkNetInputSettings :
        InputBackendSettings { }
}
