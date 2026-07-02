using TKingEngine.Abstractions.Infrastructure.Input.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Input.Backend
{
    /// <summary>
    ///     ⚙️ Resolves the appropriate input backend
    ///     from abstract backend settings.
    /// </summary>
    /// <remarks>
    ///     Acts as the single composition seam between the module layer
    ///     and the infrastructure layer. Directly constructs the backend —
    ///     no factory layer in between.
    /// </remarks>
    public interface IInputBackendResolver
    {
        /// <summary>
        ///     🔄 Resolves a concrete backend from the given settings.
        /// </summary>
        /// <param name="settings">Backend configuration settings.</param>
        /// <returns>Resolved backend implementation.</returns>
        IInputBackend Resolve(
            InputBackendSettings settings
        );
    }
}
