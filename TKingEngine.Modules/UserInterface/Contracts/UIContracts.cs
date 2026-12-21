using TKingEngine.API.Module.UI;

using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.UserInterface.Contracts;

[ModuleContractPolicy("UserInterface", "Composition")]
public interface IUIContract
{
    IUI UI { get; }
}
