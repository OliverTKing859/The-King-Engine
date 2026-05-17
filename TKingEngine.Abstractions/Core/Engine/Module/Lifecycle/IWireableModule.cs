using TKingEngine.Abstractions.Core.Engine.Module.Context;

namespace TKingEngine.Abstractions.Core.Engine.Module.Lifecycle
{
    public interface IWireableModule
    {

        void Wire(IEngineModuleContext context);
    }
}
