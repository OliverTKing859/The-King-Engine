using TKingEngine.Infrastructure.Configuration.Sources;

namespace TKingEngine.Infrastructure.Text.Configuration
{
    /// <summary>Format-neutral result produced by a configuration parser.</summary>
    internal sealed record ConfigurationDocument(
        ConfigurationSource Source,
        ConfigurationTable Root);
}
