using TKingEngine.API.Core.Time;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Cursor;
using TKingEngine.API.Module.Camera;
using TKingEngine.API.Module.Config;
using TKingEngine.API.Module.Graphics;
using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Renderer;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.UI;
using TKingEngine.API.Module.Window;

namespace TKingEngine.API.Core.Game
{
    /// <summary>
    ///     Public game environment aggregating the stable engine-facing contracts.
    /// </summary>
    public interface IGameContext
    {
        /// <summary>Identity of the game runtime receiving this context.</summary>
        GameInstanceId GameInstanceId { get; }

        ILogger Logger { get; }
        IConfig Configuration { get; }
        IRuntimeSettings Settings { get; }
        ITime Time { get; }
        IInput Input { get; }
        ICursor Cursor { get; }
        IWindow Window { get; }
        ICamera Camera { get; }
        IGraphics Graphics { get; }
        IAssets Assets { get; }
        IMesh Mesh { get; }
        ITexture Texture { get; }
        IShader Shader { get; }
        IMaterial Material { get; }
        IRenderer Renderer { get; }
        IUI UI { get; }
    }
}
