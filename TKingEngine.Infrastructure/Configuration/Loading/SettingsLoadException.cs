using System;
using System.IO;
using TKingEngine.Infrastructure.Configuration.Discovery;

namespace TKingEngine.Infrastructure.Configuration.Loading
{
    /// <summary>Reports that a discovered settings file could not be read.</summary>
    internal sealed class SettingsLoadException : IOException
    {
        public SettingsLoadException(SettingsFile file, Exception innerException)
            : base(
                $"Could not load settings file '{file.RelativePath}'.",
                innerException)
        {
            File = file;
        }

        public SettingsFile File { get; }
    }
}
