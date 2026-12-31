namespace TKingEngine.Modules.Assets.Mount
{
    /// <summary>
    ///     Holds the physical <c>assets/</c> directories registered for one named asset mount.
    /// </summary>
    internal sealed class AssetMountEntry
    {
        private readonly List<string> _roots = new();

        public string MountId { get; }

        public IReadOnlyList<string> Roots => _roots;

        public bool HasRoots => _roots.Count > 0;

        public AssetMountEntry(string mountId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(mountId);
            MountId = mountId;
        }

        public void AddRoot(string assetsDirectory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetsDirectory);

            string normalized = Path.GetFullPath(assetsDirectory);

            if (!_roots.Any(r => string.Equals(
                r,
                normalized,
                StringComparison.OrdinalIgnoreCase
                )
            ))
                _roots.Add(normalized);
        }
    }
}
