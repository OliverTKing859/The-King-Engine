namespace TKingEngine.Core.HotReload
{
    /// <summary>Filesystem-level change kinds reported by a resource watcher.</summary>
    internal enum ResourceChangeType
    {
        Created,
        Changed,
        Deleted,
        Renamed
    }
}
