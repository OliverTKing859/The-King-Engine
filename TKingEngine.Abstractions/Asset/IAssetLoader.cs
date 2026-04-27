namespace TKingEngine.Abstractions.Asset
{
    public interface IAssetLoader
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        string? GetPath(string assetId);
        bool Exists(string assetId);

        string? GetAudioPath(string filename);
        string? GetModelPath(string filename);
        string? GetShaderPath(string filename);
        string? GetTexturePath(string filename);

        void ClearCache();
    }
}
