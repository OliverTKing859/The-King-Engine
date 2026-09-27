using System.IO;
using TKingEngine.Infrastructure.Configuration.Sources;

namespace TKingEngine.Infrastructure.Text.Configuration
{
    /// <summary>
    /// Converts one source stream into format-neutral configuration data.
    /// </summary>
    /// <remarks>
    /// Implementations are format-specific and live outside this neutral
    /// namespace. The parser produces only the neutral document model.
    /// </remarks>
    internal interface IConfigurationParser
    {
        ConfigurationDocument Parse(ConfigurationSource source, Stream content);
    }
}
