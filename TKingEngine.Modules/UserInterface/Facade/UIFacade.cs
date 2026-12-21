using TKingEngine.API.Module.UI;

using TKingEngine.Modules.UserInterface.Manager;

namespace TKingEngine.Modules.UserInterface.Facade;

/// <summary>Thin public boundary that implements <see cref="IUI"/> by delegating to the UI manager.</summary>
internal sealed class UIFacade : IUI
{
    private readonly IUIManager _manager;

    internal UIFacade(IUIManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);
        this._manager = manager;
    }

    public bool  IsEnabled => _manager.IsEnabled;
    public void  Enable()  => _manager.SetEnabled(true);
    public void  Disable() => _manager.SetEnabled(false);
    public float Scale
    {
        get => _manager.Scale;
        set => _manager.Scale = value;
    }

    public void SetGamePanel(IReadOnlyList<(string Label, string Value)> rows)
        => _manager.SetGamePanel(rows);
}
