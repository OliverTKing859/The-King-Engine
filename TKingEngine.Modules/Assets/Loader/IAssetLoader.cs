using System;

namespace TKingEngine.Modules.Assets.Loader
{
    internal interface IAssetLoader
    {
        string? ResolveAssetPath(string relativePath);

        byte[]  LoadBinaryAsset(string relativePath);
    }
}
