using System;
using TKingEngine.Infrastructure.Configuration.Models;

namespace TKingEngine.Composition.Configuration.Mapping
{
    /// <summary>Reports a TOML-to-typed-settings mapping failure.</summary>
    internal sealed class SettingsMappingException : FormatException
    {
        public SettingsMappingException(
            ConfigurationDocument document,
            string section,
            string key,
            object? value,
            Type expectedType,
            Exception? innerException = null)
            : base(
                $"Could not map settings '{document.Source.Path}', "
                + $"section '{section}', key '{key}', value '{value ?? "null"}' "
                + $"to '{expectedType.Name}'.",
                innerException)
        {
            Document = document;
            Section = section;
            Key = key;
            Value = value;
            ExpectedType = expectedType;
        }

        public ConfigurationDocument Document { get; }

        public string Section { get; }

        public string Key { get; }

        public object? Value { get; }

        public Type ExpectedType { get; }
    }
}
