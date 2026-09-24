using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Config;
using TKingEngine.Internal.Input.Backend.Config;
using TKingEngine.Modules.Input.Config.State;

namespace TKingEngine.Modules.Input.Config;

/// <summary>Owns Input configuration interpretation without owning Input runtime state.</summary>
internal sealed class InputConfigurationService
{
    private readonly Func<IConfig> configurationProvider;
    private readonly InputConfig defaults;

    public InputConfigState State { get; } = new();

    public InputConfigurationService(
        Func<IConfig> configurationProvider,
        InputConfig defaults)
    {
        this.configurationProvider = configurationProvider
            ?? throw new ArgumentNullException(nameof(configurationProvider));
        this.defaults = defaults ?? throw new ArgumentNullException(nameof(defaults));
    }

    public InputConfig Prepare()
    {
        bool keyboard = defaults.EnableKeyboard;
        bool mouse = defaults.EnableMouse;
        bool gamepad = defaults.EnableGamepad;

        if (configurationProvider().TryGet<IGameConfiguration>(
                out IGameConfiguration? configuration)
            && configuration is not null)
        {
            if (configuration.TryGet("Input", "EnableKeyboard", out bool configuredKeyboard))
                keyboard = configuredKeyboard;
            if (configuration.TryGet("Input", "EnableMouse", out bool configuredMouse))
                mouse = configuredMouse;
            if (configuration.TryGet("Input", "EnableGamepad", out bool configuredGamepad))
                gamepad = configuredGamepad;
        }

        State.Set(keyboard, mouse, gamepad);
        return new InputConfig
        {
            EnableKeyboard = State.EnableKeyboard,
            EnableMouse = State.EnableMouse,
            EnableGamepad = State.EnableGamepad
        };
    }
}
