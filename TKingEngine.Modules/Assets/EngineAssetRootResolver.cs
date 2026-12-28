namespace TKingEngine.Modules.Assets
{
    /// <summary>
    ///     Locates the engine-owned <c>engine-assets/</c> directory packaged alongside
    ///     the application binary.
    /// </summary>
    internal static class EngineAssetRootResolver
    {
        /// <summary>
        ///     Walks up from <see cref="AppContext.BaseDirectory"/> looking for the
        ///     engine-owned <c>engine-assets/</c> directory that is packaged alongside
        ///     the application binary by <c>TKingEngine.Root.csproj</c>.
        /// </summary>
        internal static string? Discover()
        {
            DirectoryInfo? current = new(AppContext.BaseDirectory);

            while (current is not null)
            {
                string candidate = Path.Combine(current.FullName, "engine-assets");
                if (Directory.Exists(candidate))
                    return candidate;

                current = current.Parent;
            }

            return null;
        }
    }
}