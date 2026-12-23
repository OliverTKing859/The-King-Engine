using System.Collections.Concurrent;
using System.Reflection;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Assets;

using TKingEngine.Modules.Assets.Mount;

using AssetPathParser = TKingEngine.Internal.Assets.AssetPathParser;

namespace TKingEngine.Modules.Assets.Loader
{
    /// <summary>
    ///     Resolves physical assets through registered asset roots, with support for
    ///     named asset mounts (<c>engine://</c>, <c>game://</c>) and legacy relative paths.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <b>Explicit mount paths</b> (<c>engine://shaders/foo.vert</c>) are routed to
    ///         the physical roots registered for the named mount.
    ///     </para>
    ///     <para>
    ///         <b>Legacy relative paths</b> (<c>shaders/foo.vert</c>) continue to use the
    ///         auto-discovered roots for backward compatibility and are never silently
    ///         re-interpreted as engine-owned.
    ///     </para>
    ///     <para>
    ///         Within every root set, <c>modded/</c> is searched before <c>base/</c>.
    ///     </para>
    ///     <para>
    ///         Mount registration is intended for the composition phase only and is not
    ///         thread-safe after the first asset resolution call.
    ///     </para>
    /// </remarks>
    public sealed class AssetLoader : IAssetLoader
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Mount identifier for engine-owned assets (<c>engine://...</c>).</summary>
        public const string EngineMountId = AssetMountIds.Engine;

        /// <summary>Mount identifier for game-owned assets (<c>game://...</c>).</summary>
        public const string GameMountId = AssetMountIds.Game;

        private const string AssetsRootFolder = "assets";
        private const string BaseFolder       = "base";
        private const string ModdedFolder     = "modded";

        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger                              _logger;
        private readonly ConcurrentDictionary<string, string> _pathCache =
            new(StringComparer.OrdinalIgnoreCase);
        // ═══ Reverse lookup: canonical physical path → logical cache key, used by hot-reload.
        private readonly ConcurrentDictionary<string, string> _reversePathCache =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly string[]                             _assetRoots;
        // ═══ Mount registration happens during the composition Build phase (single-threaded).
        private readonly Dictionary<string, AssetMountEntry> _mounts =
            new(StringComparer.OrdinalIgnoreCase);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>First auto-discovered legacy asset root. Empty string when none found.</summary>
        public string AssetRootPath { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTORS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Constructs an asset loader that discovers asset roots automatically by
        ///     walking up from <see cref="AppContext.BaseDirectory"/> and the entry assembly location.
        /// </summary>
        public AssetLoader(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this._logger  = logger;
            _assetRoots   = ResolveAssetRoots();
            AssetRootPath = _assetRoots[0];

            InitializeGameMount();
        }

        /// <summary>
        ///     Constructs an asset loader with pre-configured asset roots, bypassing
        ///     automatic discovery. Intended for unit testing.
        /// </summary>
        internal AssetLoader(ILogger logger, string[] preconfiguredRoots)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(preconfiguredRoots);

            this._logger  = logger;
            _assetRoots   = preconfiguredRoots;
            AssetRootPath = _assetRoots.Length > 0 ? _assetRoots[0] : string.Empty;

            InitializeGameMount();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MOUNT REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Declares a named asset mount with no registered roots.
        ///     Paths addressed to this mount return <c>null</c> (not found) until at least
        ///     one root is added via <see cref="RegisterMount(string, string)"/>.
        /// </summary>
        public void RegisterMount(string mountId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(mountId);

            if (!_mounts.ContainsKey(mountId))
                _mounts[mountId] = new AssetMountEntry(mountId);
        }

        /// <summary>
        ///     Registers a physical <c>assets/</c> directory for the named mount.
        ///     Multiple roots can be added; they are searched in registration order.
        ///     Duplicate roots (case-insensitive) are silently ignored.
        /// </summary>
        public void RegisterMount(string mountId, string assetsDirectory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(mountId);
            ArgumentException.ThrowIfNullOrWhiteSpace(assetsDirectory);

            if (!_mounts.TryGetValue(mountId, out AssetMountEntry? entry))
            {
                entry        = new AssetMountEntry(mountId);
                _mounts[mountId] = entry;
            }

            entry.AddRoot(assetsDirectory);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ASSET LOADING
        // ════════════════════════════════════════════════════════════════════════════════
        public byte[] LoadBinaryAsset(string path)
        {
            string assetPath = ResolveAssetPath(path)
                ?? throw new FileNotFoundException(BuildNotFoundMessage(path), path);

            byte[] bytes = File.ReadAllBytes(assetPath);

            _logger.Info(
                LogCategory.Root,
                nameof(AssetLoader),
                $"Resolved asset '{path}' from '{assetPath}'."
            );

            return bytes;
        }

        public string LoadTextAsset(string path)
        {
            string assetPath = ResolveAssetPath(path)
                ?? throw new FileNotFoundException(BuildNotFoundMessage(path), path);

            string content = File.ReadAllText(assetPath);

            _logger.Info(
                LogCategory.Root,
                nameof(AssetLoader),
                $"Resolved text asset '{path}' from '{assetPath}'."
            );

            return content;
        }

        public string? ResolveAssetPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException(
                    "Asset path cannot be null or whitespace.",
                    nameof(path)
                );

            var (mountId, relativePath) = AssetPathParser.Parse(path);

            string cacheKey = AssetPathParser.ToCacheKey(mountId, relativePath);

            if (_pathCache.TryGetValue(cacheKey, out string? cachedPath))
                return cachedPath;

            string? resolvedPath = mountId is null
                ? ResolveInLegacyRoots(relativePath)
                : ResolveInMount(mountId, relativePath);

            if (resolvedPath is not null)
            {
                _pathCache[cacheKey] = resolvedPath;
                _reversePathCache[resolvedPath] = cacheKey;
            }

            return resolvedPath;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HOT-RELOAD SUPPORT
        // ════════════════════════════════════════════════════════════════════════════════
        public void ClearCachedPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;

            try
            {
                var (mountId, relativePath) = AssetPathParser.Parse(path);
                string cacheKey = AssetPathParser.ToCacheKey(mountId, relativePath);
                _pathCache.TryRemove(cacheKey, out _);
            }

            catch
            {
                // ═══ Ignore invalid path strings.
            }
        }

        public bool TryGetLogicalPath(string physicalPath, out string? logicalKey)
            => _reversePathCache.TryGetValue(physicalPath, out logicalKey);

        public IReadOnlyList<string> GetMountRoots(string mountId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(mountId);

            return _mounts.TryGetValue(mountId, out AssetMountEntry? entry)
                ? entry.Roots
                : Array.Empty<string>();
        }

        /// <summary>Enumerates logical files using the same root and modded/base priority as resolution.</summary>
        public IReadOnlyList<string> EnumerateFiles(string mountedDirectory, string searchPattern)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(mountedDirectory);
            ArgumentException.ThrowIfNullOrWhiteSpace(searchPattern);

            if (searchPattern.Contains('/') || searchPattern.Contains('\\') || searchPattern.Contains(':')
                || searchPattern.Contains("..", StringComparison.Ordinal))
                throw new ArgumentException(
                    "The file search pattern must be a name pattern without path segments.",
                    nameof(searchPattern)
                );

            (string? mountId, string relativeDirectory) = AssetPathParser.Parse(mountedDirectory);

            if (mountId is null)
                throw new ArgumentException(
                    "Enumeration requires an explicit asset mount URI.",
                    nameof(mountedDirectory)
                );

            if (!_mounts.TryGetValue(mountId, out AssetMountEntry? mount))
                throw new InvalidOperationException(
                    $"Asset mount '{mountId}' is not registered."
                );

            Dictionary<string, string> selected = new(StringComparer.OrdinalIgnoreCase);
            foreach (string root in mount.Roots)
                foreach (string layer in new[] { ModdedFolder, BaseFolder })
                {
                    string layerRoot = Path.GetFullPath(Path.Combine(root, layer));
                    string folder = Path.GetFullPath(Path.Combine(layerRoot, relativeDirectory.Replace('/', Path.DirectorySeparatorChar)));
                    if (!IsWithin(folder, layerRoot) || !Directory.Exists(folder))
                        continue;

                    foreach (string file in Directory.EnumerateFiles(
                        folder,
                        searchPattern,
                        SearchOption.AllDirectories
                        )
                    )
                    {
                        string fullFile = Path.GetFullPath(file);
                        if (!IsWithin(fullFile, layerRoot))
                            continue;

                        string relativeFile = Path.GetRelativePath(layerRoot, fullFile).Replace(Path.DirectorySeparatorChar, '/');
                        string logicalPath = $"{mountId}://{relativeFile}";
                        selected.TryAdd(logicalPath, logicalPath);
                    }
                }

            return selected.Values
                .OrderBy(static path => path, StringComparer.OrdinalIgnoreCase)
                .ThenBy(static path => path, StringComparer.Ordinal)
                .ToArray();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOLUTION HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private string? ResolveInLegacyRoots(string relativePath)
        {
            foreach (string assetRoot in _assetRoots)
            {
                string? found = SearchInFolder(Path.Combine(assetRoot, ModdedFolder), relativePath)
                             ?? SearchInFolder(Path.Combine(assetRoot, BaseFolder), relativePath);

                if (found is not null)
                    return found;
            }

            return null;
        }

        private string? ResolveInMount(string mountId, string relativePath)
        {
            if (!_mounts.TryGetValue(mountId, out AssetMountEntry? mount))
                throw new InvalidOperationException(
                    $"Asset mount '{mountId}' is not registered. " +
                    "Register the mount before loading assets from it."
                );

            foreach (string assetRoot in mount.Roots)
            {
                string? found = SearchInFolder(Path.Combine(assetRoot, ModdedFolder), relativePath)
                             ?? SearchInFolder(Path.Combine(assetRoot, BaseFolder), relativePath);

                if (found is not null)
                    return found;
            }

            return null;
        }

        private void InitializeGameMount()
        {
            var gameMount = new AssetMountEntry(GameMountId);
            foreach (string root in _assetRoots)
                gameMount.AddRoot(root);
            _mounts[GameMountId] = gameMount;
        }

        private string BuildNotFoundMessage(string path)
        {
            try
            {
                var (mountId, relativePath) = AssetPathParser.Parse(path);

                if (mountId is null)
                    return $"Asset '{relativePath}' was not found below '{AssetRootPath}'.";

                if (!_mounts.TryGetValue(mountId, out AssetMountEntry? mount) || !mount.HasRoots)
                    return $"Asset '{relativePath}' was not found. " +
                           $"Mount '{mountId}' has no registered roots.";

                return $"Asset '{relativePath}' was not found in mount '{mountId}'.";
            }

            catch
            {
                return $"Asset '{path}' was not found.";
            }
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

                    _logger.Info(
                        LogCategory.Root,
                        nameof(AssetLoader),
                        $"Resolved asset root candidate '{resolved}'."
                    );
                }
            }

            if (roots.Count > 0)
                return roots.ToArray();

            throw new InvalidOperationException(
                "Unable to resolve the game asset root. Expected an 'assets' directory in the entry-assembly or AppContext directory hierarchy."
            );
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
            string candidatePath = Path.GetFullPath(Path.Combine(searchRoot, relativePath));

            // ═══ Safety: verify the resolved path remains inside the intended root.
            string normalizedRoot  = Path.GetFullPath(searchRoot);
            string expectedPrefix  = normalizedRoot.TrimEnd(Path.DirectorySeparatorChar)
                                   + Path.DirectorySeparatorChar;

            if (!candidatePath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
                return null;

            if (!File.Exists(candidatePath))
                return null;

            return candidatePath;
        }

        private static bool IsWithin(string candidate, string root)
        {
            string normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                    + Path.DirectorySeparatorChar;

            return Path.GetFullPath(candidate).StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
        }
    }
}
