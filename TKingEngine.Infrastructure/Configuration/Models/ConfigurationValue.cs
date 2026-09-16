using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections.ObjectModel;

namespace TKingEngine.Infrastructure.Configuration.Models
{
    /// <summary>Format-neutral value used by parsed configuration documents.</summary>
    internal abstract record ConfigurationValue;

    /// <summary>Represents a supported primitive configuration value.</summary>
    internal sealed record ConfigurationScalar : ConfigurationValue
    {
        public ConfigurationScalar(object? Value)
        {
            if (Value is not null && !IsSupported(Value.GetType()))
                throw new ArgumentException(
                    $"Type '{Value.GetType().FullName}' is not a supported configuration scalar.",
                    nameof(Value));

            this.Value = Value;
        }

        public object? Value { get; }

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

    /// <summary>Represents a nested configuration section.</summary>
    internal sealed record ConfigurationTable : ConfigurationValue
    {
        public ConfigurationTable(IReadOnlyDictionary<string, ConfigurationValue> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            Values = new ReadOnlyDictionary<string, ConfigurationValue>(
                new Dictionary<string, ConfigurationValue>(values));
        }

        public IReadOnlyDictionary<string, ConfigurationValue> Values { get; }
    }

    /// <summary>Represents an ordered configuration array or list.</summary>
    internal sealed record ConfigurationArray : ConfigurationValue
    {
        public ConfigurationArray(IReadOnlyList<ConfigurationValue> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            Values = Array.AsReadOnly(values.ToArray());
        }

        public IReadOnlyList<ConfigurationValue> Values { get; }
    }
}
