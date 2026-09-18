using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TKingEngine.Infrastructure.Configuration.Discovery
{
    /// <summary>Discovers TOML files below one settings root without interpreting them.</summary>
    internal sealed class SettingsFileDiscovery
    {
        private static readonly StringComparer PathComparer =
            OperatingSystem.IsWindows()
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal;

        private readonly SettingsRoot root;

        public SettingsFileDiscovery(SettingsRoot root)
        {
            this.root = root ?? throw new ArgumentNullException(nameof(root));
        }

        /// <summary>Returns the current recursive TOML file set in relative-path order.</summary>
        public IReadOnlyList<SettingsFile> Discover()
        {
            try
            {
                var files = new Dictionary<string, SettingsFile>(PathComparer);

                foreach (string fullPath in Directory.EnumerateFiles(
                    root.Path,
                    "*.toml",
                    SearchOption.AllDirectories))
                {
                    if (!File.Exists(fullPath))
                        continue;

                    string relativePath = Path.GetRelativePath(root.Path, fullPath);
                    SettingsFile file;

                    try
                    {
                        file = new SettingsFile(root, relativePath);
                    }
                    catch (FileNotFoundException)
                    {
                        // The file may disappear between enumeration and metadata access.
                        continue;
                    }

                    files[file.FullPath] = file;
                }

                return files.Values
                    .OrderBy(file => file.RelativePath, PathComparer)
                    .ToArray();
            }
            catch (Exception exception) when (
                exception is IOException
                or UnauthorizedAccessException
                or DirectoryNotFoundException)
            {
                throw new IOException(
                    $"Could not discover settings files below '{root.Path}'.",
                    exception);
            }
        }
    }
}
