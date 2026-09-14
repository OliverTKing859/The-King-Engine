using TKingEngine.API.Core.Game;
using TKingEngine.API.Core.Time;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Cursor;
using TKingEngine.API.Module.Camera;
using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Renderer;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Window;

namespace TKingEngine.Root.Engine.Game
{
    /// <summary>
    ///     Root-composed implementation of the public game context.
    /// </summary>
    internal sealed class GameContext : IGameContext
    {
        public ILogger Logger { get; }
        public ITime Time { get; }
        public IInput Input { get; }
        public ICursor Cursor { get; }
        public IWindow Window { get; }
        public ICamera Camera { get; }
        public CameraInputConfiguration CameraInput { get; }
        public IAssets Assets { get; }
        public IMesh Mesh { get; }
        public ITexture Texture { get; }
        public IShader Shader { get; }
        public IMaterial Material { get; }
        public IRenderer Renderer { get; }

        public GameContext(
            ILogger logger,
            ITime time,
            IInput input,
            ICursor cursor,
            IWindow window,
            ICamera camera,
            CameraInputConfiguration cameraInput,
            IAssets assets,
            IMesh mesh,
            ITexture texture,
            IShader shader,
            IMaterial material,
            IRenderer renderer)
        {
            Logger = logger ?? throw new ArgumentNullException(nameof(logger));
            Time = time ?? throw new ArgumentNullException(nameof(time));
            Input = input ?? throw new ArgumentNullException(nameof(input));
            Cursor = cursor ?? throw new ArgumentNullException(nameof(cursor));
            Window = window ?? throw new ArgumentNullException(nameof(window));
            Camera = camera ?? throw new ArgumentNullException(nameof(camera));
            CameraInput = cameraInput ?? throw new ArgumentNullException(nameof(cameraInput));
            Assets = assets ?? throw new ArgumentNullException(nameof(assets));
            Mesh = mesh ?? throw new ArgumentNullException(nameof(mesh));
            Texture = texture ?? throw new ArgumentNullException(nameof(texture));
            Shader = shader ?? throw new ArgumentNullException(nameof(shader));
            Material = material ?? throw new ArgumentNullException(nameof(material));
            Renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
        }
    }
}
