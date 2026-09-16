using System.IO;

namespace TKingEngine.Infrastructure.Configuration
{
    /// <summary>Provides readable content for one external configuration source.</summary>
    public interface IConfigurationSourceReader
    {
        Stream OpenRead(ConfigurationSource source);
    }
}
