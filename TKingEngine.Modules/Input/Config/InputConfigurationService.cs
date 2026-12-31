using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Config;

using TKingEngine.Internal.Input.Backend.Config;

using TKingEngine.Modules.Input.Config.State;

namespace TKingEngine.Modules.Input.Config;

/// <summary>Owns Input configuration interpretation without owning Input runtime state.</summary>
internal sealed class InputConfigurationService
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly Func<IConfig> _configurationProvider;
    private readonly InputConfig   _defaults;

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public InputConfigState State { get; } = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public InputConfigurationService(
        Func<IConfig> configurationProvider,
        InputConfig   defaults
        )
    {
        this._configurationProvider = configurationProvider
            ?? throw new ArgumentNullException(nameof(configurationProvider));
        this._defaults              = defaults ?? throw new ArgumentNullException(nameof(defaults));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CONFIGURATION PREPARATION
    // ════════════════════════════════════════════════════════════════════════════════
    public InputConfig Prepare()
    {
        bool keyboard = _defaults.EnableKeyboard;
        bool mouse    = _defaults.EnableMouse;
        bool gamepad  = _defaults.EnableGamepad;

        if (_configurationProvider().TryGet<IGameConfiguration>(
                out IGameConfiguration? configuration
                )
            && configuration is not null)
        {
            if (configuration.TryGet(
                "Input",
                "EnableKeyboard",
                out bool configuredKeyboard
                ))
                keyboard = configuredKeyboard;
            if (configuration.TryGet(
                "Input",
                "EnableMouse",
                out bool configuredMouse
                ))
                mouse = configuredMouse;
            if (configuration.TryGet(
                "Input",
                "EnableGamepad",
                out bool configuredGamepad
                ))
                gamepad = configuredGamepad;
        }

        State.Set(
            keyboard,
            mouse,
            gamepad
            );

        return new InputConfig
        {
            EnableKeyboard = State.EnableKeyboard,
            EnableMouse = State.EnableMouse,
            EnableGamepad = State.EnableGamepad
        };
    }
}
