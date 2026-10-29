using TKingEngine.API.Module.UI;
using TKingEngine.UI.Manager;

namespace TKingEngine.UI.Facade;

/// <summary>Thin public boundary that implements <see cref="IUI"/> by delegating to the UI manager.</summary>
internal sealed class UIFacade : IUI
{
    private readonly IUIManager manager;

    internal UIFacade(IUIManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);
        this.manager = manager;
    }

    public bool  IsEnabled => manager.IsEnabled;
    public void  Enable()  => manager.SetEnabled(true);
    public void  Disable() => manager.SetEnabled(false);
    public float Scale
    {
        get => manager.Scale;
        set => manager.Scale = value;
    }
}
