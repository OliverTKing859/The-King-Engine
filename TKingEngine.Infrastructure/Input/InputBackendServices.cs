using TKingEngine.Abstractions.Infrastructure.Input.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Input
{
    /// <summary>
    ///     🧭 Provides access to input backend construction services
    ///     and acts as entry point for creating input backend resolvers.
    /// </summary>
    /// <remarks>
    ///     This service is part of the infrastructure layer and is used
    ///     during engine composition to construct the input backend pipeline.
    /// </remarks>
    public sealed class InputBackendServices
        : IInputBackendServices
    {
        /// <summary>
        ///     🏗️ Creates a new instance of <see cref="IInputBackendResolver"/>
        ///     using the provided logger.
        /// </summary>
        /// <param name="logger">🧠 Shared engine logger instance.</param>
        /// <returns>🧭 A configured input backend resolver.</returns>
        public IInputBackendResolver CreateResolver(
            ILogger                   logger
            )
        {
            return new InputBackendResolver(
                logger
            );
        }
    }
}
