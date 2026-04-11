using Create_your_Adventure.Source.DevDebug;
using Create_your_Adventure.Source.CyA.GameLogic.World.Camera;
using Create_your_Adventure.Source.KingsEngine.Core;
using Create_your_Adventure.Source.KingsEngine.Mesh;
using Silk.NET.Maths;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Chunk
{
    /// <summary>
    /// Central registry for all active chunks in the world.
    /// Responsible for: adding, retrieving, and removing chunks.
    /// Does NOT generate, mesh, or tick chunks — that is handled by dedicated systems.
    /// Single source of truth for chunk access.
    /// </summary>
    public sealed class ChunkManager : IChunkProvider, ITickable, IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // DEPENDENCIES
        // ════════════════════════════════════════════════════════════
        private readonly IMeshService meshService;
        
        private readonly OriginShift originShift;
        
        private IChunkMeshBuilder? meshBuilder;

        /// <summary>
        /// Registers the mesh builder to use for chunk rebuilds.
        /// Called once during initialization (e.g. from GameLoop.OnLoad).
        /// </summary>
        public void SetMeshBuilder(IChunkMeshBuilder builder)
        {
            meshBuilder = builder;
        }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public ChunkManager(IMeshService meshService, OriginShift originShift)
        {
            this.meshService = meshService;
            this.originShift = originShift;
        }


        // ════════════════════════════════════════════════════════════
        // TICK
        // ════════════════════════════════════════════════════════════
        public void Tick(double deltaTime)
        {
            if (meshBuilder is null) return;

            // ════════════════════════════════════════════════════════════
            // PASS 1 — Neighbor Update Cascade
            // Future: extract to → ChunkMeshSystem.PropagateNeighborUpdates()
            // ════════════════════════════════════════════════════════════
            foreach (var (coord, chunk) in chunks)
            {
                if (!chunk.NeedsNeighborUpdate) continue;

                // ═══ Cascade: mark all 6 direct neighbors as dirty + needs mesh
                // ═══ Neighbors do NOT receive NeedsNeighborUpdate → no recursive cascade
                MarkNeighborDirty(new ChunkCoord(coord.X + 1, coord.Y, coord.Z));
                MarkNeighborDirty(new ChunkCoord(coord.X - 1, coord.Y, coord.Z));
                MarkNeighborDirty(new ChunkCoord(coord.X, coord.Y + 1, coord.Z));
                MarkNeighborDirty(new ChunkCoord(coord.X, coord.Y - 1, coord.Z));
                MarkNeighborDirty(new ChunkCoord(coord.X, coord.Y, coord.Z + 1));
                MarkNeighborDirty(new ChunkCoord(coord.X, coord.Y, coord.Z - 1));

                // ═══ CRITICAL: reset flag → prevents re-cascade on next frame
                chunk.MarkNeighborUpdated();
            }

            // ════════════════════════════════════════════════════════════
            // PASS 2 — Mesh Rebuild
            // Future: extract to → ChunkMeshSystem.RebuildDirtyMeshes()
            // ════════════════════════════════════════════════════════════
            foreach (var (coord, chunk) in chunks)
            {
                if (!chunk.NeedsToMesh) continue;

                var meshKey = ChunkMeshKey(coord);
                var neighbors = GetNeighborContext(coord);

                if (meshService.HasMesh(meshKey))
                    meshService.RemoveMesh(meshKey);

                meshBuilder.Build(chunk, neighbors, meshKey);

                chunk.MarkClean();
                chunk.MarkMeshed();

                Logger.Info($"[CHUNKMANAGER] Mesh rebuilt at {coord}");
            }
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE — called once per frame from GameLoop
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Processes all chunks that need a mesh rebuild.
        /// Pass 1: propagates neighbor-update flags to all 6 direct neighbors.
        /// Pass 2: rebuilds meshes for every chunk marked as NeedsToMesh.
        /// Called from GameLoop.OnUpdate — keeps GameLoop clean.
        /// </summary>
        public void Update() {}

        // ════════════════════════════════════════════════════════════
        // RENDER DATA — consumed per-frame by GameLoop.OnRender
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Yields (mesh, model) pairs for every loaded chunk that has a built mesh.
        /// The model matrix positions each chunk in local render space via OriginShift,
        /// ensuring correct placement even after large-world origin corrections.
        /// GameLoop is responsible for binding the shader uniform per pair.
        /// </summary>
        public IEnumerable<(IMesh Mesh, Matrix4X4<float> Model)> GetRenderData()
        {
            foreach (var coord in chunks.Keys)
            {
                var mesh = meshService.GetMesh(ChunkMeshKey(coord));
                if (mesh is null) continue;

                // ═══ Ask OriginShift where this chunk's (0,0,0) corner sits in local render space
                var renderPos = originShift.GetChunkLocalPosition(coord);
                var model = Matrix4X4.CreateTranslation(renderPos);

                yield return (mesh, model);
            }
        }

        // ════════════════════════════════════════════════════════════
        // STORAGE
        // ════════════════════════════════════════════════════════════
        private readonly Dictionary<ChunkCoord, Chunk> chunks = new();

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers a chunk at its coordinate.
        /// Overwrites silently if a chunk at that coord already exists.
        /// </summary>
        public void AddChunk(Chunk chunk)
        {
            chunks[chunk.Coord] = chunk;
            Logger.Info($"[CHUNKMANAGER] Chunk added at {chunk.Coord}");
        }

        /// <summary>
        /// Removes and returns the chunk at the given coordinate.
        /// Returns null if no chunk exists there.
        /// </summary>
        public Chunk? RemoveChunk(ChunkCoord coord)
        {
            if (!chunks.Remove(coord, out var chunk))
            {
                Logger.Warn($"[CHUNKMANAGER] RemoveChunk called on non-existent coord {coord}");
                return null;
            }

            Logger.Info($"[CHUNKMANAGER] Chunk removed at {coord}");
            return chunk;
        }

        /// <summary>
        /// Returns the chunk at the given coordinate, or null if not loaded.
        /// </summary>
        public Chunk? GetChunk(ChunkCoord coord)
        {
            chunks.TryGetValue(coord, out var chunk);
            return chunk;
        }

        /// <summary>
        /// Returns true if a chunk exists at the given coordinate.
        /// </summary>
        public bool HasChunk(ChunkCoord coord) => chunks.ContainsKey(coord);


        /// <summary>
        /// Read-only view over all currently loaded chunks.
        /// Used by systems that need to iterate (MeshSystem, RenderSystem, etc.)
        /// </summary>
        public IReadOnlyDictionary<ChunkCoord, Chunk> AllChunks => chunks;

        /// <summary>
        /// Returns the total number of loaded chunks.
        /// </summary>
        public int Count => chunks.Count;

        // ════════════════════════════════════════════════════════════
        // NEIGHBOUR ACCESS
        // ════════════════════════════════════════════════════════════

        /// <summary>
        /// Builds a ChunkNeighborContext for the given coordinate.
        /// Each of the 6 neighbors is resolved from the chunk map.
        /// Null if the neighbor is not currently loaded.
        /// </summary>
        public ChunkNeighborContext GetNeighborContext(ChunkCoord coord)
        {
            return new ChunkNeighborContext(
                posX: GetChunk(new ChunkCoord(coord.X + 1, coord.Y, coord.Z)),
                negX: GetChunk(new ChunkCoord(coord.X - 1, coord.Y, coord.Z)),
                posY: GetChunk(new ChunkCoord(coord.X, coord.Y + 1, coord.Z)),
                negY: GetChunk(new ChunkCoord(coord.X, coord.Y - 1, coord.Z)),
                posZ: GetChunk(new ChunkCoord(coord.X, coord.Y, coord.Z + 1)),
                negZ: GetChunk(new ChunkCoord(coord.X, coord.Y, coord.Z - 1))
            );
        }

        // ════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Deterministic mesh key from chunk coordinate.
        /// Consistent across Update() and Render().
        /// </summary>
        private static string ChunkMeshKey(ChunkCoord coord) =>
            $"chunk_{coord.X}_{coord.Y}_{coord.Z}";

        private void MarkNeighborDirty(ChunkCoord coord)
        {
            if (chunks.TryGetValue(coord, out var neighbor))
            {
                neighbor.MarkDirty();
                neighbor.MarkNeedsToMesh();
            }
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Clears all chunk references.
        /// GPU resources (meshes) must be disposed separately via MeshManager.
        /// </summary>
        public void Dispose()
        {
            chunks.Clear();
            Logger.Info("[CHUNKMANAGER] All chunks cleared");
        }
    }
}