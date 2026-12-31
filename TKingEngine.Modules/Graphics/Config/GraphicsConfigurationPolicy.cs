namespace TKingEngine.Modules.Graphics.Config;

internal enum GraphicsSetting
{
    Backend,
    VSync
}

internal enum GraphicsSettingPolicy
{
    RuntimeConfigurable,
    StartupOnly,
    RestartRequired
}

/// <summary>Graphics-owned mutability policy for Graphics configuration values.</summary>
internal static class GraphicsConfigurationPolicy
{
    public static GraphicsSettingPolicy Get(GraphicsSetting setting)
        => setting switch
        {
            GraphicsSetting.VSync => GraphicsSettingPolicy.RuntimeConfigurable,
            GraphicsSetting.Backend => GraphicsSettingPolicy.RestartRequired,
            _ => GraphicsSettingPolicy.StartupOnly
        };

    public static bool IsPersistable(GraphicsSetting setting) => true;
}
