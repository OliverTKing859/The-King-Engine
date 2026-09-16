using System;

namespace TKingEngine.Infrastructure.Configuration
{
    /// <summary>
    /// Identifies one external configuration file without assigning it a
    /// format or a domain meaning.
    /// </summary>
    public sealed record ConfigurationSource
    {
        public ConfigurationSource(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException(
                    "A configuration source path cannot be empty.",
                    nameof(path));

            Path = System.IO.Path.GetFullPath(path);
        }

        public string Path { get; }
    }
}
