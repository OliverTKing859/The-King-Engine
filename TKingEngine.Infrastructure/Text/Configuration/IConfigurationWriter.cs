using System.IO;
namespace TKingEngine.Infrastructure.Text.Configuration
{
    /// <summary>Writes format-neutral configuration documents to a stream.</summary>
    internal interface IConfigurationWriter
    {
        void Write(ConfigurationDocument document, Stream destination);
    }
}
