using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Window;

namespace TKingEngine.Infrastructure.Window.Backend
{
    /// <summary>
    ///     ⚙️ Defines the infrastructure contract for a concrete window backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IWindowBackend"/> provides access to the engine-facing window
    ///         abstraction and its associated window context.
    ///     </para>
    ///     <para>
    ///         Concrete backend implementations provide the corresponding platform-specific
    ///         window implementation through these abstractions.
    ///     </para>
    /// </remarks>
    internal interface IWindowBackend
    {
        /// <summary>
        ///     🪟 Gets the engine-facing window abstraction provided by the backend.
        /// </summary>
        IWindow        Window        { get; }
        /// <summary>
        ///     🧩 Gets the window context associated with the backend window.
        /// </summary>
        IWindowContext WindowContext { get; }
    }
}
