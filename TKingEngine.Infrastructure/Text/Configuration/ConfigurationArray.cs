namespace TKingEngine.Infrastructure.Text.Configuration
{
    /// <summary>Represents an ordered configuration array or list.</summary>
    public sealed record ConfigurationArray : ConfigurationValue
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ConfigurationArray(IReadOnlyList<ConfigurationValue> values)
        {
            ArgumentNullException.ThrowIfNull(values);

            Values = Array.AsReadOnly(values.ToArray());
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IReadOnlyList<ConfigurationValue> Values { get; }
    }
}
