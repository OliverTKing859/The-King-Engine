using System.Collections.Concurrent;
using System.Reflection;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

namespace TKingEngine.Modules.Assets.Loader
{
    /// <summary>
    ///     Resolves physical game assets through the detected asset root.
    /// </summary>
    public sealed class AssetLoader : IAssetLoader
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger logger;

        private readonly ConcurrentDictionary<string, string> pathCache = new(StringComparer.OrdinalIgnoreCase);

        private readonly string[] assetRoots;

        private const string AssetsRootFolder = "assets";
        private const string BaseFolder = "base";
        private const string ModdedFolder = "modded";
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string AssetRootPath { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public AssetLoader(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;

            assetRoots    = ResolveAssetRoots();
            AssetRootPath = assetRoots[0];
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ASSET LOADING
        // ════════════════════════════════════════════════════════════════════════════════
        public byte[] LoadBinaryAsset(string relativePath)
        {
            string assetPath = ResolveAssetPath(relativePath)
                ?? throw new FileNotFoundException($"Asset '{relativePath}' was not found below '{AssetRootPath}'.",relativePath);

            byte[] bytes = File.ReadAllBytes(assetPath);

            logger.Info(
                LogCategory.Root,
                nameof(AssetLoader),
                $"Resolved asset '{relativePath}' from '{assetPath}'."
            );

            return bytes;
        }

        public string? ResolveAssetPath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                throw new ArgumentException("Asset path cannot be null or whitespace.", nameof(relativePath));

            string normalizedRelativePath = relativePath
                .Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar)
                .TrimStart(Path.DirectorySeparatorChar);

            string cacheKey = normalizedRelativePath;

            if (pathCache.TryGetValue(cacheKey, out string? cachedPath))
                return cachedPath;

            string? resolvedPath = null;

            foreach (string assetRoot in assetRoots)
            {
                resolvedPath = SearchInFolder(Path.Combine(assetRoot, ModdedFolder), normalizedRelativePath)
                            ?? SearchInFolder(Path.Combine(assetRoot, BaseFolder),   normalizedRelativePath);

                if (resolvedPath is not null)
                    break;
            }

            if (resolvedPath is not null)
                pathCache[cacheKey] = resolvedPath;

            return resolvedPath;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ASSET PATH RESOLUTION HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private string[] ResolveAssetRoots()
        {
            HashSet<string> roots = new(StringComparer.OrdinalIgnoreCase);

            foreach (string probe in EnumerateAssetRootProbes())
            {
                foreach (string resolved in EnumerateAssetRoots(probe))
                {
                    if (!roots.Add(resolved))
                        continue;

                    logger.Info(
                        LogCategory.Root,
                        nameof(AssetLoader),
                        $"Resolved asset root candidate '{resolved}'."
                    );
                }
            }

            if (roots.Count > 0)
                return roots.ToArray();

            throw new InvalidOperationException(
                "Unable to resolve the game asset root. Expected an 'assets' directory in the entry-assembly or AppContext directory hierarchy.");
        }

        private static IEnumerable<string> EnumerateAssetRootProbes()
        {
            yield return AppContext.BaseDirectory;

            Assembly? entryAssembly = Assembly.GetEntryAssembly();
            
            if (!string.IsNullOrWhiteSpace(entryAssembly?.Location))
                yield return Path.GetDirectoryName(entryAssembly.Location)!;

            Assembly? executingAssembly = Assembly.GetExecutingAssembly();
            
            if (!string.IsNullOrWhiteSpace(executingAssembly.Location))
                yield return Path.GetDirectoryName(executingAssembly.Location)!;
        }

        private static IEnumerable<string> EnumerateAssetRoots(string probePath)
        {
            if (string.IsNullOrWhiteSpace(probePath))
                yield break;

            DirectoryInfo? current = new DirectoryInfo(probePath);

            while (current is not null)
            {
                string candidate = Path.Combine(current.FullName, AssetsRootFolder);
                
                if (Directory.Exists(candidate))
                    yield return candidate;

                current = current.Parent;
            }
        }

        private static string? SearchInFolder(string searchRoot, string relativePath)
        {
            string candidatePath = Path.Combine(searchRoot, relativePath);

            if (!File.Exists(candidatePath))
                return null;

            return candidatePath;
        }
    }
}
