using TKingEngine.API.Core.Game;
using TKingEngine.API.Core.Time;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Camera;
using TKingEngine.API.Module.Config;
using TKingEngine.API.Module.Cursor;
using TKingEngine.API.Module.Graphics;
using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Renderer;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.UI;
using TKingEngine.API.Module.Window;

namespace TKingEngine.Core.Game.Context
{
    /// <summary>
    ///     Root-composed implementation of the public game context.
    /// </summary>
    public sealed class GameContext : IGameContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public GameInstanceId GameInstanceId { get; }
        public ILogger Logger                { get; }
        public IConfig Configuration         { get; }
        public IRuntimeSettings Settings     { get; }
        public ITime Time                    { get; }
        public IInput Input                  { get; }
        public ICursor Cursor                { get; }
        public IWindow Window                { get; }
        public ICamera Camera                { get; }
        public IGraphics Graphics            { get; }
        public IAssets Assets                { get; }
        public IMesh Mesh                    { get; }
        public ITexture Texture              { get; }
        public IShader Shader                { get; }
        public IMaterial Material            { get; }
        public IRenderer Renderer            { get; }
        public IUI UI                        { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GameContext(
            GameInstanceId   gameInstanceId,
            ILogger          logger,
            IConfig          configuration,
            IRuntimeSettings settings,
            ITime            time,
            IInput?          input,
            ICursor?         cursor,
            IWindow?         window,
            ICamera?         camera,
            IGraphics?       graphics,
            IAssets?         assets,
            IMesh?           mesh,
            ITexture?        texture,
            IShader?         shader,
            IMaterial?       material,
            IRenderer?       renderer,
            IUI?             ui
            )
        {
            GameInstanceId = gameInstanceId;
            Logger         = logger        ?? throw new ArgumentNullException(nameof(logger));
            Configuration  = configuration ?? throw new ArgumentNullException(nameof(configuration));
            Settings       = settings      ?? throw new ArgumentNullException(nameof(settings));
            Time           = time          ?? throw new ArgumentNullException(nameof(time));
            Input          = input!;
            Cursor         = cursor!;
            Window         = window!;
            Camera         = camera!;
            Graphics       = graphics!;
            Assets         = assets!;
            Mesh           = mesh!;
            Texture        = texture!;
            Shader         = shader!;
            Material       = material!;
            Renderer       = renderer!;
            UI             = ui!;
        }
    }
}
