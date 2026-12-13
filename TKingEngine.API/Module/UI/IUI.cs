namespace TKingEngine.API.Module.UI;

/// <summary>
///     Game-facing contract for the engine's UI subsystem.
/// </summary>
public interface IUI
{
    /// <summary>
    ///     Gets whether the engine UI overlay is enabled.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    ///     Enables the engine UI overlay.
    /// </summary>
    void Enable();

    /// <summary>
    ///     Disables the engine UI overlay.
    /// </summary>
    void Disable();

    /// <summary>
    ///     Gets or sets the global UI display scale.
    ///     Values below 0.5 are clamped to 0.5 by the implementation.
    /// </summary>
    float Scale { get; set; }

    /// <summary>
    ///     Pushes a list of label-value rows to the game-facing left-wing overlay panel.
    ///     Safe to call every game frame; the last value written is consumed by the
    ///     render thread on its next frame via a volatile reference swap.
    /// </summary>
    void SetGamePanel(IReadOnlyList<(string Label, string Value)> rows);
}
