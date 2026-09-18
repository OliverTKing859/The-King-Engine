namespace TKingEngine.Infrastructure.Configuration.Discovery
{
    /// <summary>Durable processing state of a discovered settings file.</summary>
    internal enum SettingsFileState
    {
        Discovered,
        Loaded,
        Parsed,
        Valid,
        Invalid,
        Removed
    }
}
