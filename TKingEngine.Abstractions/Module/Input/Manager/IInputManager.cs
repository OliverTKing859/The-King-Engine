using TKingEngine.Abstractions.Core.Lifecycle;
using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Devices;

namespace TKingEngine.Abstractions.Module.Input.Manager
{
    /// <summary>
    ///     ⚙️ Central lifecycle-driven manager for the input subsystem.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IInputManager"/> orchestrates the entire input pipeline,
    ///         including device management, update ordering, and lifecycle integration.
    ///     </para>
    ///
    ///     <para>
    ///         It is responsible for bridging low-level input devices
    ///         with the higher-level input action system.
    ///     </para>
    ///
    ///     <para>
    ///         This manager participates in the engine lifecycle:
    ///         initialization → pre-tick → post-tick → disposal.
    ///     </para>
    /// </remarks>
    public interface IInputManager :
        IInitializable,
        IPreTickable,
        IPostTickable,
        IDisposable
    {
        /// <summary>
        ///     📦 Attaches a collection of input devices to the manager.
        /// </summary>
        /// <param name="devices">
        ///     Read-only list of platform-specific input devices
        ///     that will be integrated into the input pipeline.
        /// </param>
        void AttachDevices(
            IReadOnlyList<IInputDevice> devices
        );
    }
}
