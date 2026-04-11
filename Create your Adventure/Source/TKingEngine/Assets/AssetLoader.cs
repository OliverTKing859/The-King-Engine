using Create_your_Adventure.Source.DevDebug;
using System.Collections.Concurrent;

namespace Create_your_Adventure.Source.KingsEngine.Assets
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
    public static class AssetLoader
    {
        // ══════════════════════════════════════════════════
        // Folder path
        // ══════════════════════════════════════════════════
        private const string AssetsRoot = "assets";
        private const string BaseFolder = "base";

        // ══════════════════════════════════════════════════
        // Cache for quick Lookups
        // ══════════════════════════════════════════════════
        private static readonly ConcurrentDictionary<string, string> PathCache = new();

        // ══════════════════════════════════════════════════
        // Public asset retrieval methods
        // ══════════════════════════════════════════════════
        /// <summary>
        /// Retrieves the file path of an audio asset.
        /// </summary>
        /// <param name="filename">The audio file name (e.g., "music.ogg").</param>
        /// <returns>The full path if found; otherwise, an empty string.</returns>
        public static string GetAudioPath(string filename)
        {
            return FindAsset("audio", filename);
        }

        /// <summary>
        /// Retrieves the file path of a model asset.
        /// </summary>
        /// <param name="filename">The model file name (e.g., "player.obj").</param>
        /// <returns>The full path if found; otherwise, an empty string.</returns>
        public static string GetModelPath(string filename)
        {
            return FindAsset("models", filename);
        }

        /// <summary>
        /// Retrieves the file path of a shader asset.
        /// </summary>
        /// <param name="filename">The shader file name (e.g., "basic.vert").</param>
        /// <returns>The full path if found; otherwise, an empty string.</returns>
        public static string GetShaderPath(string filename)
        {
            return FindAsset("shaders", filename);
        }

        /// <summary>
        /// Retrieves the file path of a texture asset.
        /// </summary>
        /// <param name="filename">The texture file name (e.g., "dirt.png").</param>
        /// <returns>The full path if found; otherwise, an empty string.</returns>
        public static string GetTexturePath(string filename)
        {
            return FindAsset("textures", filename);
        }

        // ═══ DEBUG FOR TEXTURE MANAGER
        public static string GetTextureFolder(string relativePath)
        {
            return Path.Combine(AssetsRoot, BaseFolder, "textures", relativePath);
        }

        /// <summary>
        /// Clears the path cache, forcing fresh lookups on next request.
        /// </summary>
        /// <remarks>
        /// Call this after adding or removing asset files at runtime.
        /// </remarks>
        public static void ClearCache()
        {
            PathCache.Clear();
            Logger.Info("[ASSETLOADER] Cache cleared");
        }

        // ══════════════════════════════════════════════════
        // Find assets
        // ══════════════════════════════════════════════════
        private static string FindAsset(string subfolder, string filename)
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
                Logger.Info($"[ASSETLOADER] Found modded asset: {subfolder}/{filename}");
            }

            else
            {
                // ═══ Fallback to base
                searchRoot = Path.Combine(AssetsRoot, BaseFolder, subfolder);
                result = SearchInFolder(searchRoot, filename);

                if (result is not null)
                {
                    Logger.Info($"[ASSETLOADER] Found base asset: {subfolder}/{filename}");
                }
            }

            if (result is null)
            {
                Logger.Error($"[ASSETLOADER] Asset not found: {subfolder}/{filename}");
                return string.Empty;
            }

            // ═══ Save on Cache
            PathCache[cacheKey] = result;
            Logger.Info($"[ASSETLOADER] Asset located: {result}");

            return result;
        }

        // ══════════════════════════════════════════════════
        // Search in folder
        // ══════════════════════════════════════════════════
        private static string? SearchInFolder(string searchRoot, string filename)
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