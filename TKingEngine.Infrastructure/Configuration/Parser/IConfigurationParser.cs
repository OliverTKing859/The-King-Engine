using System.IO;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Infrastructure.Configuration.Sources;

namespace TKingEngine.Infrastructure.Configuration.Parser
{
    /// <summary>
    /// Converts one source stream into format-neutral configuration data.
    /// </summary>
    /// <remarks>
    /// Implementations are format-specific and are intentionally outside the
    /// loader. Phase 3 provides this boundary only; no parser is shipped yet.
    /// </remarks>
    internal interface IConfigurationParser
    {
        ConfigurationDocument Parse(ConfigurationSource source, Stream content);
    }
}
