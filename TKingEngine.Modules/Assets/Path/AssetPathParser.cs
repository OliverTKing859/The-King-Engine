namespace TKingEngine.Modules.Assets.Parsing
{
    /// <summary>
    ///     Parses and validates asset path strings, distinguishing between explicit
    ///     mount-prefixed paths (<c>engine://shaders/foo.vert</c>, <c>game://textures/bar.png</c>)
    ///     and legacy relative paths (<c>shaders/foo.vert</c>).
    /// </summary>
    internal static class AssetPathParser
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Separator between a mount identifier and the relative path.</summary>
        internal const string MountSeparator = "://";

        // ════════════════════════════════════════════════════════════════════════════════
        // PARSING
        // ════════════════════════════════════════════════════════════════════════════════
        public static (string? mountId, string relativePath) Parse(string path)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);

            int separatorIndex = path.IndexOf(MountSeparator, StringComparison.Ordinal);

            if (separatorIndex < 0)
            {
                string normalized = NormalizeRelativePath(path);
                ValidateRelativePath(normalized, path);
                return (null, normalized);
            }

            string mountId      = path[..separatorIndex];
            string relativePart = path[(separatorIndex + MountSeparator.Length)..];

            ValidateMountId(mountId, path);
            string normalizedRelative = NormalizeRelativePath(relativePart);
            ValidateRelativePath(normalizedRelative, path);

            return (mountId, normalizedRelative);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CACHE KEY
        // ════════════════════════════════════════════════════════════════════════════════
        public static string ToCacheKey(string? mountId, string relativePath)
            => mountId is null ? relativePath : $"{mountId}{MountSeparator}{relativePath}";

        // ════════════════════════════════════════════════════════════════════════════════
        // NORMALISATION
        // ════════════════════════════════════════════════════════════════════════════════
        internal static string NormalizeRelativePath(string path)
            => path
                .Replace(System.IO.Path.DirectorySeparatorChar, '/')
                .Replace(System.IO.Path.AltDirectorySeparatorChar, '/')
                .TrimStart('/');

        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATION HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private static void ValidateMountId(string mountId, string fullPath)
        {
            if (string.IsNullOrWhiteSpace(mountId))
                throw new ArgumentException(
                    $"The asset path '{fullPath}' contains an empty mount identifier.",
                    "path");

            foreach (char c in mountId)
            {
                if (!char.IsLetterOrDigit(c) && c != '-' && c != '_')
                    throw new ArgumentException(
                        $"The asset path '{fullPath}' contains an invalid mount identifier '{mountId}'. " +
                        "Mount identifiers must use only letters, digits, hyphens, or underscores.",
                        "path");
            }
        }

        private static void ValidateRelativePath(string normalizedPath, string originalPath)
        {
            if (string.IsNullOrWhiteSpace(normalizedPath))
                throw new ArgumentException(
                    $"The asset path '{originalPath}' has an empty relative component.",
                    "path");

            if (normalizedPath.Contains(':'))
                throw new ArgumentException(
                    $"The asset path '{originalPath}' contains an illegal colon character " +
                    "in the relative path component.",
                    "path");

            foreach (string segment in normalizedPath.Split('/'))
            {
                if (segment == "..")
                    throw new ArgumentException(
                        $"The asset path '{originalPath}' contains illegal directory traversal '..'.",
                        "path");
            }
        }
    }
}
