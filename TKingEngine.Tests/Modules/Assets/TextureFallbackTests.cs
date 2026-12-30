using Xunit;

using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;

using TKingEngine.Infrastructure.Logger;

using TKingEngine.Modules.Assets.Facade;
using TKingEngine.Modules.Assets.Loader;
using TKingEngine.Modules.Assets.Registry;
using TKingEngine.Modules.Texture.Facade;

namespace TKingEngine.Tests.Modules.Assets;

public class TextureFallbackTests
{
    [Fact]
    public void RegisteringTextureAssetsBeforeTextureWireDefersLoaderCreation()
    {
        var textureModule = new TKingEngine.Modules.Texture.TextureModule(new NullLogger());
        textureModule.Build();
        var types = new AssetTypeRegistry();

        textureModule.RegisterAssetTypes(types);

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
            () => types.Load<ITexture>("game://before-wire.png")
            );
        Assert.Contains(
            "has not completed Wire",
            exception.Message,
            StringComparison.Ordinal
            );
        textureModule.Disposed();
    }

    [Fact]
    public void MissingTextureReportsItsPathAndUsesEngineDefaultOrConfiguredOverride()
    {
        var logger = new NullLogger();
        var types = new AssetTypeRegistry();
        types.Register<ITexture>(_ => throw new FileNotFoundException(
            "missing"
            )
        );
        var textureModule = new TKingEngine.Modules.Texture.TextureModule(logger);
        textureModule.Build();
        var textures = textureModule.Manager;
        var assets = new AssetsFacade(
            types,
            new AssetLoader(logger, Array.Empty<string>()),
            textureModule
            );
        var result = assets.ResolveTexture("game://missing.png");
        Assert.True(result.IsFallback);
        Assert.Equal("game://missing.png", result.RequestedPath);
        Assert.NotNull(result.Diagnostic);
        Assert.Equal("tke:generated/debug_block", result.Texture.Name);
        Assert.Equal(new byte[] { 255, 0, 255, 255, 0, 0, 0, 255, 0, 0, 0, 255, 255, 0, 255, 255 },
            textures.Get(result.Texture.Name)!.Data.ToArray()
        );
        ITexture custom = new TextureFacade(textures, textures.CreateLogical(
            "custom",
            1,
            1,
            TextureFormat.Rgba8Unorm,
            1,
            new byte[] { 1, 2, 3, 255 }
            )
        );
        assets.SetFallbackTexture(custom);
        Assert.Same(custom, assets.ResolveTexture("game://missing.png").Texture);
        assets.SetFallbackTexture(null);
        Assert.Equal("tke:generated/debug_block", assets.GetFallbackTexture().Name);
        textureModule.Disposed();
    }

    private sealed class NullLogger : LoggerBase
    {
        public override void Trace(
            LogCategory c,
            string      context,
            string      message
            )
        {
        }
        public override void Debug(
            LogCategory c,
            string      context,
            string      message
            )
        {
        }
        public override void Info(
            LogCategory c,
            string      context,
            string      message
            )
        {
        }
        public override void Warn(
            LogCategory c,
            string      context,
            string      message
            )
        {
        }
        public override void Error(
            LogCategory c,
            string      context,
            string      message
            )
        {
        }
        public override void Error(
            LogCategory c,
            string      context,
            string      message,
            Exception   e
            )
        {
        }
        public override void Fatal(
            LogCategory c,
            string      context,
            string      message
            )
        {
        }
        public override void Fatal(
            LogCategory c,
            string      context,
            string      message,
            Exception   e
            )
        {
        }
    }
}
