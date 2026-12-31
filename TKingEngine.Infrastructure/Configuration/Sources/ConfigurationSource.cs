namespace TKingEngine.Infrastructure.Configuration.Sources
{
    /// <summary>
    /// Identifies one external configuration file without assigning it a
    /// format or a domain meaning.
    /// </summary>
    public sealed record ConfigurationSource
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ConfigurationSource(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException(
                    "A configuration source path cannot be empty.",
                    nameof(path)
                    );

            Path = System.IO.Path.GetFullPath(path);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string Path { get; }
    }
}
