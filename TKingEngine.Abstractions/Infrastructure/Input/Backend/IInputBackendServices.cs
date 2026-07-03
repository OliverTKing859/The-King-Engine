using TKingEngine.Abstractions.Infrastructure.Input.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.InputContext;

namespace TKingEngine.Abstractions.Infrastructure.Input.Backend
{
    /// <summary>
    ///     ⚙️ Entry-point abstraction for input backend construction.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The input module interacts only with this abstraction.
    ///         Internal types such as <see cref="InputBackendContext"/> and
    ///         <see cref="InputBackendResolver"/> are never referenced
    ///         by higher-level modules.
    ///     </para>
    /// </remarks>
    public interface IInputBackendServices
    {
        /// <summary>
        ///     🧠 Creates a fully initialized input backend resolver
        ///     using the provided runtime dependencies.
        /// </summary>
        /// <param name="windowInputContextProvider">
        ///     Deferred provider for the native window input context.
        /// </param>
        /// <param name="deviceConfig">
        ///     Controls which hardware device types are enabled.
        /// </param>
        /// <param name="logger">
        ///     Shared engine logger for diagnostics.
        /// </param>
        /// <returns>Fully constructed input backend resolver.</returns>
        IInputBackendResolver CreateResolver(
            IWindowInputContext windowInputContext,
            InputDeviceConfig   deviceConfig,
            ILogger             logger
        );
    }
}
