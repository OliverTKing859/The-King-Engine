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
using Create_your_Adventure.Source.Engine.World.Raycast;
using Silk.NET.Maths;

namespace Create_your_Adventure.Source.Engine.Core
{
    public sealed class GameLoop
    {
        // ══════════════════════════════════════════════════
        // FIELDS
        // ══════════════════════════════════════════════════
        private readonly WindowManager windowManager;
        private IShaderProgram? activeShader;
        private ChunkDebugVisualizer? debugVisualizer;
        private BlockRegistry blockRegistry = new();
        private BlockVisualRegistry blockVisualRegistry = new();
        private BlockPalette blockPalette = new();

        // ═══ Raycasting — stored as fields so OnUpdate can access them
        private IWorldAccessor? worldAccessor;
        private ushort selectedBlockId;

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

            // ═══ 04beta ═══ Raycasting
            // ═══ WorldAccessor uses IChunkProvider (ChunkManager) + IBlockRegistry — no Singleton coupling
            worldAccessor = new WorldAccessor(ChunkManager.Instance, blockRegistry);
            selectedBlockId = blockRegistry.GetNumericId(ResourceId.Parse("cya:dirt"));

            var voxelRaycaster = new VoxelRaycaster(worldAccessor);
            RaycastManager.Instance.Register(voxelRaycaster);

            // ═══ 05 ═══ Mesh Manager
            MeshManager.Instance.Initialize();
            ChunkManager.Instance.SetMeshBuilder(
                new GreedyChunkMeshBuilder(blockRegistry, blockVisualRegistry, blockPalette));

            // ═══ 06 ═══ Chunk Grid System — 3×3 flat world around origin
            // ═══ Chunks are loaded on the first ChunkGridSystem.Update() call in OnUpdate
            ChunkGridSystem.Instance.Initialize(
                radius: 2,
                populator: new FlatWorldPopulator(blockPalette
                ));

            // ═══ 07 ═══ Input Manager
            InputManager.Instance.Initialize();
            InputManager.Instance.LockCursor();

            // ═══ DEBUG ═══
            debugVisualizer = new ChunkDebugVisualizer(WindowManager.Instance.GlContext!);
            debugVisualizer.RegisterDebugActions(InputManager.Instance.Registry);

            // ═══ 08 ═══ Time Manager (already available as singleton)

            // ═══ 09 ═══ Camera Manager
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
            // PHASE 3: VARIABLE UPDATE (Camera, UI, World)
            // ══════════════════════════════════════════════════

            float dt = (float)TimeManager.Instance.FrameDeltaTime;

            debugVisualizer?.Update();

            // ═══ Step 1: Resolve active chunk set around camera
            // ═══ Must run BEFORE ChunkManager so newly added chunks are meshed this frame
            ChunkGridSystem.Instance.Update(CameraManager.Instance.WorldBinding.CurrentChunk);

            // ═══ Step 2: Neighbor cascade + dirty mesh rebuild
            ChunkManager.Instance.Update();

            // ═══ Step 3: Camera movement (after chunk update to avoid 1-frame lag)
            CameraManager.Instance.UpdateFromInput(dt);

            // ══════════════════════════════════════════════════
            // PHASE 4: BLOCK INTERACTION
            // ══════════════════════════════════════════════════

            if (worldAccessor is null) goto FrameEnd;

            var cam = CameraManager.Instance;
            var origin = cam.WorldBinding.LocalToWorld(cam.Transform.LocalPosition);
            var dir = new Vector3D<double>(
                cam.Transform.Forward.X,
                cam.Transform.Forward.Y,
                cam.Transform.Forward.Z
                );

            var hit = RaycastManager.Instance.CastAll(origin, dir, maxDistance: 8f);

            // ═══ IsMouseButtonPressed = fires ONCE per click, not every frame
            if (hit.Hit)
            {
                if (InputManager.Instance.IsMouseButtonPressed(MouseButton.Left))
                {
                    // ═══ Remove — WorldAccessor handles floor division internally
                    worldAccessor.TrySetBlock(hit.BlockX, hit.BlockY, hit.BlockZ, 0);
                    Logger.Info($"[INTERACTION] Removed block at ({hit.BlockX},{hit.BlockY},{hit.BlockZ})");
                    Logger.Info($"SelectedBlockId: {selectedBlockId}");
                }

                if (InputManager.Instance.IsMouseButtonPressed(MouseButton.Right))
                {
                    // ═══ Build — PlacementPosition = BlockPos + HitNormal (correct)
                    var (px, py, pz) = hit.PlacementPosition;
                    worldAccessor.TrySetBlock(px, py, pz, selectedBlockId);
                    Logger.Info($"[INTERACTION] Placed block at ({px},{py},{pz})");
                    Logger.Info($"SelectedBlockId: {selectedBlockId}");
                }
            }

            // ══════════════════════════════════════════════════
            // PHASE 5: FRAME END
            // ══════════════════════════════════════════════════
            FrameEnd:
            InputManager.Instance.EndFrame(dt);
        }

        // ══════════════════════════════════════════════════
        // ONRENDER
        // ══════════════════════════════════════════════════
        private unsafe void OnRender(double rawDeltaTime)
        {
            RendererManager.Instance.BeginFrame();

            if (activeShader is null) return;

            activeShader.Use();
            var camera = CameraManager.Instance;

            activeShader.SetUniform("uView", camera.GetViewMatrix());
            activeShader.SetUniform("uProjection", camera.GetProjectionMatrix());

            activeShader.SetUniform("uDebugColor", new Vector4D<float>(1.0f, 0.0f, 1.0f, 1.0f));

            // ═══ Bind Atlas
            TextureManager.Instance.BindAtlas("blocks", 0);

            // ═══ DEBUG
            debugVisualizer?.Apply(activeShader!);

            foreach (var (mesh, model) in ChunkManager.Instance.GetRenderData())
            {
                activeShader.SetUniform("uModel", model);
                mesh.Draw();
            }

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

            // ═══ 08 ═══ Camera Manager (no dispose needed, stateless singleton)

            // ═══ 07 ═══ Time Manager (no dispose needed)

            // ═══ 06 ═══ Input Manager
            InputManager.Instance.Dispose();

            // ═══ 05 ═══ Chunk Grid System + Chunk Manager
            ChunkGridSystem.Instance.Dispose();
            ChunkManager.Instance.Dispose();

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