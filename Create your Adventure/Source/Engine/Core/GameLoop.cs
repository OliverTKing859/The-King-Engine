using Create_your_Adventure.Source.Debug;
using Create_your_Adventure.Source.DevDebug;
using Create_your_Adventure.Source.Engine.Assets;
using Create_your_Adventure.Source.Engine.Camera;
using Create_your_Adventure.Source.Engine.Core.Resources;
using Create_your_Adventure.Source.Engine.Input;
using Create_your_Adventure.Source.Engine.Mesh;
using Create_your_Adventure.Source.Engine.Render;
using Create_your_Adventure.Source.Engine.Shader;
using Create_your_Adventure.Source.Engine.Texture;
using Create_your_Adventure.Source.Engine.Time;
using Create_your_Adventure.Source.Engine.Window;
using Create_your_Adventure.Source.Engine.World.Block;
using Create_your_Adventure.Source.Engine.World.Chunk;
using Silk.NET.Maths;

namespace Create_your_Adventure.Source.Engine.Core
{
    public sealed class GameLoop
    {
        // ══════════════════════════════════════════════════
        // FIELDS
        // ══════════════════════════════════════════════════
        private readonly WindowManager windowManager;
        private IMesh? testChunkMesh;
        private IShaderProgram? activeShader;
        private ChunkDebugVisualizer? debugVisualizer;
        private BlockRegistry blockRegistry = new();
        private BlockVisualRegistry blockVisualRegistry = new();
        private BlockPalette blockPalette = new();
        private Chunk? testChunk;
        private GreedyChunkMeshBuilder? meshBuilder;

        // ══════════════════════════════════════════════════
        // CONSTRUCTOR
        // ══════════════════════════════════════════════════
        public GameLoop(WindowManager windowManager)
        {
            this.windowManager = windowManager;

            windowManager.Loaded += OnLoad;
            windowManager.Updated += OnUpdate;
            windowManager.Rendered += OnRender;
            windowManager.OnResize += OnResize;
            windowManager.OnClose += OnClose;

            Logger.Info("[GAMELOOP] GameLoop initialized and events wired");
        }

        // ══════════════════════════════════════════════════
        // ONLOAD
        // ══════════════════════════════════════════════════
        private unsafe void OnLoad()
        {
            Logger.Info("[GAMELOOP] Loading resources...");

            // ══════════════════════════════════════════════════
            // MANAGER INITIALIZATION (Order is important!)
            // ══════════════════════════════════════════════════

            // ═══ 01 ═══ Renderer Manager
            RendererManager.Instance.Initialize();

            // ═══ 02 ═══ Shader Manager
            ShaderManager.Instance.Initialize();

            var vertPath = AssetLoader.GetShaderPath("opengl/basic.vert");
            var fragPath = AssetLoader.GetShaderPath("opengl/basic.frag");

            activeShader = ShaderManager.Instance.LoadFromFiles(
                "basic",
                vertPath,
                fragPath
            );

            // ═══ 03 ═══ Texture Manager
            TextureManager.Instance.Initialize();
            TextureManager.Instance.BuildBlockAtlas();

            // ═══ 04 ═══ Block Systems
            BlockRegister.RegisterAll(blockRegistry);
            BlockVisualRegister.RegisterAll(blockVisualRegistry);
            blockPalette.Register(ResourceId.Parse("cya:dirt"));
            blockPalette.Register(ResourceId.Parse("cya:stone"));
            Logger.Info($"[GAMELOOP] BlockPalette: {blockPalette}");

            // ═══ 05 ═══ Mesh Manager
            MeshManager.Instance.Initialize();
            testChunk = new Chunk(new ChunkCoord(0, 0, 0));

            for (int x = 0; x < Chunk.Size; x++)
                for (int z = 0; z < Chunk.Size; z++)
                    testChunk.SetBlock(x, 0, z,
                        (ushort)blockPalette.GetNumericId(ResourceId.Parse("cya:stone")));

            meshBuilder = new GreedyChunkMeshBuilder(blockRegistry, blockVisualRegistry, blockPalette);
            testChunkMesh = meshBuilder.Build(testChunk, "chunk_0_0_0");
            testChunk.MarkClean();

            // ═══ 06 ═══ Input Manager
            InputManager.Instance.Initialize();
            InputManager.Instance.LockCursor();

            // ═══ DEBUG ═══
            debugVisualizer = new ChunkDebugVisualizer(WindowManager.Instance.GlContext!);
            debugVisualizer.RegisterDebugActions(InputManager.Instance.Registry);

            // ═══ 07 ═══ Time Manager (already available as singleton)
            // TimeManager requires no explicit initialization

            // ═══ 08 ═══ Camera Manager
            CameraManager.Instance.Initialize(worldX: 0, worldY: 0, worldZ: 0);
            CameraManager.Instance.SetMotionMode(CameraMotionMode.Debug);

            var size = windowManager.Size;
            CameraManager.Instance.UpdateAspectRatio(size.X, size.Y);

            Logger.Info("[GAMELOOP] All resources loaded successfully");
        }

        // ══════════════════════════════════════════════════
        // ONUPDATE
        // ══════════════════════════════════════════════════
        private void OnUpdate(double deltaTime)
        {
            // ══════════════════════════════════════════════════
            // PHASE 1: FRAME BEGIN (Time & Input)
            // ══════════════════════════════════════════════════
            TimeManager.Instance.BeginFrame(deltaTime);
            InputManager.Instance.BeginFrame();

            // ══════════════════════════════════════════════════
            // PHASE 2: FIXED SIMULATION TICKS
            // ══════════════════════════════════════════════════
            int ticksThisFrame = TimeManager.Instance.ConsumeFixedTicks();
            float fixedDt = (float)TimeManager.Instance.FixedDeltaTime;

            for (int i = 0; i < ticksThisFrame; i++)
            {
                // ═══ Physics, Player Logic, Chunk Simulation here
                // ═══ PhysicsSystem.Tick(fixedDt);
            }

            // ══════════════════════════════════════════════════
            // PHASE 3: VARIABLE UPDATE (Camera, UI)
            // ══════════════════════════════════════════════════
            float dt = (float)TimeManager.Instance.FrameDeltaTime;

            // ══════════════════════════════════════════════════
            // DEBUG
            // ══════════════════════════════════════════════════
            debugVisualizer?.Update();
            var input = InputManager.Instance;

            if (input.IsMouseButtonPressed(MouseButton.Left))
            {
                testChunk?.SetBlock(8, 0, 8, 0);
                Logger.Info("[TEST] Block removed at (8, 0, 8)");
            }

            if (input.IsMouseButtonPressed(MouseButton.Right))
            {
                ushort stoneID = (ushort)blockPalette.GetNumericId(ResourceId.Parse("cya:stone"));
                testChunk?.SetBlock(8, 0, 8, stoneID);
                Logger.Info("[TEST] Block placed at (8, 0, 8)");
            }

            // ═══ Dirty Check — Rebuild mesh if necessary
            if (testChunk is not null && testChunk.IsDirty && meshBuilder is not null)
            {
                MeshManager.Instance.RemoveMesh("chunk_0_0_0");
                testChunkMesh = meshBuilder.Build(testChunk, "chunk_0_0_0");
                testChunk.MarkClean();
                Logger.Info("[TEST] Chunk mesh rebuilt");
            }

            // [DEBUG] Camera tick
            CameraManager.Instance.UpdateFromInput(dt);

            // ══════════════════════════════════════════════════
            // PHASE 4: FRAME END (Input finalization)
            // ══════════════════════════════════════════════════
            InputManager.Instance.EndFrame(dt);
        }

        // ══════════════════════════════════════════════════
        // ONRENDER
        // ══════════════════════════════════════════════════
        private unsafe void OnRender(double rawDeltaTime)
        {
            RendererManager.Instance.BeginFrame();

            if (testChunkMesh is null || activeShader is null) return;

            activeShader.Use();
            var camera = CameraManager.Instance;

            activeShader.SetUniform("uView", camera.GetViewMatrix());
            activeShader.SetUniform("uProjection", camera.GetProjectionMatrix());
            activeShader.SetUniform("uModel", Matrix4X4<float>.Identity);

            activeShader.SetUniform("uDebugColor", new Vector4D<float>(1.0f, 0.0f, 1.0f, 1.0f));

            // ═══ Bind Atlas
            TextureManager.Instance.BindAtlas("blocks", 0);

            // ═══ DEBUG
            debugVisualizer?.Apply(activeShader!);

            // ═══ Draw Cube
            testChunkMesh?.Draw();

            // ═══ DEBUG
            debugVisualizer?.Reset();

            RendererManager.Instance.EndFrame();
        }

        // ══════════════════════════════════════════════════
        // ONRESIZE
        // ══════════════════════════════════════════════════
        private void OnResize(Vector2D<int> size)
        {
            CameraManager.Instance.UpdateAspectRatio(size.X, size.Y);
        }

        // ══════════════════════════════════════════════════
        // ONCLOSE
        // ══════════════════════════════════════════════════
        private void OnClose()
        {
            Logger.Info("[GAMELOOP] Shutting down...");

            // ══════════════════════════════════════════════════
            // DISPOSE (Reverse order - LIFO)
            // ══════════════════════════════════════════════════

            // ═══ 07 ═══ Camera Manager (no dispose needed, stateless singleton)
            // ═══ 06 ═══ Time Manager (no dispose needed)
            // ═══ 05 ═══ Input Manager
            InputManager.Instance.Dispose();
            // ═══ 04 ═══ Mesh Manager
            MeshManager.Instance.Dispose();
            // ═══ 03 ═══ Texture Manager
            TextureManager.Instance.Dispose();
            // ═══ 02 ═══ Shader Manager
            ShaderManager.Instance.Dispose();
            // ═══ 01 ═══ Renderer Manager
            RendererManager.Instance.Dispose();

            Logger.Info("[GAMELOOP] All systems disposed ✓");
        }
    }
}