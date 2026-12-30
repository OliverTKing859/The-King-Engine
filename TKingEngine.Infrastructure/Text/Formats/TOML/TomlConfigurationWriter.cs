using Tomlyn;
using Tomlyn.Model;

using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;

namespace TKingEngine.Infrastructure.Text.Formats.TOML
{
    /// <summary>Writes the format-neutral configuration model as TOML.</summary>
    public sealed class TomlConfigurationWriter : IConfigurationWriter
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // DOCUMENT WRITING
        // ════════════════════════════════════════════════════════════════════════════════
        public void Write(ConfigurationDocument document, Stream destination)
        {
            ArgumentNullException.ThrowIfNull(document);
            ArgumentNullException.ThrowIfNull(destination);

            try
            {
                TomlTable table = ConvertTable(document.Root);
                using var writer = new StreamWriter(destination, leaveOpen: true);
                writer.Write(TomlSerializer.Serialize(table));
                writer.Flush();
            }

            catch (FormatException)
            {
                throw;
            }

            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                throw new IOException(
                    $"Could not write TOML configuration '{document.Source.Path}'.",
                    exception
                    );
            }
        }

        public void WriteToFile(ConfigurationDocument document, ConfigurationSource destination)
        {
            ArgumentNullException.ThrowIfNull(document);
            ArgumentNullException.ThrowIfNull(destination);

            new ConfigurationDocumentFileWriter().WriteToFile(
                document,
                destination,
                this
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TOML VALUE CONVERSION
        // ════════════════════════════════════════════════════════════════════════════════
        private static TomlTable ConvertTable(ConfigurationTable table)
        {
            var result = new TomlTable();

            foreach (KeyValuePair<string, ConfigurationValue> entry in table.Values)
                result.Add(entry.Key, ConvertValue(entry.Value));

            return result;
        }

        private static object ConvertValue(ConfigurationValue value)
            => value switch
            {
                ConfigurationScalar scalar => ConvertScalar(scalar.Value),
                ConfigurationTable  table  => ConvertTable(table),
                ConfigurationArray  array  => ConvertArray(array),
                _ => throw new FormatException(
                    $"Unsupported configuration value '{value.GetType().FullName}'."
                    )
            };

        private static TomlArray ConvertArray(ConfigurationArray array)
        {
            var result = new TomlArray(array.Values.Count);

            foreach (ConfigurationValue value in array.Values)
                result.Add(ConvertValue(value));

            return result;
        }

        private static object ConvertScalar(object? value)
            => value switch
            {
                null     => throw new FormatException(
                    "TOML does not support null scalar values."
                    ),
                TimeSpan => throw new FormatException(
                    "TOML does not support TimeSpan scalar values."
                    ),
                _        => value
            };
    }
}
