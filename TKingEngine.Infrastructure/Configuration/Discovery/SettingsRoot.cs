using System;
using System.IO;

namespace TKingEngine.Infrastructure.Configuration.Discovery
{
    /// <summary>Identifies the single settings directory belonging to a project root.</summary>
    internal sealed class SettingsRoot
    {
        public SettingsRoot(string projectRootPath, string? settingsPath = null)
        {
            if (string.IsNullOrWhiteSpace(projectRootPath))
                throw new ArgumentException(
                    "The project root path cannot be empty.",
                    nameof(projectRootPath));

            ProjectRootPath = System.IO.Path.GetFullPath(projectRootPath);
            Path = settingsPath is null
                ? System.IO.Path.Combine(ProjectRootPath, "Config", "Settings")
                : System.IO.Path.GetFullPath(settingsPath);

            try
            {
                Directory.CreateDirectory(Path);
            }
            catch (Exception exception) when (
                exception is IOException
                or UnauthorizedAccessException
                or ArgumentException
                or NotSupportedException)
            {
                throw new IOException(
                    $"Could not create the settings root '{Path}'.",
                    exception);
            }
        }

        public string ProjectRootPath { get; }

        public string Path { get; }
    }
}
