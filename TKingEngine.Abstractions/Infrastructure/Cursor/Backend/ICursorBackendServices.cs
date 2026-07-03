using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Window.InputContext;

namespace TKingEngine.Abstractions.Infrastructure.Cursor.Backend
{
    /// <summary>
    ///     ⚙️ Entry-point abstraction for cursor backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The cursor module interacts only with this abstraction.
    ///         Internal types such as <c>CursorBackendContext</c> and
    ///         <c>CursorBackendResolver</c> are never referenced
    ///         by higher-level modules.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public interface ICursorBackendServices
    {
        /// <summary>
        ///     🧠 Creates a fully initialized cursor backend resolver
        ///     using the provided runtime dependencies.
        /// </summary>
        /// <param name="windowInputContextProvider">
        ///     Deferred factory function providing the native window input context.
        ///     Evaluated lazily during backend device creation.
        /// </param>
        /// <param name="deltaControlProvider">
        ///     Deferred factory function providing the <see cref="IInputMouseDeltaResetControl"/>
        ///     from the input backend. Evaluated lazily during device creation.
        /// </param>
        /// <param name="logger">
        ///     Logger used for initialization and backend diagnostics.
        /// </param>
        /// <returns>Fully constructed cursor backend resolver instance.</returns>
        ICursorBackendResolver CreateResolver(
            IWindowInputContext windowInputContext,
            IInput              deltaControl,
            ILogger             logger
        );
    }
}
