using System.IO;

namespace TKingEngine.Infrastructure.Configuration.Sources
{
    /// <summary>Provides readable content for one external configuration source.</summary>
    internal interface IConfigurationSourceReader
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // SOURCE READING
        // ════════════════════════════════════════════════════════════════════════════════
        Stream OpenRead(ConfigurationSource source);
    }
}
