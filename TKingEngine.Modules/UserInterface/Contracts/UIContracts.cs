using TKingEngine.API.Module.UI;
using TKingEngine.Internal.Composition;

namespace TKingEngine.UI.Contracts;

[ModuleContractPolicy("UserInterface", "Composition")]
internal interface IUIContract
{
    IUI UI { get; }
}
