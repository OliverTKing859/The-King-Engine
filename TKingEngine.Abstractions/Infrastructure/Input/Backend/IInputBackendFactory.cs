using TKingEngine.Abstractions.Infrastructure.Input.Backend.Settings;
using TKingEngine.Abstractions.Module.Window.Input;

namespace TKingEngine.Abstractions.Infrastructure.Input.Backend
{
    /// <summary>
    ///     ⚙️ Factory responsible for constructing backend device providers.
    /// </summary>
    /// <remarks>
    ///     Creates a backend-specific device provider based on configuration settings
    ///     and the active window input context.
    /// </remarks>
    public interface IInputBackendFactory
    {
        /// <summary>
        ///     🚀 Creates a backend device provider instance.
        /// </summary>
        /// <param name="settings">Backend configuration settings.</param>
        /// <param name="context">Window input context for platform integration.</param>
        /// <returns>Initialized backend device provider.</returns>
        IInputBackendDevice Create(
            InputBackendSettings settings,
            IWindowInputContext context
        );
    }
}
