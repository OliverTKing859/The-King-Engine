using System;
using TKingEngine.Infrastructure.Configuration.Discovery;

namespace TKingEngine.Infrastructure.Configuration.Parsing
{
    /// <summary>Reports that loaded settings content is not valid TOML syntax.</summary>
    internal sealed class SettingsParseException : FormatException
    {
        public SettingsParseException(SettingsFile file, Exception innerException)
            : base(
                $"Could not parse settings file '{file.RelativePath}'.",
                innerException)
        {
            File = file;
        }

        public SettingsFile File { get; }
    }
}
