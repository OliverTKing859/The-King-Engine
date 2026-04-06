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
        /*
        // ══════════════════════════════════════════════════
        // FIELDS NEW
        // ══════════════════════════════════════════════════
        private readonly List<IUpdateable> systems;

        public GameLoop(WindowManager windowManager, List<IUpdateable> systems)
        {
            this.systems = systems;
        }*/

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
                new GreedyChunkMeshBuilder(blockRegistry, blockVisualRegistry));

            // ═══ 06 ═══ Chunk Grid System — 3×3 flat world around origin
            // ═══ Chunks are loaded on the first ChunkGridSystem.Update() call in OnUpdate
            ChunkGridSystem.Instance.Initialize(
                radius: 2,
                populator: new FlatWorldPopulator(blockRegistry));

            // ═══ 07 ═══ Input Manager
            InputManager.Instance.Initialize();
            InputManager.Instance.LockCursor();

            // ═══ DEBUG ═══
            debugVisualizer = new ChunkDebugVisualizer(WindowManager.Instance.GlContext!);
            debugVisualizer.RegisterDebugActions(InputManager.Instance.Registry);

            // ═══ 08 ═══ Time Manager (already available as singleton)

            // ═══ 09 ═══ Camera Manager
            CameraManager.Instance.Initialize(worldX: 0, worldY: 2, worldZ: 0);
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

            // ═══ Step 1: Move the camera FIRST — CurrentChunk will then be current for this frame
            CameraManager.Instance.UpdateFromInput(dt);

            // ═══ Step 2: Resize the grid to match the NEW camera position
            // ═══ Must run BEFORE ChunkManager so that new chunks are still meshed in this frame
            ChunkGridSystem.Instance.Update(CameraManager.Instance.WorldBinding.CurrentChunk);

            // ═══ Step 3: Neighbor cascade + dirty mesh rebuild
            ChunkManager.Instance.Update();

            // ══════════════════════════════════════════════════
            // PHASE 4: BLOCK INTERACTION
            // ══════════════════════════════════════════════════

            if (worldAccessor is null) goto FrameEnd;

            var cam = CameraManager.Instance;
            var originBinding = cam.WorldBinding;

            var rayOrigin = originBinding.LocalToWorld(cam.Transform.LocalPosition);

            var correctOrigin = new Vector3D<double>(
                (double)(originBinding.OriginChunk.X * OriginShift.ChunkSize) + cam.Transform.LocalPosition.X,
                (double)(originBinding.OriginChunk.Y * OriginShift.ChunkSize) + cam.Transform.LocalPosition.Y,
                (double)(originBinding.OriginChunk.Z * OriginShift.ChunkSize) + cam.Transform.LocalPosition.Z
                );

            var dir = new Vector3D<double>(
                cam.Transform.Forward.X,
                cam.Transform.Forward.Y,
                cam.Transform.Forward.Z
                );

            var hit = RaycastManager.Instance.CastAll(rayOrigin, dir, maxDistance: 8f);

            // ═══ IsMouseButtonPressed = fires ONCE per click, not every frame
            if (hit.Hit)
            {
                // ══════════════════════════════════════════════════
                // DEBUG: Koordinaten-Konsistenzprüfung bei jedem Placement
                // ══════════════════════════════════════════════════
                static long FloorDiv(long a, long b) => a / b - (a % b < 0 ? 1 : 0);

                var chunkFromHit = new ChunkCoord(
                    FloorDiv(hit.BlockX, Chunk.Size),
                    FloorDiv(hit.BlockY, Chunk.Size),
                    FloorDiv(hit.BlockZ, Chunk.Size)
                    );

                var chunkFromPlacement = new ChunkCoord(
                    FloorDiv(hit.PlacementPosition.X, Chunk.Size),
                    FloorDiv(hit.PlacementPosition.Y, Chunk.Size),
                    FloorDiv(hit.PlacementPosition.Z, Chunk.Size)
                    );

                double driftX = rayOrigin.X - correctOrigin.X;
                double driftY = rayOrigin.Y - correctOrigin.Y;
                double driftZ = rayOrigin.Z - correctOrigin.Z;

                bool hasDrift = driftX != 0.0 || driftY != 0.0 || driftZ != 0.0;
                
                Logger.Info($"[PLACEMENT_DBG] ─────────────────────────────────────────────");
                Logger.Info($"[PLACEMENT_DBG] OriginChunk:          {originBinding.OriginChunk}");
                Logger.Info($"[PLACEMENT_DBG] LocalPosition:        {cam.Transform.LocalPosition}");
                Logger.Info($"[PLACEMENT_DBG] RaycastWorldPos:      ({rayOrigin.X:F6}, {rayOrigin.Y:F6}, {rayOrigin.Z:F6})");
                Logger.Info($"[PLACEMENT_DBG] CorrectWorldPos(dbl): ({correctOrigin.X:F6}, {correctOrigin.Y:F6}, {correctOrigin.Z:F6})");
                Logger.Info($"[PLACEMENT_DBG] Float/Double Drift:   ({driftX:E3}, {driftY:E3}, {driftZ:E3}) {(hasDrift ? "⚠️ DIVERGENCE!" : "✅ OK")}");
                Logger.Info($"[PLACEMENT_DBG] HitBlock:             ({hit.BlockX}, {hit.BlockY}, {hit.BlockZ})  → Chunk: {chunkFromHit}");
                Logger.Info($"[PLACEMENT_DBG] PlacementBlock:       ({hit.PlacementPosition.X}, {hit.PlacementPosition.Y}, {hit.PlacementPosition.Z})  → Chunk: {chunkFromPlacement}");
                Logger.Info($"[PLACEMENT_DBG] CurrentChunk:         {originBinding.CurrentChunk}");
                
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