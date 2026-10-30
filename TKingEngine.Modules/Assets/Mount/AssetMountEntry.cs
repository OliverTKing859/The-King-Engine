namespace TKingEngine.Modules.Assets.Mount
{
    /// <summary>
    ///     Holds the physical <c>assets/</c> directories registered for one named asset mount.
    /// </summary>
    internal sealed class AssetMountEntry
    {
        private readonly List<string> roots = new();

        public AssetMountEntry(string mountId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(mountId);
            MountId = mountId;
        }

        public string MountId { get; }

        public IReadOnlyList<string> Roots => roots;

        public bool HasRoots => roots.Count > 0;

        public void AddRoot(string assetsDirectory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetsDirectory);

            string normalized = System.IO.Path.GetFullPath(assetsDirectory);

            if (!roots.Any(r => string.Equals(r, normalized, StringComparison.OrdinalIgnoreCase)))
                roots.Add(normalized);
        }
    }
}
