using TKingEngine.Abstractions.Infrastructure.Logger;

namespace TKingEngine.Abstractions.Module.Input
{
    /// <summary>
    ///     ⚙️ Root service for constructing the input runtime system.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IInputService"/> is responsible for creating a fully initialized
    ///         <see cref="IInputRuntime"/> instance.
    ///     </para>
    ///
    ///     <para>
    ///         This represents the entry point for bootstrapping the entire input subsystem,
    ///         including device setup, backend resolution, and pipeline initialization.
    ///     </para>
    ///
    ///     <para>
    ///         It is typically invoked during engine startup and should only be used
    ///         inside the composition/root layer.
    ///     </para>
    /// </remarks>
    public interface IInputService
    {
        /// <summary>
        ///     🚀 Creates and initializes the full input runtime system.
        /// </summary>
        /// <param name="logger">Logger used for diagnostics and input system tracing.</param>
        /// <returns>Fully initialized input runtime instance.</returns>
        IInputRuntime Create(
            ILogger logger
        );
    }
}
