using System;
using System.Collections.Concurrent;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using TKingEngine.Infrastructure.Configuration.Discovery;

namespace TKingEngine.Root.Engine.Composition.Reload
{
    /// <summary>Tracks recent writer output so its watcher notification is not reloaded.</summary>
    internal sealed class SettingsWriteOriginTracker
    {
        private readonly SettingsRoot root;
        private readonly ConcurrentDictionary<string, ExpectedWrite> expected = new(
            StringComparer.OrdinalIgnoreCase);

        public SettingsWriteOriginTracker(SettingsRoot root)
        {
            this.root = root ?? throw new ArgumentNullException(nameof(root));
        }

        public void RegisterOwnWrite(string relativePath)
        {
            string fullPath = Path.Combine(root.Path, relativePath);
            if (!File.Exists(fullPath))
                return;

            RegisterExpectedWrite(relativePath, ComputeHash(fullPath));
        }

        public void RegisterExpectedWrite(string relativePath, string contentHash)
        {
            expected[relativePath] = new ExpectedWrite(
                contentHash,
                DateTime.UtcNow + TimeSpan.FromSeconds(2));
        }

        public void CancelExpectedWrite(string relativePath)
            => expected.TryRemove(relativePath, out _);

        public bool IsOwnWrite(string relativePath)
        {
            if (!expected.TryGetValue(relativePath, out ExpectedWrite? item))
                return false;

            if (DateTime.UtcNow > item.ExpiresAt)
            {
                expected.TryRemove(relativePath, out _);
                return false;
            }

            string fullPath = Path.Combine(root.Path, relativePath);
            if (!File.Exists(fullPath))
                return false;

            if (string.Equals(item.Hash, ComputeHash(fullPath), StringComparison.Ordinal))
                return true;

            expected.TryRemove(relativePath, out _);
            return false;
        }

        private static string ComputeHash(string path)
        {
            using FileStream stream = File.Open(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            return Convert.ToHexString(SHA256.HashData(stream));
        }

        public static string ComputeContentHash(string content)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

        private sealed record ExpectedWrite(string Hash, DateTime ExpiresAt);
    }
}
