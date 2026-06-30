using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Context;
using TKingEngine.Modules.Input.Facade;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input
{
    public sealed class InputService : IInputService
    {
        public IInputRuntime Create(
            ILogger logger
            )
        {
            var state =
                new InputState(
                    logger
                );

            var registry =
                new InputRegistry(
                    logger
                );

            var analyzer =
                new InputAnalyzer(
                    state,
                    logger
                );

            var contextManager =
                new InputContextManager(
                    registry,
                    logger
                );

            var facade =
                new InputFacade(
                    registry,
                    contextManager
                );

            var manager =
                new InputManager(
                    logger,
                    state,
                    analyzer,
                    registry,
                    facade
                );

            return new InputRuntime(
                manager,
                facade
            );
        }
    }
}
