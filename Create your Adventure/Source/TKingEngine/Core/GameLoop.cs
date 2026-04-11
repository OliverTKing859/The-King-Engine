using Create_your_Adventure.Source.DevDebug;
using Create_your_Adventure.Source.KingsEngine.Assets;
using Create_your_Adventure.Source.KingsEngine.Camera;
using Create_your_Adventure.Source.KingsEngine.Core.Resources;
using Create_your_Adventure.Source.KingsEngine.Input;
using Create_your_Adventure.Source.KingsEngine.Shader;
using Create_your_Adventure.Source.CyA.GameLogic.World.Chunk;
using Create_your_Adventure.Source.CyA.GameLogic.World.Raycast;
using Silk.NET.Maths;
using Create_your_Adventure.Source.CyA.GameLogic.World.Block;

namespace Create_your_Adventure.Source.KingsEngine.Core
{
    public sealed class GameLoop
    {
        // ══════════════════════════════════════════════════
        // DEPENDENCIES (injected via SystemContext)
        // ══════════════════════════════════════════════════
        private readonly SystemContext ctx;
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
        public GameLoop(SystemContext ctx)
        {
            this.ctx = ctx;

            ctx.Window.Loaded += OnLoad;
            ctx.Window.Updated += OnUpdate;
            ctx.Window.Rendered += OnRender;
            ctx.Window.OnResize += OnResize;
            ctx.Window.OnClose += OnClose;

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
            ctx.Renderer.Initialize();

            // ═══ 02 ═══ Shader Manager
            ctx.Shader.Initialize();

            var vertPath = AssetLoader.GetShaderPath("opengl/basic.vert");
            var fragPath = AssetLoader.GetShaderPath("opengl/basic.frag");

            activeShader = ctx.Shader.LoadFromFiles(
                "basic",
                vertPath,
                fragPath
            );

            // ═══ 03 ═══ Texture Manager
            ctx.Texture.Initialize();
            ctx.Texture.BuildBlockAtlas();

            // ═══ 04 ═══ Block Systems
            BlockRegister.RegisterAll(blockRegistry);
            BlockVisualRegister.RegisterAll(blockVisualRegistry);
            blockPalette.Register(ResourceId.Parse("cya:dirt"));
            blockPalette.Register(ResourceId.Parse("cya:stone"));
            Logger.Info($"[GAMELOOP] BlockPalette: {blockPalette}");

            // ═══ 04beta ═══ Raycasting
            // ═══ WorldAccessor uses IChunkProvider (ChunkManager) + IBlockRegistry — no Singleton coupling
            worldAccessor = new WorldAccessor(ctx.Chunk, blockRegistry);
            selectedBlockId = blockRegistry.GetNumericId(ResourceId.Parse("cya:dirt"));

            var voxelRaycaster = new VoxelRaycaster(worldAccessor);
            ctx.Raycast.Register(voxelRaycaster);

            // ═══ 05 ═══ Mesh Manager
            ctx.Mesh.Initialize();
            ctx.Chunk.SetMeshBuilder(
                new GreedyChunkMeshBuilder(blockRegistry, blockVisualRegistry, ctx.Mesh, ctx.Texture)
                );

            // ═══ 06 ═══ Chunk Grid System — 3×3 flat world around origin
            // ═══ Chunks are loaded on the first ChunkGridSystem.Update() call in OnUpdate
            ctx.ChunkGrid.Initialize(
                radius: 2,
                populator: new FlatWorldPopulator(blockRegistry));

            // ═══ 07 ═══ Input Manager
            ctx.Input.Initialize();
            ctx.Input.LockCursor();

            // ═══ DEBUG ═══
            debugVisualizer = new ChunkDebugVisualizer(ctx.Window.GlContext!, ctx.Input);
            debugVisualizer.RegisterDebugActions(ctx.Input.Registry);

            // ═══ 08 ═══ Time Manager (already available as singleton)

            // ═══ 09 ═══ Camera Manager
            ctx.Camera.Initialize(worldX: 0, worldY: 2, worldZ: 0);
            ctx.Camera.SetMotionMode(CameraMotionMode.Debug);

            var size = ctx.Window.Size;
            ctx.Camera.UpdateAspectRatio(size.X, size.Y);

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
            ctx.Time.BeginFrame(deltaTime);
            ctx.Input.BeginFrame();

            // ══════════════════════════════════════════════════
            // PHASE 2: FIXED SIMULATION TICKS
            // ══════════════════════════════════════════════════
            int ticksThisFrame = ctx.Time.ConsumeFixedTicks();
            float fixedDt = (float)ctx.Time.FixedDeltaTime;

            for (int i = 0; i < ticksThisFrame; i++)
            {
                // ═══ Physics, Player Logic, Chunk Simulation here
                // ═══ PhysicsSystem.Tick(fixedDt);
            }

            // ══════════════════════════════════════════════════
            // PHASE 3: VARIABLE UPDATE (Pipeline + Game Logic)
            // ══════════════════════════════════════════════════

            float dt = (float)ctx.Time.FrameDeltaTime;

            debugVisualizer?.Update();

            // ═══ Lifecycle Update Stage: PlayerController → Camera → (game logic) → Chunk
            ctx.Lifecycle.TickUpdate(dt);

            // ═══ Game Logic: Resize chunk grid to match NEW camera position
            // ═══ Must run AFTER Camera update, BEFORE Chunk mesh rebuild
            ctx.ChunkGrid.Update(ctx.Camera.WorldBinding.CurrentChunk);

            // ═══ Lifecycle PostUpdate Stage: ChunkManager.Tick → Neighbor cascade + Mesh rebuild
            ctx.Lifecycle.TickPostUpdate(dt);

            // ══════════════════════════════════════════════════
            // PHASE 4: BLOCK INTERACTION
            // ══════════════════════════════════════════════════

            if (worldAccessor is null) goto FrameEnd;

            var cam = ctx.Camera;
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

            var hit = ctx.Raycast.CastAll(rayOrigin, dir, maxDistance: 8f);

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
                
                /*
                Logger.Info($"[PLACEMENT_DBG] ─────────────────────────────────────────────");
                Logger.Info($"[PLACEMENT_DBG] OriginChunk:          {originBinding.OriginChunk}");
                Logger.Info($"[PLACEMENT_DBG] LocalPosition:        {cam.Transform.LocalPosition}");
                Logger.Info($"[PLACEMENT_DBG] RaycastWorldPos:      ({rayOrigin.X:F6}, {rayOrigin.Y:F6}, {rayOrigin.Z:F6})");
                Logger.Info($"[PLACEMENT_DBG] CorrectWorldPos(dbl): ({correctOrigin.X:F6}, {correctOrigin.Y:F6}, {correctOrigin.Z:F6})");
                Logger.Info($"[PLACEMENT_DBG] Float/Double Drift:   ({driftX:E3}, {driftY:E3}, {driftZ:E3}) {(hasDrift ? "⚠️ DIVERGENCE!" : "✅ OK")}");
                Logger.Info($"[PLACEMENT_DBG] HitBlock:             ({hit.BlockX}, {hit.BlockY}, {hit.BlockZ})  → Chunk: {chunkFromHit}");
                Logger.Info($"[PLACEMENT_DBG] PlacementBlock:       ({hit.PlacementPosition.X}, {hit.PlacementPosition.Y}, {hit.PlacementPosition.Z})  → Chunk: {chunkFromPlacement}");
                Logger.Info($"[PLACEMENT_DBG] CurrentChunk:         {originBinding.CurrentChunk}");
                */

                if (ctx.Input.IsMouseButtonPressed(MouseButton.Left))
                {
                    // ═══ Remove — WorldAccessor handles floor division internally
                    worldAccessor.TrySetBlock(hit.BlockX, hit.BlockY, hit.BlockZ, 0);
                    Logger.Info($"[INTERACTION] Removed block at ({hit.BlockX},{hit.BlockY},{hit.BlockZ})");
                    Logger.Info($"SelectedBlockId: {selectedBlockId}");
                }

                if (ctx.Input.IsMouseButtonPressed(MouseButton.Right))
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
            ctx.Input.EndFrame(dt);
        }

        // ══════════════════════════════════════════════════
        // ONRENDER
        // ══════════════════════════════════════════════════
        private unsafe void OnRender(double rawDeltaTime)
        {
            ctx.Renderer.BeginFrame();

            if (activeShader is null) return;

            activeShader.Use();
            var camera = ctx.Camera;

            activeShader.SetUniform("uView", camera.GetViewMatrix());
            activeShader.SetUniform("uProjection", camera.GetProjectionMatrix());

            activeShader.SetUniform("uDebugColor", new Vector4D<float>(1.0f, 0.0f, 1.0f, 1.0f));

            // ═══ Bind Atlas
            ctx.Texture.BindAtlas("blocks", 0);

            // ═══ DEBUG
            debugVisualizer?.Apply(activeShader!);

            foreach (var (mesh, model) in ctx.Chunk.GetRenderData())
            {
                activeShader.SetUniform("uModel", model);
                mesh.Draw();
            }

            // ═══ DEBUG
            debugVisualizer?.Reset();

            ctx.Renderer.EndFrame();
        }

        // ══════════════════════════════════════════════════
        // ONRESIZE
        // ══════════════════════════════════════════════════
        private void OnResize(Vector2D<int> size)
        {
            ctx.Camera.UpdateAspectRatio(size.X, size.Y);
        }

        // ══════════════════════════════════════════════════
        // ONCLOSE
        // ══════════════════════════════════════════════════
        private void OnClose()
        {
            Logger.Info("[GAMELOOP] Shutting down...");

            // ═══ Non-managed systems first
            ctx.ChunkGrid.Dispose();

            // ═══ Engine systems via lifecycle (LIFO)
            ctx.Lifecycle.DisposeAll();
            
            Logger.Info("[GAMELOOP] All systems disposed");
        }
    }
}