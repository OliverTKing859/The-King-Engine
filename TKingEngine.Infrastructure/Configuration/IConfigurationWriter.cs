using System.IO;

namespace TKingEngine.Infrastructure.Configuration
{
    /// <summary>Writes format-neutral configuration documents to a stream.</summary>
    public interface IConfigurationWriter
    {
        void Write(ConfigurationDocument document, Stream destination);
    }
}
