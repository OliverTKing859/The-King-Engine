using TKingEngine.Internal.Cursor.Device;
using TKingEngine.Internal.Cursor.State;

namespace TKingEngine.Infrastructure.Cursor.Backend
{
    /// <summary>
    ///     🤝 Contract for an infrastructure-layer cursor backend providing access to a hardware cursor device.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📄 Defines the abstraction seam for platform-specific cursor implementations (e.g., Silk.NET, GLFW, SDL).
    ///         Acts as an abstraction layer exposing a platform-specific <see cref="ICursorDevice"/> implementation.
    ///     </para>
    ///     <para>
    ///         ⚙️ <i>Behavior:</i> Implementations are state-neutral transport layers. Higher-level cursor domain logic 
    ///         is encapsulated within the managing module systems.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="ICursorDevice"/>
    ///     </para>
    /// </remarks>
    public interface ICursorBackend : ICursorConfinementCapability
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖱️ Provides the platform-specific cursor device instance managed by this backend.
        /// </summary>
        ICursorDevice GetDevice();
    }
}
