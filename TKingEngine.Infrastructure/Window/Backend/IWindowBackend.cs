using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Window;

namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend
{
    /// <summary>
    ///     ⚙️ Abstraction over a concrete window backend implementation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         All window backends (Silk.NET, GLFW, SDL) must implement
    ///         this interface and provide an engine-facing <see cref="IWindow"/>.
    ///         The backend owns the lifetime of the concrete window implementation.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c> (infrastructure seam).
    ///     </para>
    /// </remarks>
    internal interface IWindowBackend
    {
        /// <summary>🪟 Returns the engine-facing window abstraction.</summary>
        IWindow        Window        { get; }

        IWindowContext WindowContext { get; }
    }
}
