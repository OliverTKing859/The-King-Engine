using Create_your_Adventure.Source.Engine.Camera;
using Create_your_Adventure.Source.Engine.Input;
using Create_your_Adventure.Source.Engine.Mesh;
using Create_your_Adventure.Source.Engine.Render;
using Create_your_Adventure.Source.Engine.Shader;
using Create_your_Adventure.Source.Engine.Texture;
using Create_your_Adventure.Source.Engine.Time;
using Create_your_Adventure.Source.Engine.Window;
using Create_your_Adventure.Source.Engine.World.Chunk;

namespace Create_your_Adventure.Source.Engine.Core
{
    public static class GameStartup
    {
        public static List<IUpdateable> CreateSystems()
        {
            var systems = new List<IUpdateable>();

            // ═══ TODO: For now, still using `new` alongside singletons where applicable
            var camera      = new CameraManager();
            var input       = new InputManager();
            var mesh        = new MeshManager();
            var renderer    = new RendererManager();
            var shader      = new ShaderManager();
            var texture     = new TextureManager();
            var time        = new TimeManager();
            var window      = new WindowManager();
            var chunk       = new ChunkManager();

            systems.Add(camera);
            systems.Add(input);
            systems.Add(mesh);
            systems.Add(renderer);
            systems.Add(shader);
            systems.Add(texture);
            systems.Add(time);
            systems.Add(window);
            systems.Add(chunk);

            return systems;
        }
    }
}