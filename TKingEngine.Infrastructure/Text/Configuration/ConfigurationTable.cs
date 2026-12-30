using System.Collections.ObjectModel;

namespace TKingEngine.Infrastructure.Text.Configuration
{
    /// <summary>Represents a nested configuration section.</summary>
    public sealed record ConfigurationTable : ConfigurationValue
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ConfigurationTable(IReadOnlyDictionary<string, ConfigurationValue> values)
        {
            ArgumentNullException.ThrowIfNull(values);

            Values = new ReadOnlyDictionary<string, ConfigurationValue>(
                new Dictionary<string, ConfigurationValue>(values)
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IReadOnlyDictionary<string, ConfigurationValue> Values { get; }
    }
}
