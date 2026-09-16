using System.Collections.Generic;

namespace TKingEngine.Internal.Configuration
{
    /// <summary>Internal, format-neutral data handed from composition to modules.</summary>
    internal sealed class ConfigurationData
    {
        public ConfigurationData(IReadOnlyDictionary<string, object?> values)
        {
            Values = values ?? throw new ArgumentNullException(nameof(values));
        }

        public IReadOnlyDictionary<string, object?> Values { get; }
    }
}
