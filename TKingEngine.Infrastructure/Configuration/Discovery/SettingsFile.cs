using System;
using System.IO;

namespace TKingEngine.Infrastructure.Configuration.Discovery
{
    /// <summary>Stable identity, metadata, and lifecycle state for one settings file.</summary>
    internal sealed class SettingsFile
    {
        private static readonly StringComparer IdentityComparer =
            OperatingSystem.IsWindows()
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal;

        public SettingsFile(SettingsRoot root, string relativePath)
        {
            ArgumentNullException.ThrowIfNull(root);

            if (string.IsNullOrWhiteSpace(relativePath))
                throw new ArgumentException(
                    "The relative settings file path cannot be empty.",
                    nameof(relativePath));

            if (System.IO.Path.IsPathRooted(relativePath))
                throw new ArgumentException(
                    "A settings file path must be relative to the settings root.",
                    nameof(relativePath));

            RootPath = root.Path;
            string normalizedRelativePath = NormalizeRelativePath(relativePath);
            FullPath = System.IO.Path.GetFullPath(
                System.IO.Path.Combine(RootPath, normalizedRelativePath));

            string rootPrefix = RootPath.EndsWith(
                System.IO.Path.DirectorySeparatorChar)
                ? RootPath
                : RootPath + System.IO.Path.DirectorySeparatorChar;

            if (!FullPath.StartsWith(
                    rootPrefix,
                    OperatingSystem.IsWindows()
                        ? StringComparison.OrdinalIgnoreCase
                        : StringComparison.Ordinal))
                throw new ArgumentException(
                    "A settings file path must remain below the settings root.",
                    nameof(relativePath));

            RelativePath = System.IO.Path.GetRelativePath(RootPath, FullPath);

            if (!File.Exists(FullPath))
                throw new FileNotFoundException(
                    $"The settings file '{FullPath}' was not found.",
                    FullPath);

            LastKnownWrite = File.GetLastWriteTimeUtc(FullPath);
            State = SettingsFileState.Discovered;
        }

        public string RootPath { get; }

        public string RelativePath { get; }

        /// <summary>Gets the normalized identity relative to the settings root.</summary>
        public string Identity => RelativePath;

        public string FullPath { get; }

        /// <summary>Gets the file name derived from <see cref="RelativePath"/>.</summary>
        public string FileName => System.IO.Path.GetFileName(RelativePath);

        /// <summary>
        /// Gets the last known UTC file-system write time observed for this file.
        /// This is metadata, not proof that the file contents changed.
        /// </summary>
        public DateTime LastKnownWrite { get; private set; }

        public SettingsFileState State { get; private set; }

        internal void MarkLoaded()
            => Transition(SettingsFileState.Loaded);

        internal void MarkParsed()
            => Transition(SettingsFileState.Parsed);

        internal void MarkValid()
            => Transition(SettingsFileState.Valid);

        internal void MarkInvalid()
            => Transition(SettingsFileState.Invalid);

        internal void MarkRemoved()
            => State = SettingsFileState.Removed;

        internal void RefreshLastKnownWrite()
        {
            if (!File.Exists(FullPath))
            {
                MarkRemoved();
                return;
            }

            LastKnownWrite = File.GetLastWriteTimeUtc(FullPath);
        }

        public override bool Equals(object? obj)
            => obj is SettingsFile other
                && IdentityComparer.Equals(FullPath, other.FullPath);

        public override int GetHashCode()
            => IdentityComparer.GetHashCode(FullPath);

        private void Transition(SettingsFileState next)
        {
            if (State == SettingsFileState.Removed)
                throw new InvalidOperationException(
                    "A removed settings file cannot resume processing.");

            bool allowed = next switch
            {
                SettingsFileState.Loaded => State == SettingsFileState.Discovered,
                SettingsFileState.Parsed => State == SettingsFileState.Loaded,
                SettingsFileState.Valid => State == SettingsFileState.Parsed,
                SettingsFileState.Invalid => State is
                    SettingsFileState.Discovered
                    or SettingsFileState.Loaded
                    or SettingsFileState.Parsed,
                _ => false
            };

            if (!allowed)
                throw new InvalidOperationException(
                    $"Cannot transition settings file from '{State}' to '{next}'.");

            State = next;
        }

        private static string NormalizeRelativePath(string path)
        {
            string normalized = path.Replace(
                System.IO.Path.AltDirectorySeparatorChar,
                System.IO.Path.DirectorySeparatorChar);

            return normalized.TrimStart(
                System.IO.Path.DirectorySeparatorChar,
                System.IO.Path.AltDirectorySeparatorChar);
        }
    }
}
