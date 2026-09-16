namespace TKingEngine.Infrastructure.Configuration
{
    /// <summary>Format-neutral result produced by a configuration parser.</summary>
    public sealed record ConfigurationDocument(
        ConfigurationSource Source,
        ConfigurationTable Root);
}
