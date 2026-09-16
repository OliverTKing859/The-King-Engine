using System.Collections.Generic;
using TKingEngine.Infrastructure.Configuration;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Internal.Configuration;

namespace TKingEngine.Composition.Configuration.Adapter
{
    /// <summary>Converts infrastructure documents to the internal module handoff.</summary>
    internal static class ConfigurationDataAdapter
    {
        public static ConfigurationData? Convert(ConfigurationDocument? document)
            => document is null ? null : new ConfigurationData(ConvertTable(document.Root));

        public static ConfigurationData Empty()
            => new(new Dictionary<string, object?>(StringComparer.Ordinal));

        public static ConfigurationData FromGameConfiguration(
            TKingEngine.API.Core.Game.IGameConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            return new ConfigurationData(configuration.Values);
        }

        public static ConfigurationDocument ToDocument(
            ConfigurationSource source,
            ConfigurationData data)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(data);

            return new ConfigurationDocument(source, ToTable(data.Values));
        }

        private static ConfigurationTable ToTable(
            IReadOnlyDictionary<string, object?> values)
        {
            var converted = new Dictionary<string, ConfigurationValue>(StringComparer.Ordinal);

            foreach (var entry in values)
                converted.Add(entry.Key, ToValue(entry.Value));

            return new ConfigurationTable(converted);
        }

        private static ConfigurationValue ToValue(object? value)
            => value switch
            {
                IReadOnlyDictionary<string, object?> table => ToTable(table),
                IReadOnlyList<object?> array => new ConfigurationArray(
                    array.Select(ToValue).ToArray()),
                _ => new ConfigurationScalar(value)
            };

        private static IReadOnlyDictionary<string, object?> ConvertTable(ConfigurationTable table)
        {
            var values = new Dictionary<string, object?>(StringComparer.Ordinal);

            foreach (var entry in table.Values)
                values.Add(entry.Key, ConvertValue(entry.Value));

            return values;
        }

        private static object? ConvertValue(ConfigurationValue value)
            => value switch
            {
                ConfigurationScalar scalar => scalar.Value,
                ConfigurationTable table => ConvertTable(table),
                ConfigurationArray array => array.Values.Select(ConvertValue).ToArray(),
                _ => throw new InvalidOperationException(
                    $"Unsupported configuration value '{value.GetType().FullName}'.")
            };
    }
}
