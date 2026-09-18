using System;
using System.Collections.Generic;
using System.IO;
using Tomlyn;
using Tomlyn.Model;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Configuration.Writer;

namespace TKingEngine.Infrastructure.Configuration.Formats.Toml
{
    /// <summary>Writes the format-neutral configuration model as TOML.</summary>
    internal sealed class TomlConfigurationWriter : IConfigurationWriter
    {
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
                    exception);
            }
        }

        public void WriteToFile(ConfigurationDocument document, ConfigurationSource destination)
        {
            ArgumentNullException.ThrowIfNull(document);
            ArgumentNullException.ThrowIfNull(destination);

            string? directory = Path.GetDirectoryName(destination.Path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string temporaryPath = destination.Path + ".tmp";

            try
            {
                using (FileStream stream = File.Open(
                    temporaryPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None))
                {
                    Write(document, stream);
                }

                File.Move(temporaryPath, destination.Path, true);
            }
            catch (IOException)
            {
                TryDeleteTemporaryFile(temporaryPath);
                throw;
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                TryDeleteTemporaryFile(temporaryPath);
                throw new IOException(
                    $"Could not write TOML configuration '{destination.Path}'.",
                    exception);
            }
        }

        private static void TryDeleteTemporaryFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (IOException)
            {
                // Preserve the original write failure.
            }
        }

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
                ConfigurationTable table => ConvertTable(table),
                ConfigurationArray array => ConvertArray(array),
                _ => throw new FormatException(
                    $"Unsupported configuration value '{value.GetType().FullName}'.")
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
                null => throw new FormatException("TOML does not support null scalar values."),
                TimeSpan => throw new FormatException("TOML does not support TimeSpan scalar values."),
                _ => value
            };
    }
}
