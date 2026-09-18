using System;
using TKingEngine.Composition.Configuration.Diff;

namespace TKingEngine.Composition.Configuration.Policy
{
    /// <summary>Resolves engine-owned reload policy for one typed setting path.</summary>
    internal sealed class SettingsReloadPolicyResolver
    {
        public SettingsReloadPolicy Resolve(SettingsChange change)
        {
            ArgumentNullException.ThrowIfNull(change);

            return change.Path switch
            {
                "Window.Title" => SettingsReloadPolicy.HotReload,
                "Window.Width" => SettingsReloadPolicy.HotReload,
                "Window.Height" => SettingsReloadPolicy.HotReload,
                "Window.Resizable" => SettingsReloadPolicy.HotReload,
                "Window.Mode" => SettingsReloadPolicy.HotReload,
                "Graphics.VSync" => SettingsReloadPolicy.RequiresRestart,
                _ => SettingsReloadPolicy.RequiresRestart
            };
        }
    }
}
