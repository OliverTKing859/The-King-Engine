namespace TKingEngine.Composition.Modules.Contracts.Configuration;

/// <summary>
///     Configuration directories resolved for one engine composition.
/// </summary>
/// <remarks>
///     <para>
///         Each value points at a configuration folder (<c>options/</c>, <c>Config/</c> or
///         <c>Options/</c>), not at a project folder. A value is <c>null</c> when that kind of
///         configuration is not present.
///     </para>
///     <para>
///         Engine defaults live below the engine asset root (<c>engine-assets/options/</c>).
///         Game configuration lives in the game project folder. The folder decides the owner,
///         the file name describes the role (<c>EngineConfigDefault</c>,
///         <c>EngineSettingsDefault</c>, <c>GameConfig</c>, <c>GameSettings</c>,
///         <c>EngineConfigOverride</c>, <c>EngineSettingsOverride</c>). When a legacy layout
///         merges both folders into one, files named <c>Engine*</c> are treated as engine-side
///         content and load before the game files.
///     </para>
/// </remarks>
internal sealed record ConfigurationRoots(
    string? EngineConfigurationRoot,
    string? GameConfigurationRoot)
{
    /// <summary>True when engine and game configuration resolve to the same folder.</summary>
    public bool IsSharedRoot
        => EngineConfigurationRoot is not null
        && GameConfigurationRoot is not null
        && string.Equals(
            EngineConfigurationRoot,
            GameConfigurationRoot,
            StringComparison.OrdinalIgnoreCase);
}
