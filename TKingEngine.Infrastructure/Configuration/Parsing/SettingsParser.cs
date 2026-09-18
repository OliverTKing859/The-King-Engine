using System;
using System.IO;
using System.Text;
using TKingEngine.Infrastructure.Configuration.Discovery;
using TKingEngine.Infrastructure.Configuration.Formats.Toml;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Infrastructure.Configuration.Sources;

namespace TKingEngine.Infrastructure.Configuration.Parsing
{
    /// <summary>Converts loaded raw settings content into TKE's parsed data model.</summary>
    internal sealed class SettingsParser
    {
        private readonly TomlConfigurationParser parser = new();

        public ConfigurationDocument Parse(SettingsFile file, string rawContent)
        {
            ArgumentNullException.ThrowIfNull(file);
            ArgumentNullException.ThrowIfNull(rawContent);

            if (file.State != SettingsFileState.Loaded)
                throw new InvalidOperationException(
                    $"Settings file '{file.RelativePath}' must be loaded before parsing.");

            try
            {
                using var content = new MemoryStream(
                    Encoding.UTF8.GetBytes(rawContent),
                    writable: false);
                var source = new ConfigurationSource(file.FullPath);
                ConfigurationDocument document = parser.Parse(source, content);
                file.MarkParsed();
                return document;
            }
            catch (FormatException exception)
            {
                file.MarkInvalid();
                throw new SettingsParseException(file, exception);
            }
        }
    }
}
