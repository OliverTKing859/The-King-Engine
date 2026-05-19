using TKingEngine.Abstractions.Engine.Modules.Context;

namespace TKingEngine.Abstractions.Engine.Modules.Lifecycle
{
    public interface IWireableModule
    {

        void Wire(IEngineModuleContext context);
    }
}
