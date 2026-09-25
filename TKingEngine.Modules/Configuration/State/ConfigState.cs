using System;

namespace TKingEngine.Modules.Configuration.State
{

internal enum ConfigModuleStatus
{
    Created,
    Built,
    Configured,
    Wired,
    Validated,
    Active,
    Disposed
}

/// <summary>Tracks only the configuration module's lifecycle state.</summary>
internal sealed class ConfigState
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public ConfigModuleStatus Status { get; private set; }

    public int RegisteredConfigurationCount { get; private set; }

    // ════════════════════════════════════════════════════════════════════════════════
    // METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    internal void SetRegisteredConfigurationCount(int count)
    {
        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count));

        RegisteredConfigurationCount = count;
    }

    internal void TransitionTo(ConfigModuleStatus next)
    {
        bool allowed = (Status, next) switch
        {
            (ConfigModuleStatus.Created, ConfigModuleStatus.Built) => true,
            (ConfigModuleStatus.Built, ConfigModuleStatus.Configured) => true,
            (ConfigModuleStatus.Configured, ConfigModuleStatus.Wired) => true,
            (ConfigModuleStatus.Wired, ConfigModuleStatus.Validated) => true,
            (ConfigModuleStatus.Validated, ConfigModuleStatus.Active) => true,
            (ConfigModuleStatus.Active, ConfigModuleStatus.Disposed) => true,
            (ConfigModuleStatus.Validated, ConfigModuleStatus.Disposed) => true,
            _ => false
        };

        if (!allowed)
            throw new InvalidOperationException(
                $"Cannot transition configuration module from '{Status}' to '{next}'.");

        Status = next;
    }
}
}
