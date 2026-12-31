using TKingEngine.API.Core.Game;

namespace TKingEngine.Core.Game;

/// <summary>Adapts game-facing runtime settings calls to composition-provided operations.</summary>
internal sealed class RuntimeSettingsAdapter : IRuntimeSettings
{
    private readonly Func<WindowSettingsChange, RuntimeSettingsChangeResult> _updateWindow;
    private readonly Func<RuntimeSettingsChangeResult>                       _persist;

    public RuntimeSettingsAdapter(
        Func<WindowSettingsChange, RuntimeSettingsChangeResult> updateWindow,
        Func<RuntimeSettingsChangeResult>                       persist
        )
    {
        _updateWindow = updateWindow ?? throw new ArgumentNullException(nameof(updateWindow));
        _persist      = persist      ?? throw new ArgumentNullException(nameof(persist));
    }

    /// <inheritdoc />
    public RuntimeSettingsChangeResult UpdateWindow(WindowSettingsChange change)
        => _updateWindow(change);

    /// <inheritdoc />
    public RuntimeSettingsChangeResult Persist() => _persist();
}
