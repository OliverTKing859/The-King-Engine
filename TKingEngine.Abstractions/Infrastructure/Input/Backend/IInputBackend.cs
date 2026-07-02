using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Devices;

namespace TKingEngine.Abstractions.Infrastructure.Input.Backend
{
    /// <summary>
    ///     ⚙️ Abstraction for a fully constructed input backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Implementations own the full input lifecycle.
    ///         No platform-specific resources are allocated until
    ///         <see cref="Initialize"/> is called.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>
    ///     </para>
    /// </remarks>
    public interface IInputBackend
    {
        /// <summary>
        ///     🚀 Creates the platform-specific input context and
        ///     initializes all input devices.
        /// </summary>
        void Initialize();

        /// <summary>
        ///     📦 Returns all input devices created during
        ///     <see cref="Initialize"/>.
        /// </summary>
        IReadOnlyList<IInputDevice> GetDevices();
    }
}
