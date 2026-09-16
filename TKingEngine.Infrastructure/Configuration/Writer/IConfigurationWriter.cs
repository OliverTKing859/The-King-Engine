using System.IO;
using TKingEngine.Infrastructure.Configuration.Models;

namespace TKingEngine.Infrastructure.Configuration.Writer
{
    /// <summary>Writes format-neutral configuration documents to a stream.</summary>
    internal interface IConfigurationWriter
    {
        void Write(ConfigurationDocument document, Stream destination);
    }
}
