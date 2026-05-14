using TKingEngine.Abstractions.Core.Engine.Loop;

namespace TKingEngine.Abstractions.Core.Engine.Module
{
    public interface IEngineModule
    {
        string Name { get; }

        void Build();
        void Wire(IEngineModuleContext context);
        void Validate();
        void Activate(IEngineLoopBuilder loop);
        void Dispose();
    }
}
