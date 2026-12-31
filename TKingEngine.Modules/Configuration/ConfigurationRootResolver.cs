using System.Reflection;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

namespace TKingEngine.Modules.Configuration;

/// <summary>
///     Resolves the engine-owned and game-owned configuration folders for one composition.
/// </summary>
/// <remarks>
///     <para>
///         The search follows the same strategy as <c>AssetLoader</c>: probe the application
///         binary, the entry assembly and the executing assembly, then walk each probe upward.
///         A candidate is a folder named <c>options</c>, <c>Config</c> or <c>Options</c> that
///         contains <c>*.toml</c> files. Closer candidates win over distant ones.
///     </para>
///     <para>
///         Ownership is decided by origin:
///         <list type="bullet">
///             <item><description>Engine defaults come from the engine asset root (<c>engine-assets/options/</c>).</description></item>
///             <item><description>Game configuration comes from the game project folder.</description></item>
///             <item><description>Files named <c>Engine*</c> inside the game folder are game-side engine overrides.</description></item>
///         </list>
///     </para>
///     <para>
///         A missing game configuration is a warning, not a failure: a game may ship no
///         configuration files and still run on its own defaults. Equally ranked game folders
///         are ambiguous and reported as an error instead of being guessed.
///     </para>
/// </remarks>
public sealed class ConfigurationRootResolver
{
    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTANTS
    // ════════════════════════════════════════════════════════════════════════════════
    private const string EngineAssetFolder = "engine-assets";
    private const string OptionsFolderName = "options";
    private const string ConfigFolderName  = "Config";

    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly ILogger?              _logger;
    private readonly IReadOnlyList<string> _probePaths;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     Creates a resolver over the given probe directories.
    /// </summary>
    /// <param name="probePaths">Starting directories; defaults to the running application locations.</param>
    /// <param name="logger">Optional logger for discovery diagnostics.</param>
    public ConfigurationRootResolver(
        IEnumerable<string>? probePaths = null,
        ILogger?             logger      = null
        )
    {
        this._logger     = logger;
        this._probePaths = probePaths is null
            ? DefaultProbePaths()
            : probePaths.ToList();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ROOT RESOLUTION
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>Resolves both configuration roots from the probe chain.</summary>
    public ConfigurationRoots Resolve()
    {
        List<Candidate> candidates = ScanCandidates();

        string? engineRoot = SelectEngineRoot(candidates);
        string? gameRoot   = SelectGameRoot(candidates, _probePaths);

        _logger?.Info(
            LogCategory.Core,
            nameof(ConfigurationRootResolver),
            $"Configuration roots resolved: engine='{engineRoot ?? "<none>"}' | game='{gameRoot ?? "<none>"}' | shared={new ConfigurationRoots(engineRoot, gameRoot).IsSharedRoot}"
            );

        if (engineRoot is null)
            _logger?.Warn(
                LogCategory.Core,
                nameof(ConfigurationRootResolver),
                "No engine configuration was discovered. Engine defaults are unavailable. "
                + $"Probed: {string.Join(", ", _probePaths)}"
                );

        if (gameRoot is null)
            _logger?.Warn(
                LogCategory.Core,
                nameof(ConfigurationRootResolver),
                "No game-owned configuration was discovered. The game runs on its own defaults. "
                + $"Probed: {string.Join(", ", _probePaths)}"
                );

        return new ConfigurationRoots(engineRoot, gameRoot);
    }

    /// <summary>Resolves the roots from the running application's own directory chain.</summary>
    public static ConfigurationRoots ResolveDefault(ILogger? logger = null)
        => new ConfigurationRootResolver(null, logger).Resolve();

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private static IReadOnlyList<string> DefaultProbePaths()
    {
        List<string> probes = new() { AppContext.BaseDirectory };

        string? entryDirectory = Path.GetDirectoryName(Assembly.GetEntryAssembly()?.Location);
        if (!string.IsNullOrWhiteSpace(entryDirectory))
            probes.Add(entryDirectory);

        string? executingDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly()?.Location);
        if (!string.IsNullOrWhiteSpace(executingDirectory))
            probes.Add(executingDirectory);

        return probes;
    }

    private List<Candidate> ScanCandidates()
    {
        List<Candidate> candidates = [];

        for (int probeIndex = 0; probeIndex < _probePaths.Count; probeIndex++)
        {
            string? current = _probePaths[probeIndex];
            int depth = 0;

            while (!string.IsNullOrWhiteSpace(current))
            {
                foreach (string directory in EnumerateConfigurationFolders(current))
                {
                    (bool hasEngine, bool hasGame) = InspectContent(directory);
                    if (!hasEngine && !hasGame)
                        continue;

                    candidates.Add(new Candidate(
                        directory,
                        depth,
                        probeIndex,
                        hasEngine,
                        hasGame,
                        IsBelowEngineAssetRoot(directory),
                        HasProjectMarker(current)
                        )
                    );
                }

                current = Directory.GetParent(current)?.FullName;
                depth++;
            }
        }

        return candidates
            .OrderBy(static candidate => candidate.Depth)
            .ThenBy(static candidate => candidate.ProbeIndex)
            .ToList();
    }

    private static string? SelectEngineRoot(List<Candidate> candidates)
    {
        // ═══ The engine asset root is the authoritative location for engine defaults.
        string? engineAssetRoot = candidates
            .Where(static candidate => candidate.IsBelowEngineAssetRoot && candidate.HasEngineContent)
            .Select(static candidate => candidate.ConfigurationDirectory)
            .FirstOrDefault();

        if (engineAssetRoot is not null)
            return engineAssetRoot;

        return candidates
            .Where(static candidate => candidate.HasEngineContent)
            .Select(static candidate => candidate.ConfigurationDirectory)
            .FirstOrDefault();
    }

    private static string? SelectGameRoot(
        List<Candidate>         candidates,
        IReadOnlyList<string>   probePaths
        )
    {
        List<Candidate> owned = candidates
            .Where(static candidate => candidate.HasGameContent)
            .ToList();

        if (owned.Count == 0)
            return null;

        // ═══ A game project folder wins over a merged build output folder, so development
        // ═══ persistence keeps writing into the game project instead of the binary directory.
        List<Candidate> preferred = owned
            .Where(static candidate => candidate.HasProjectMarker)
            .ToList();

        if (preferred.Count == 0)
            preferred = owned;

        int shallowestDepth = preferred.Min(static candidate => candidate.Depth);

        List<string> tied = preferred
            .Where(candidate => candidate.Depth == shallowestDepth)
            .Select(static candidate => candidate.ConfigurationDirectory)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (tied.Count > 1)
            throw new InvalidOperationException(
                "The game configuration root is ambiguous. Multiple equally ranked game-owned "
                + $"configuration folders were found: {string.Join(", ", tied)}. "
                + $"Probed: {string.Join(", ", probePaths)}."
                );

        return tied[0];
    }

    private static IEnumerable<string> EnumerateConfigurationFolders(string directory)
    {
        foreach (string subdirectory in EnumerateDirectSubdirectories(directory))
        {
            string name = Path.GetFileName(subdirectory);
            if (name.Equals(OptionsFolderName, StringComparison.OrdinalIgnoreCase)
                || name.Equals(ConfigFolderName, StringComparison.OrdinalIgnoreCase))
            {
                yield return subdirectory;
            }

            else if (name.Equals(EngineAssetFolder, StringComparison.OrdinalIgnoreCase))
            {
                // ═══ Engine defaults live below the engine asset root: engine-assets/options/.
                foreach (string nested in EnumerateDirectSubdirectories(subdirectory))
                {
                    string nestedName = Path.GetFileName(nested);
                    if (nestedName.Equals(OptionsFolderName, StringComparison.OrdinalIgnoreCase)
                        || nestedName.Equals(ConfigFolderName, StringComparison.OrdinalIgnoreCase))
                    {
                        yield return nested;
                    }
                }
            }
        }
    }

    private static IEnumerable<string> EnumerateDirectSubdirectories(string directory)
    {
        string[] subdirectories;
        try
        {
            subdirectories = Directory.GetDirectories(directory);
        }

        catch (Exception)
        {
            yield break;
        }

        foreach (string subdirectory in subdirectories)
            yield return subdirectory;
    }

    private static (bool HasEngineContent, bool HasGameContent) InspectContent(string configurationDirectory)
    {
        bool belowEngineAssetRoot = IsBelowEngineAssetRoot(configurationDirectory);
        bool hasEngine = false;
        bool hasGame   = false;

        try
        {
            foreach (string file in Directory.EnumerateFiles(
                         configurationDirectory,
                         "*.toml",
                         SearchOption.AllDirectories
                         )
                )
            {
                // ═══ Ownership comes from the folder: everything below the engine asset root is
                // ═══ engine content. Outside it, files named Engine* are engine-side overrides,
                // ═══ and the folder itself is game-side input.
                if (belowEngineAssetRoot || IsEngineOwnedFile(Path.GetFileName(file)))
                    hasEngine = true;

                if (!belowEngineAssetRoot)
                    hasGame = true;
            }
        }

        catch (Exception)
        {
            return (false, false);
        }

        return (hasEngine, hasGame);
    }

    private static bool IsEngineOwnedFile(string fileName)
        => fileName.StartsWith("Engine", StringComparison.OrdinalIgnoreCase);

    private static bool IsBelowEngineAssetRoot(string configurationDirectory)
        => configurationDirectory
            .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(static segment => segment.Equals(EngineAssetFolder, StringComparison.OrdinalIgnoreCase));

    private static bool HasProjectMarker(string directory)
    {
        try
        {
            return Directory.GetFiles(directory, "*.csproj").Length > 0;
        }

        catch (Exception)
        {
            return false;
        }
    }

    private sealed record Candidate(
        string ConfigurationDirectory,
        int    Depth,
        int    ProbeIndex,
        bool   HasEngineContent,
        bool   HasGameContent,
        bool   IsBelowEngineAssetRoot,
        bool   HasProjectMarker
        );
}
