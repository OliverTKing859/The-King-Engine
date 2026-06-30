using TKingEngine.Abstractions.Infrastructure.Input.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Input
{
    public sealed class InputBackendServices
        : IInputBackendServices
    {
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
