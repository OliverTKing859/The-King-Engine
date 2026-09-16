using System.Collections.Generic;
using TKingEngine.Infrastructure.Configuration;
using TKingEngine.Infrastructure.Configuration.Models;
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
