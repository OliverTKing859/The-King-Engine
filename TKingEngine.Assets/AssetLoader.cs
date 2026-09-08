using System.Collections.Concurrent;
using System.Reflection;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Shader.Stage;
using TKingEngine.Internal.Graphics.Shader;

namespace TKingEngine.Assets
{
    /// <summary>
    ///     Löst physische Spiel-Assets über den erkannten Asset-Root auf.
    /// </summary>
    public sealed class AssetLoader
    {
        private const string AssetsRootFolder = "assets";
        private const string BaseFolder       = "base";
        private const string ModdedFolder     = "modded";
        private const string ShaderFolder     = "shaders";

        private readonly ConcurrentDictionary<string, string> pathCache = new(StringComparer.OrdinalIgnoreCase);
        private readonly ILogger logger;
        private readonly string[] assetRoots;

        public string AssetRootPath { get; }

        public AssetLoader(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;

            assetRoots = ResolveAssetRoots();
            AssetRootPath = assetRoots[0];
        }

        public ShaderBinary LoadShader(
            string      name,
            ShaderStage stage,
            string      entryPoint = "main")
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Shader name cannot be null or whitespace.", nameof(name));

            string shaderFileName = $"{name}{GetShaderStageSuffix(stage)}.spv";
            string shaderPath = ResolveAssetPath(ShaderFolder, shaderFileName)
                ?? throw new FileNotFoundException(
                    $"Shader asset '{name}' for stage '{stage}' was not found below '{AssetRootPath}'.",
                    shaderFileName
                );

            byte[] spirv = File.ReadAllBytes(shaderPath);

            logger.Info(
                LogCategory.Root,
                nameof(AssetLoader),
                $"Resolved shader '{name}' ({stage}) from '{shaderPath}'."
            );

            return new ShaderBinary(
                stage,
                spirv,
                name,
                entryPoint
            );
        }

        internal string? ResolveAssetPath(string subfolder, string fileName)
        {
            if (string.IsNullOrWhiteSpace(subfolder))
                throw new ArgumentException("Asset subfolder cannot be null or whitespace.", nameof(subfolder));

            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("Asset file name cannot be null or whitespace.", nameof(fileName));

            string cacheKey = $"{subfolder}/{fileName}";

            if (pathCache.TryGetValue(cacheKey, out string? cachedPath))
                return cachedPath;

            string? resolvedPath = null;

            foreach (string assetRoot in assetRoots)
            {
                resolvedPath = SearchInFolder(Path.Combine(assetRoot, ModdedFolder, subfolder), fileName)
                            ?? SearchInFolder(Path.Combine(assetRoot, BaseFolder, subfolder), fileName);

                if (resolvedPath is not null)
                    break;
            }

            if (resolvedPath is not null)
                pathCache[cacheKey] = resolvedPath;

            return resolvedPath;
        }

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

        private static string? SearchInFolder(string searchRoot, string fileName)
        {
            if (!Directory.Exists(searchRoot))
                return null;

            return Directory
                .EnumerateFiles(searchRoot, fileName, SearchOption.AllDirectories)
                .FirstOrDefault();
        }

        private static string GetShaderStageSuffix(ShaderStage stage)
            => stage switch
            {
                ShaderStage.Vertex   => ".vert",
                ShaderStage.Fragment => ".frag",
                ShaderStage.Compute  => ".comp",
                _ => throw new NotSupportedException($"Shader stage '{stage}' is not supported by the asset loader.")
            };
    }
}
