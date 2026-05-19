using TKingEngine.Abstractions.Engine.Core.Loop;

namespace TKingEngine.Abstractions.Engine.Modules.Lifecycle
{
    public interface IActivateableModule
    {
        void Activate(IEngineLoopBuilder loop);
    }
}
