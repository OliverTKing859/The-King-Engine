using System.Collections.Concurrent;
using System.IO;
using System.Linq;

using TKingEngine.Abstractions.Asset;
using TKingEngine.Abstractions.Engine.Core.EngineDebug;

namespace TKingEngine.Infrastructure.Asset
{
    /// <summary>
    /// Provides methods for locating game assets (audio, models, shaders, textures)
    /// with support for base and modded asset directories.
    /// </summary>
    /// <remarks>
    /// Assets are searched in the following order:
    /// <list type="number">
    ///   <item>Base directory: assets/base/{subfolder}/</item>
    ///   <item>Modded directory: assets/modded/{subfolder}/</item>
    /// </list>
    /// Results are cached for fast repeated lookups.
    /// </remarks>
    public class AssetLoader : IAssetLoader
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Folder path
        private const string AssetsRoot = "assets";
        private const string BaseFolder = "base";

        // ═══ Cache for quick Lookups
        private readonly ConcurrentDictionary<string, string> PathCache = new();

        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public AssetLoader(ILogger logger)
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // GET PATH
        // ════════════════════════════════════════════════════════════
        public string? GetPath(string assetId)
        {
            if (string.IsNullOrWhiteSpace(assetId))
                return null;

            var parts = assetId.Split('/', 2);

            if (parts.Length != 2)
            {
                logger.Warn($"[ASSETLOADER] Invalid assetId format: '{assetId}'");
                return null;
            }

            return FindAsset(parts[0], parts[1]);
        }

        // ════════════════════════════════════════════════════════════
        // EXISTS
        // ════════════════════════════════════════════════════════════
        public bool Exists(string assetId)
        {
            return GetPath(assetId) != null;
        }

        // ════════════════════════════════════════════════════════════
        // PUBLIC ASSET RETRIEVAL METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Retrieves the file path of an audio asset.
        /// </summary>
        /// <param name="filename">The audio file name (e.g., "music.ogg").</param>
        /// <returns>The full path if found; otherwise, an empty string.</returns>
        public string? GetAudioPath(string filename)
            => GetPath($"audio/{filename}");

        /// <summary>
        /// Retrieves the file path of a model asset.
        /// </summary>
        /// <param name="filename">The model file name (e.g., "player.obj").</param>
        /// <returns>The full path if found; otherwise, an empty string.</returns>
        public string? GetModelPath(string filename)
            => GetPath($"models/{filename}");

        /// <summary>
        /// Retrieves the file path of a shader asset.
        /// </summary>
        /// <param name="filename">The shader file name (e.g., "basic.vert").</param>
        /// <returns>The full path if found; otherwise, an empty string.</returns>
        public string? GetShaderPath(string filename)
            => GetPath($"shaders/{filename}");

        /// <summary>
        /// Retrieves the file path of a texture asset.
        /// </summary>
        /// <param name="filename">The texture file name (e.g., "dirt.png").</param>
        /// <returns>The full path if found; otherwise, an empty string.</returns>
        public string? GetTexturePath(string filename)
            => GetPath($"textures/{filename}");

        // ═══ DEBUG FOR TEXTURE MANAGER
        public string GetTextureFolder(string relativePath)
        {
            return Path.Combine(AssetsRoot, BaseFolder, "textures", relativePath);
        }

        /// <summary>
        /// Clears the path cache, forcing fresh lookups on next request.
        /// </summary>
        /// <remarks>
        /// Call this after adding or removing asset files at runtime.
        /// </remarks>
        public void ClearCache()
        {
            PathCache.Clear();
            logger.Info("[ASSETLOADER] Cache cleared");
        }

        // ════════════════════════════════════════════════════════════
        // Find assets
        // ════════════════════════════════════════════════════════════
        private string? FindAsset(string subfolder, string filename)
        {
            // ═══ Cache check
            string cacheKey = $"{subfolder}/{filename}";
            if (PathCache.TryGetValue(cacheKey, out string? cachedPath))
            {
                return cachedPath;
            }

            string? result = null;

            // ═══ First search in modded (mods override base)
            string searchRoot = Path.Combine(AssetsRoot, "modded", subfolder);
            result = SearchInFolder(searchRoot, filename);

            if (result is not null)
            {
                logger.Info($"[ASSETLOADER] Found modded asset: {subfolder}/{filename}");
            }

            else
            {
                // ═══ Fallback to base
                searchRoot = Path.Combine(AssetsRoot, BaseFolder, subfolder);
                result = SearchInFolder(searchRoot, filename);

                if (result is not null)
                {
                    logger.Info($"[ASSETLOADER] Found base asset: {subfolder}/{filename}");
                }
            }

            if (result is null)
            {
                logger.Error($"[ASSETLOADER] Asset not found: {subfolder}/{filename}");
                return null;
            }

            // ═══ Save on Cache
            PathCache[cacheKey] = result;
            logger.Info($"[ASSETLOADER] Asset located: {result}");

            return result;
        }

        // ════════════════════════════════════════════════════════════
        // Search in folder
        // ════════════════════════════════════════════════════════════
        private string? SearchInFolder(string searchRoot, string filename)
        {
            if (!Directory.Exists(searchRoot))
            {
                return null;
            }

            // ═══ Recursive search in all subfolders
            return Directory.EnumerateFiles(searchRoot, filename, SearchOption.AllDirectories)
                            .FirstOrDefault();
        }
    }
}