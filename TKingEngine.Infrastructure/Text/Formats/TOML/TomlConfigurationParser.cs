using Tomlyn;
using Tomlyn.Model;

using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;

namespace TKingEngine.Infrastructure.Text.Formats.TOML
{
    /// <summary>Converts TOML documents into the format-neutral configuration model.</summary>
    internal sealed class TomlConfigurationParser : IConfigurationParser
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // DOCUMENT PARSING
        // ════════════════════════════════════════════════════════════════════════════════
        public ConfigurationDocument Parse(ConfigurationSource source, Stream content)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(content);

            try
            {
                using var reader = new StreamReader(content, leaveOpen: true);

                string text = reader.ReadToEnd();

                TomlTable table = TomlSerializer.Deserialize<TomlTable>(text) ?? throw new FormatException(
                    "The TOML document did not produce a root table."
                    );

                return new ConfigurationDocument(source, ConvertTable(table));
            }

            catch (FormatException)
            {
                throw;
            }

            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                throw new FormatException(
                    $"Could not parse TOML configuration '{source.Path}'.",
                    exception
                    );
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TOML VALUE CONVERSION
        // ════════════════════════════════════════════════════════════════════════════════
        private static ConfigurationTable ConvertTable(TomlTable table)
        {
            var values = new Dictionary<string, ConfigurationValue>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, object> entry in table)
                values.Add(entry.Key, ConvertValue(entry.Value));

            return new ConfigurationTable(values);
        }

        private static ConfigurationValue ConvertValue(object? value)
            => value switch
            {
                TomlTable table => ConvertTable(table),
                TomlArray array => ConvertArray(array),
                _ => new ConfigurationScalar(value)
            };

        private static ConfigurationArray ConvertArray(TomlArray array)
        {
            var values = new List<ConfigurationValue>(array.Count);

            foreach (object? value in array)
                values.Add(ConvertValue(value));

            return new ConfigurationArray(values);
        }
    }
}
