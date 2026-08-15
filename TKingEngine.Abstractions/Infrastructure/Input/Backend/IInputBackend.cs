using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices;
using TKingEngine.Abstractions.Module.Input.API;

namespace TKingEngine.Abstractions.Infrastructure.Input.Backend
{
    /// <summary>
    ///     🤝 <b>Input backend contract</b> responsible for managing the hardware input lifecycle,
    ///     providing access to initialized input devices, and optional mouse delta control capabilities.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Implementations act as low-level bridges between platform-specific input APIs
    ///         and the high-level input module systems. No native platform resources are allocated
    ///         until <see cref="Initialize"/> is invoked.
    ///     </para>
    ///     <para>
    ///         The backend execution flow follows a sequential lifecycle:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Initialize"/></term>
    ///                 <description>🚀 <i>Creates native input contexts and initializes platform devices.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="GetDevices"/></term>
    ///                 <description>📦 <i>Retrieves the input devices created by the backend implementation.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="GetMouseDeltaControl"/></term>
    ///                 <description>🎯 <i>Queries mouse delta suppression features.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IInputDeviceBackend"/>
    ///         <seealso cref="IInputMouseDeltaResetControl"/>
    ///     </para>
    /// </remarks>
    public interface IInputBackend
    {
        // ════════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Creates the platform-specific input context required for subsequent device creation.
        /// </summary>
        void Initialize();

        // ════════════════════════════════════════════════════════════════════════════════════
        // DEVICES
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Returns a read-only list of hardware input devices created by the backend.
        /// </summary>
        /// <returns>Read-only collection of created <see cref="IInputDeviceBackend"/> instances.</returns>
        IReadOnlyList<IInputDeviceBackend> GetDevices();

        // ════════════════════════════════════════════════════════════════════════════════════
        // DELTA CONTROL
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎯 Retrieves the optional reset control interface for mouse delta suppression capabilities.
        /// </summary>
        /// <returns>
        ///     An <see cref="IInputMouseDeltaResetControl"/> instance if supported by the backend; otherwise, <see langword="null"/>.
        /// </returns>
        IInputMouseDeltaResetControl? GetMouseDeltaControl();
    }
}
