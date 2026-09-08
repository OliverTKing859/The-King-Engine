namespace TKingEngine.Modules.Assets.Loader
{
    internal interface IAssetLoader
    {
        byte[] LoadBinaryAsset(string relativePath);
    }
}
