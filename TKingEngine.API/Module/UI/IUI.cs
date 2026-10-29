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
}
