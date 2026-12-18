using TKingEngine.API.Module.UI;
using TKingEngine.Internal.Composition;

namespace TKingEngine.UI.Contracts;

[ModuleServiceContract("UserInterface", "Composition")]
internal interface IUIServices
{
    IUI UI { get; }
}
