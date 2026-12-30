using System.Globalization;

using TKingEngine.API.Core.Game;

namespace TKingEngine.Internal.Configuration
{
    /// <summary>Internal, format-neutral data handed from composition to modules.</summary>
    public sealed class ConfigurationData : IGameConfiguration
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IReadOnlyDictionary<string, object?> Values { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ConfigurationData(IReadOnlyDictionary<string, object?> values)
        {
            Values = values ?? throw new ArgumentNullException(nameof(values));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIGURATION ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        public bool TryGet<T>(
            string section,
            string key,
            out T  value
            )
        {
            value = default!;

            if (!TryGetValue(
                Values,
                section,
                out object? sectionValue
                )
                || sectionValue is not IReadOnlyDictionary<string, object?> sectionValues
                || !TryGetValue(
                    sectionValues,
                    key,
                    out object? rawValue
                    )
                || rawValue is null)

                return false;

            if (rawValue is T typedValue)
            {
                value = typedValue;

                return true;
            }

            try
            {
                value = (T)Convert.ChangeType(
                    rawValue,
                    typeof(T),
                    CultureInfo.InvariantCulture
                    );

                return true;
            }

            catch (Exception) when (rawValue is IConvertible)
            {
                return false;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private static bool TryGetValue(
            IReadOnlyDictionary<string, object?> values,
            string                               key,
            out object?                          value
            )
        {
            if (values.TryGetValue(key, out value))
                return true;

            foreach (KeyValuePair<string, object?> entry in values)
            {
                if (string.Equals(
                    entry.Key,
                    key,
                    StringComparison.OrdinalIgnoreCase
                    )
                    )
                {
                    value = entry.Value;

                    return true;
                }
            }

            value = null;

            return false;
        }
    }
}
