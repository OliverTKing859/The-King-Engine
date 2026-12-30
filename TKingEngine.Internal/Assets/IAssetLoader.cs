using TKingEngine.Internal.Composition;

namespace TKingEngine.Internal.Assets
{
    [ModuleContractPolicy("Assets", "Shader", "Texture", "Composition")]
    public interface IAssetLoader
    {
        string? ResolveAssetPath(string path);

        byte[]  LoadBinaryAsset(string path);

        string LoadTextAsset(string path);

        /// <summary>Removes the cached physical path for <paramref name="path"/> so the next
        /// resolution re-reads from disk. No-op for unknown or invalid paths.</summary>
        void ClearCachedPath(string path);

        /// <summary>Reverse-resolves a canonical physical path back to the logical cache key
        /// (e.g., <c>engine://shaders/imgui/imgui.vert</c>) that was stored when the asset was
        /// first loaded. Returns <c>false</c> if the path was never resolved through this loader.</summary>
        bool TryGetLogicalPath(string physicalPath, out string? logicalKey);

        /// <summary>Returns the registered <c>assets/</c> directories for the named mount,
        /// or an empty list if the mount has no roots.</summary>
        IReadOnlyList<string> GetMountRoots(string mountId);

        IReadOnlyList<string> EnumerateFiles(string mountedDirectory, string searchPattern);
    }
}
