namespace TKingEngine.Infrastructure.Configuration.Sources
{
    /// <summary>Reads configuration sources directly from the file system.</summary>
    internal sealed class FileConfigurationSourceReader : IConfigurationSourceReader
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // SOURCE READING
        // ════════════════════════════════════════════════════════════════════════════════
        public Stream OpenRead(ConfigurationSource source)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (!File.Exists(source.Path))
                throw new FileNotFoundException(
                    $"Configuration source '{source.Path}' was not found.",
                    source.Path
                    );

            return File.Open(
                source.Path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read
                );
        }
    }
}
