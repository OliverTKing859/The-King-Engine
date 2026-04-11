using Create_your_Adventure.Source.DevDebug;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Chunk
{
    /// <summary>
    /// Manages the set of active chunks in a fixed-radius grid around the player.
    /// Handles chunk loading and unloading as the player moves between chunks.
    ///
    /// Responsibilities (strictly):
    ///   - Track the current center chunk coordinate (camera / player position)
    ///   - Compute the desired chunk set from center + radius
    ///   - Load new chunks via ChunkManager.AddChunk
    ///   - Unload out-of-range chunks via ChunkManager.RemoveChunk
    ///   - Inject terrain via IChunkPopulator
    ///
    /// Does NOT:  mesh, render, tick, or stream chunks.
    /// Does NOT:  modify ChunkManager internals.
    /// Future:    vertical layers, async streaming, biome routing (see TODOs below).
    /// </summary>
    public sealed class ChunkGridSystem
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly ChunkManager chunkManager;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public ChunkGridSystem(ChunkManager chunkManager)
        {
            this.chunkManager = chunkManager;
        }

        // ══════════════════════════════════════════════════
        // CONFIGURATION
        // ══════════════════════════════════════════════════

        // ═══ Load radius: 1 = 3×3 grid, 2 = 5×5 grid
        private int radius = 1;

        // ═══ Optional terrain populator — null = all-air chunks
        private IChunkPopulator? populator;

        // ══════════════════════════════════════════════════
        // STATE
        // ══════════════════════════════════════════════════

        // ═══ null forces full rebuild on the very first Update() call
        private ChunkCoord? center = null;

        // ═══ All chunk coordinates currently owned by this system
        private readonly HashSet<ChunkCoord> activeCoords = new();

        // ══════════════════════════════════════════════════
        // REUSABLE BUFFERS — avoids per-frame heap allocations
        // ══════════════════════════════════════════════════

        private readonly HashSet<ChunkCoord> desiredCoords = new();
        private readonly List<ChunkCoord> toRemove = new();

        // ══════════════════════════════════════════════════
        // INITIALIZATION
        // ══════════════════════════════════════════════════

        /// <summary>
        /// Configures the grid system before the first Update() call.
        /// Must be called once during startup, after ChunkManager.SetMeshBuilder().
        /// Resets state so the first Update() triggers a full grid build.
        /// </summary>
        /// <param name="radius">
        /// Grid half-extent in chunks (1 = 3×3, 2 = 5×5).
        /// Only XZ plane is tiled — Y is fixed at 0 until vertical layers are added.
        /// </param>
        /// <param name="populator">
        /// Optional terrain populator injected into every new chunk.
        /// Pass null for empty (all-air) worlds.
        /// </param>
        public void Initialize(int radius, IChunkPopulator? populator = null)
        {
            this.radius = radius;
            this.populator = populator;

            center = null; // ═══ forces rebuild on first Update()

            Logger.Info($"[CHUNKGRIDSYSTEM] Initialized — radius {radius} " +
                        $"({2 * radius + 1}×{2 * radius + 1} grid)");
        }

        // ══════════════════════════════════════════════════
        // UPDATE — called once per frame from GameLoop
        //          BEFORE ChunkManager.Update()
        // ══════════════════════════════════════════════════

        /// <summary>
        /// Evaluates whether the center chunk has changed and rebuilds the active grid
        /// only when necessary. No allocations occur if the center is unchanged.
        /// Must be called before ChunkManager.Update() each frame.
        /// </summary>
        /// <param name="cameraChunk">
        /// Current chunk coordinate of the camera / player.
        /// Obtain via: CameraManager.Instance.WorldBinding.CurrentChunk
        /// </param>
        public void Update(ChunkCoord cameraChunk)
        {
            // ═══ Flatten to Y=0: vertical chunk layers handled in future milestone
            var flatCenter = new ChunkCoord(cameraChunk.X, 0, cameraChunk.Z);

            // ═══ No chunk-boundary crossing → nothing to do (hot path, zero allocs)
            if (center.HasValue && center.Value.Equals(flatCenter)) return;

            center = flatCenter;
            RebuildGrid();
        }

        // ══════════════════════════════════════════════════
        // GRID REBUILD
        // ══════════════════════════════════════════════════

        /// <summary>
        /// Computes the desired chunk set for the current center and radius,
        /// unloads chunks that fell outside the radius, and loads missing ones.
        /// Deterministic: same (center, radius) always produces the same set.
        /// </summary>
        private void RebuildGrid()
        {
            // ══════════════════════════════════════════════════
            // STEP 1 — Compute desired set
            // ══════════════════════════════════════════════════
            desiredCoords.Clear();

            for (int dx = -radius; dx <= radius; dx++)
                for (int dz = -radius; dz <= radius; dz++)
                    desiredCoords.Add(new ChunkCoord(
                        center!.Value.X + dx,
                        0,
                        center!.Value.Z + dz));

            // ══════════════════════════════════════════════════
            // STEP 2 — Unload: remove chunks outside radius
            // ══════════════════════════════════════════════════
            toRemove.Clear();

            foreach (var coord in activeCoords)
                if (!desiredCoords.Contains(coord))
                    toRemove.Add(coord);

            foreach (var coord in toRemove)
            {
                chunkManager.RemoveChunk(coord);
                activeCoords.Remove(coord);
            }

            // ══════════════════════════════════════════════════
            // STEP 3 — Load: create chunks not yet active
            // ══════════════════════════════════════════════════
            foreach (var coord in desiredCoords)
            {
                // ═══ Already loaded — skip to avoid duplicates
                if (activeCoords.Contains(coord)) continue;

                var chunk = new Chunk(coord);

                // ═══ Populate terrain before registering with ChunkManager
                // TODO: Streaming system  (async chunk loading)
                // TODO: Biome generator   integration
                populator?.Populate(chunk);

                chunkManager.AddChunk(chunk);
                activeCoords.Add(coord);
            }

            // TODO: Vertical chunk layers  (iterate Y range around player)
            // TODO: Distance-based LOD     chunks

            Logger.Info($"[CHUNKGRIDSYSTEM] Grid rebuilt — center: {center}, " +
                        $"active: {activeCoords.Count} chunks");
        }

        // ══════════════════════════════════════════════════
        // HELPERS
        // ══════════════════════════════════════════════════

        /// <summary>Returns the number of chunks currently managed by this system.</summary>
        public int ActiveChunkCount => activeCoords.Count;

        /// <summary>Returns the current grid center, or null before the first Update().</summary>
        public ChunkCoord? Center => center;

        // ══════════════════════════════════════════════════
        // DISPOSE
        // ══════════════════════════════════════════════════

        /// <summary>
        /// Clears internal tracking state.
        /// GPU and chunk resources are managed by MeshManager and ChunkManager respectively.
        /// </summary>
        public void Dispose()
        {
            activeCoords.Clear();
            desiredCoords.Clear();
            toRemove.Clear();
            center = null;

            Logger.Info("[CHUNKGRIDSYSTEM] Disposed");
        }
    }
}