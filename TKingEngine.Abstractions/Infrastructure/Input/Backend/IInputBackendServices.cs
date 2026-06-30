using TKingEngine.Abstractions.Infrastructure.Logger;

namespace TKingEngine.Abstractions.Infrastructure.Input.Backend
{
    /// <summary>
    ///     ⚙️ Root service provider for input backend composition system.
    /// </summary>
    /// <remarks>
    ///     Responsible for constructing the backend resolution pipeline,
    ///     including logging integration and factory resolution setup.
    /// </remarks>
    public interface IInputBackendServices
    {
        /// <summary>
        ///     🚀 Creates a backend resolver instance bound to a logger.
        /// </summary>
        /// <param name="logger">Logger used for diagnostics and backend tracing.</param>
        /// <returns>Configured backend resolver.</returns>
        IInputBackendResolver CreateResolver(
            ILogger logger
        );
    }
}
