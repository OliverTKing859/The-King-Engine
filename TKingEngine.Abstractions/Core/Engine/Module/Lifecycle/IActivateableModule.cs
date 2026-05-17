using TKingEngine.Abstractions.Core.Engine.Loop;

namespace TKingEngine.Abstractions.Core.Engine.Module.Lifecycle
{
    public interface IActivateableModule
    {
        void Activate(IEngineLoopBuilder loop);
    }
}
