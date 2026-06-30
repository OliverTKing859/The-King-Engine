using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Devices;

namespace TKingEngine.Abstractions.Infrastructure.Input.Backend
{
    /// <summary>
    ///     ⚙️ Runtime abstraction for a constructed input backend device set.
    /// </summary>
    /// <remarks>
    ///     Represents the final stage of backend creation where all platform-specific
    ///     input devices are instantiated and ready for engine consumption.
    /// </remarks>
    public interface IInputBackendDevice
    {
        /// <summary>
        ///     📦 Creates all input devices provided by this backend.
        /// </summary>
        /// <returns>Read-only list of initialized input devices.</returns>
        IReadOnlyList<IInputDevice> CreateDevices();
    }
}
