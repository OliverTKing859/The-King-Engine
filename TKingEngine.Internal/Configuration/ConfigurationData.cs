using System.Collections.Generic;
using System.Globalization;
using TKingEngine.API.Core.Game;

namespace TKingEngine.Internal.Configuration
{
    /// <summary>Internal, format-neutral data handed from composition to modules.</summary>
    internal sealed class ConfigurationData : IGameConfiguration
    {
        public ConfigurationData(IReadOnlyDictionary<string, object?> values)
        {
            Values = values ?? throw new ArgumentNullException(nameof(values));
        }

        public IReadOnlyDictionary<string, object?> Values { get; }

        public bool TryGet<T>(string section, string key, out T value)
        {
            value = default!;

            if (!Values.TryGetValue(section, out object? sectionValue)
                || sectionValue is not IReadOnlyDictionary<string, object?> sectionValues
                || !sectionValues.TryGetValue(key, out object? rawValue)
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
                    CultureInfo.InvariantCulture);
                return true;
            }
            catch (Exception) when (rawValue is IConvertible)
            {
                return false;
            }
        }
    }
}
