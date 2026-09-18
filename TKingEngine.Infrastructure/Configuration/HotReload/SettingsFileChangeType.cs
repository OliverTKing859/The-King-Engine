namespace TKingEngine.Infrastructure.Configuration.HotReload
{
    /// <summary>Filesystem-level change kinds reported by the settings watcher.</summary>
    internal enum SettingsFileChangeType
    {
        Created,
        Changed,
        Deleted,
        Renamed
    }
}
