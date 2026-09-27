namespace TKingEngine.Modules.Window.Config;

internal enum WindowSetting
{
    Title,
    Width,
    Height,
    Resizable,
    Mode,
    Backend
}

internal enum WindowSettingPolicy
{
    RuntimeConfigurable,
    StartupOnly,
    RestartRequired
}

/// <summary>Window-owned mutability policy for Window configuration values.</summary>
internal static class WindowConfigurationPolicy
{
    public static WindowSettingPolicy Get(WindowSetting setting)
        => setting switch
        {
            WindowSetting.Mode => WindowSettingPolicy.RuntimeConfigurable,
            WindowSetting.Backend => WindowSettingPolicy.RestartRequired,
            _ => WindowSettingPolicy.StartupOnly
        };

    public static bool IsPersistable(WindowSetting setting)
        => setting is not WindowSetting.Backend;
}
