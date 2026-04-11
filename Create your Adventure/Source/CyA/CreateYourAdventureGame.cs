using Create_your_Adventure.Source.CyA.GameLogic.World.Block;
using Create_your_Adventure.Source.CyA.GameLogic.World.Camera;
using Create_your_Adventure.Source.CyA.GameLogic.World.Chunk;
using Create_your_Adventure.Source.CyA.GameLogic.World.Raycast;
using Create_your_Adventure.Source.DevDebug;
using Create_your_Adventure.Source.KingsEngine.Assets;
using Create_your_Adventure.Source.KingsEngine.Camera;
using Create_your_Adventure.Source.KingsEngine.Core;
using Create_your_Adventure.Source.KingsEngine.Core.Resources;
using Create_your_Adventure.Source.KingsEngine.Shader;
using Silk.NET.Maths;
using MouseButton = Create_your_Adventure.Source.KingsEngine.Input.MouseButton;

namespace Create_your_Adventure.Source.CyA
{
    /// <summary>
    /// CyA game implementation. Owns all game-specific systems:
    /// World, Chunks, Blocks, Raycasting, OriginShift.
    /// The engine calls OnLoad/OnUpdate/OnRender/OnClose at the right time.
    /// </summary>
    public sealed class CreateYourAdventureGame : IGame
    {
        // ════════════════════════════════════════════════════════════
        // GAME SYSTEMS
        // ════════════════════════════════════════════════════════════
        private OriginShift originShift = null!;
        private ChunkManager chunkManager = null!;
        private ChunkGridSystem chunkGrid = null!;
        private RaycastManager raycastManager = null!;

        // ════════════════════════════════════════════════════════════
        // BLOCK SYSTEMS
        // ════════════════════════════════════════════════════════════
        private readonly BlockRegistry blockRegistry = new();
        private readonly BlockVisualRegistry blockVisualRegistry = new();
        private readonly BlockPalette blockPalette = new();

        // ════════════════════════════════════════════════════════════
        // RAYCASTING STATE
        // ════════════════════════════════════════════════════════════
        private IWorldAccessor? worldAccessor;
        private ushort selectedBlockId;

        // ════════════════════════════════════════════════════════════
        // RENDERING STATE
        // ════════════════════════════════════════════════════════════
        private IShaderProgram? activeShader;
        private ChunkDebugVisualizer? debugVisualizer;

        // ════════════════════════════════════════════════════════════
        // ONLOAD
        // ════════════════════════════════════════════════════════════
        public void OnLoad(EngineContext engine)
        {
            Logger.Info("[CYAGAME] Loading game resources...");

            // ════════════════════════════════════════════════════════════
            // ═══ 01 ═══ Shader
            var vertPath = AssetLoader.GetShaderPath("opengl/basic.vert");
            var fragPath = AssetLoader.GetShaderPath("opengl/basic.frag");

            activeShader = engine.Shader.LoadFromFiles(
                "basic",
                vertPath,
                fragPath
            );

            // ════════════════════════════════════════════════════════════
            // ═══ 02 ═══ Texture Atlas
            engine.Texture.BuildBlockAtlas();

            // ════════════════════════════════════════════════════════════
            // ═══ 03 ═══ Block Registration
            BlockRegister.RegisterAll(blockRegistry);
            BlockVisualRegister.RegisterAll(blockVisualRegistry);
            blockPalette.Register(ResourceId.Parse("cya:dirt"));
            blockPalette.Register(ResourceId.Parse("cya:stone"));
            Logger.Info($"[CYAGAME] BlockPalette: {blockPalette}");

            // ════════════════════════════════════════════════════════════
            // ═══ 04 ═══ Origin Shift (manages camera in chunked world)
            originShift = new OriginShift();
            originShift.Initialize(0, 2, 0);

            // ════════════════════════════════════════════════════════════
            // ═══ 05 ═══ Chunk System
            chunkManager = new ChunkManager(engine.Mesh, originShift);
            chunkManager.SetMeshBuilder(
                new GreedyChunkMeshBuilder(blockRegistry, blockVisualRegistry, engine.Mesh, engine.Texture)
            );

            chunkGrid = new ChunkGridSystem(chunkManager);
            chunkGrid.Initialize(
                radius: 2,
                populator: new FlatWorldPopulator(blockRegistry));

            // ════════════════════════════════════════════════════════════
            // ═══ 06 ═══ Raycasting
            worldAccessor = new WorldAccessor(chunkManager, blockRegistry);
            selectedBlockId = blockRegistry.GetNumericId(ResourceId.Parse("cya:dirt"));

            raycastManager = new RaycastManager();
            raycastManager.Register(new VoxelRaycaster(worldAccessor));

            // ════════════════════════════════════════════════════════════
            // ═══ 07 ═══ Register game systems into engine lifecycle
            engine.Lifecycle.RegisterPostUpdate(chunkManager);
            engine.Lifecycle.RegisterDisposable(chunkManager);

            // ════════════════════════════════════════════════════════════
            // ═══ 08 ═══ Input
            engine.Input.LockCursor();

            // ════════════════════════════════════════════════════════════
            // ═══ DEBUG
            debugVisualizer = new ChunkDebugVisualizer(engine.Window.GlContext!, engine.Input);
            debugVisualizer.RegisterDebugActions(engine.Input.Registry);

            // ════════════════════════════════════════════════════════════
            // ═══ 09 ═══ Camera (position via OriginShift)
            engine.Camera.Initialize(
                originShift.LocalOffset.X,
                originShift.LocalOffset.Y,
                originShift.LocalOffset.Z
            );
            engine.Camera.SetMotionMode(CameraMotionMode.Debug);

            var size = engine.Window.Size;
            engine.Camera.UpdateAspectRatio(size.X, size.Y);

            Logger.Info("[CYAGAME] All game resources loaded");
        }

        // ════════════════════════════════════════════════════════════
        // ONUPDATE
        // ════════════════════════════════════════════════════════════
        public void OnUpdate(EngineContext engine, double deltaTime)
        {
            debugVisualizer?.Update();

            // ════════════════════════════════════════════════════════════
            // ═══ Origin Shift: correct camera position after engine moved it
            var correctedPos = originShift.UpdateFromLocalPosition(engine.Camera.Transform.LocalPosition);
            engine.Camera.Transform.LocalPosition = correctedPos;

            // ════════════════════════════════════════════════════════════
            // ═══ Chunk Grid: expand/shrink around current camera chunk
            chunkGrid.Update(originShift.CurrentChunk);

            // ════════════════════════════════════════════════════════════
            // BLOCK INTERACTION
            // ════════════════════════════════════════════════════════════
            if (worldAccessor is null) return;

            var cam = engine.Camera;
            var rayOrigin = originShift.LocalToWorld(cam.Transform.LocalPosition);

            var dir = new Vector3D<double>(
                cam.Transform.Forward.X,
                cam.Transform.Forward.Y,
                cam.Transform.Forward.Z
            );

            var hit = raycastManager.CastAll(rayOrigin, dir, maxDistance: 8f);

            if (hit.Hit)
            {
                if (engine.Input.IsMouseButtonPressed(MouseButton.Left))
                {
                    worldAccessor.TrySetBlock(hit.BlockX, hit.BlockY, hit.BlockZ, 0);
                    Logger.Info($"[INTERACTION] Removed block at ({hit.BlockX},{hit.BlockY},{hit.BlockZ})");
                }

                if (engine.Input.IsMouseButtonPressed(MouseButton.Right))
                {
                    var (px, py, pz) = hit.PlacementPosition;
                    worldAccessor.TrySetBlock(px, py, pz, selectedBlockId);
                    Logger.Info($"[INTERACTION] Placed block at ({px},{py},{pz})");
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // ONRENDER
        // ════════════════════════════════════════════════════════════
        public void OnRender(EngineContext engine, double deltaTime)
        {
            if (activeShader is null) return;

            activeShader.Use();
            var camera = engine.Camera;

            activeShader.SetUniform("uView", camera.GetViewMatrix());
            activeShader.SetUniform("uProjection", camera.GetProjectionMatrix());
            activeShader.SetUniform("uDebugColor", new Vector4D<float>(1.0f, 0.0f, 1.0f, 1.0f));

            // ════════════════════════════════════════════════════════════
            // ═══ Bind Atlas
            engine.Texture.BindAtlas("blocks", 0);

            // ════════════════════════════════════════════════════════════
            // ═══ DEBUG
            debugVisualizer?.Apply(activeShader!);

            foreach (var (mesh, model) in chunkManager.GetRenderData())
            {
                activeShader.SetUniform("uModel", model);
                mesh.Draw();
            }

            // ════════════════════════════════════════════════════════════
            // ═══ DEBUG
            debugVisualizer?.Reset();
        }

        // ════════════════════════════════════════════════════════════
        // ONCLOSE
        // ════════════════════════════════════════════════════════════
        public void OnClose()
        {
            Logger.Info("[CYAGAME] Shutting down game systems...");
            chunkGrid.Dispose();
            Logger.Info("[CYAGAME] Game systems disposed");
        }
    }
}
