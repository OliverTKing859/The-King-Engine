using System.IO;

namespace TKingEngine.Infrastructure.Configuration
{
    /// <summary>
    /// Converts one source stream into format-neutral configuration data.
    /// </summary>
    /// <remarks>
    /// Implementations are format-specific and are intentionally outside the
    /// loader. Phase 3 provides this boundary only; no parser is shipped yet.
    /// </remarks>
    public interface IConfigurationParser
    {
        ConfigurationDocument Parse(ConfigurationSource source, Stream content);
    }
}
