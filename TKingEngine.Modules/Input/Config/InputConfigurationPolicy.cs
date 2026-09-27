namespace TKingEngine.Modules.Input.Config;

internal enum InputSetting
{
    EnableKeyboard,
    EnableMouse,
    EnableGamepad
}

internal enum InputSettingPolicy
{
    RuntimeConfigurable,
    StartupOnly,
    RestartRequired
}

/// <summary>Input-owned mutability policy for physical device configuration.</summary>
internal static class InputConfigurationPolicy
{
    public static InputSettingPolicy Get(InputSetting setting)
        => setting switch
        {
            InputSetting.EnableKeyboard => InputSettingPolicy.StartupOnly,
            InputSetting.EnableMouse => InputSettingPolicy.StartupOnly,
            InputSetting.EnableGamepad => InputSettingPolicy.StartupOnly,
            _ => InputSettingPolicy.StartupOnly
        };

    public static bool IsPersistable(InputSetting setting) => true;
}
