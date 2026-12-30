namespace TKingEngine.Infrastructure.Text.Configuration
{
    /// <summary>Represents a supported primitive configuration value.</summary>
    public sealed record ConfigurationScalar : ConfigurationValue
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ConfigurationScalar(object? Value)
        {
            if (Value is not null && !IsSupported(Value.GetType()))
                throw new ArgumentException(
                    $"Type '{Value.GetType().FullName}' is not a supported configuration scalar.",
                    nameof(Value)
                    );

            this.Value = Value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public object? Value { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALUE VALIDATION
        // ════════════════════════════════════════════════════════════════════════════════
        private static bool IsSupported(Type type)
            => type == typeof(string)
            || type == typeof(bool)
            || type == typeof(byte)
            || type == typeof(sbyte)
            || type == typeof(short)
            || type == typeof(ushort)
            || type == typeof(int)
            || type == typeof(uint)
            || type == typeof(long)
            || type == typeof(ulong)
            || type == typeof(float)
            || type == typeof(double)
            || type == typeof(decimal)
            || type == typeof(DateTime)
            || type == typeof(DateTimeOffset)
            || type == typeof(TimeSpan);
    }
}
