using TKingEngine.Abstractions.Infrastructure.Input.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Input.Backend
{
    /// <summary>
    ///     ⚙️ Resolves the appropriate input backend factory based on configuration.
    /// </summary>
    /// <remarks>
    ///     Acts as a selection layer that determines which backend implementation
    ///     (e.g. Silk.NET, future platforms) should be used at runtime initialization.
    /// </remarks>
    public interface IInputBackendResolver
    {
        /// <summary>
        ///     🔄 Resolves a backend factory from the given settings.
        /// </summary>
        /// <param name="settings">Backend configuration settings.</param>
        /// <returns>Resolved backend factory implementation.</returns>
        IInputBackendFactory Resolve(
            InputBackendSettings settings
        );
    }
}
