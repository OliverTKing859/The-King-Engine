using Create_your_Adventure.Source.KingsEngine.Mesh;
using Create_your_Adventure.Source.KingsEngine.Texture;
using Create_your_Adventure.Source.KingsEngine.Texture.Atlase;
using Create_your_Adventure.Source.CyA.GameLogic.World.Block;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Chunk
{
    /// <summary>
    /// Generates optimized chunk meshes using a greedy meshing algorithm.
    /// Combines adjacent coplanar block faces of the same type into larger quads to dramatically reduce polygon count.
    /// Essential for voxel rendering performance - typical chunk with naive meshing: ~24K tris, greedy: ~2K tris.
    /// Supports texture atlasing with tiled UVs for repeating block textures across merged faces.
    /// </summary>
    public class GreedyChunkMeshBuilder : IChunkMeshBuilder
    {
        // ════════════════════════════════════════════════════════════
        // MESH DATA BUFFERS
        // ════════════════════════════════════════════════════════════
        // ═══ Vertex data: position (x,y,z) + tiled UV (u,v) + atlas region (u0,v0,u1,v1)
        // ═══ Format: [x, y, z, u, v, atlas_u0, atlas_v0, atlas_u1, atlas_v1] per vertex
        private readonly List<float> verts = new();

        // ═══ Index buffer for triangle drawing (6 indices = 2 triangles = 1 quad)
        private readonly List<uint> indices = new();

        // ═══ Tracks current vertex count for index generation
        private uint baseIndex = 0;

        // ════════════════════════════════════════════════════════════
        // DEPENDENCIES
        // ════════════════════════════════════════════════════════════
        // ═══ Registries for block data and visual definitions
        private readonly IBlockRegistry blockRegistry;
        private readonly IBlockVisualRegistry visualRegistry;
        private readonly IMeshService meshService;
        private readonly ITextureService textureService;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new greedy mesh builder with required registries for block data resolution.
        /// </summary>
        /// <param name="blockRegistry">Registry mapping block IDs to block definitions (properties, behavior).</param>
        /// <param name="visualRegistry">Registry mapping block definitions to visual data (textures per face).</param>
        /// <param name="blockPalette">Palette mapping chunk block IDs to global resource IDs.</param>
        public GreedyChunkMeshBuilder(
            IBlockRegistry blockRegistry,
            IBlockVisualRegistry visualRegistry,
            IMeshService meshService,
            ITextureService textureService
            )
        {
            this.blockRegistry = blockRegistry;
            this.visualRegistry = visualRegistry;
            this.meshService = meshService;
            this.textureService = textureService;
        }

        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Generates an optimized mesh for the specified chunk using greedy meshing.
        /// Processes all 6 cardinal directions (±X, ±Y, ±Z) to create visible faces only.
        /// Returns an empty mesh if the chunk contains no visible geometry.
        /// </summary>
        /// <param name="chunk">The chunk to generate a mesh for.</param>
        /// <param name="meshName">Unique identifier for the mesh (used by MeshManager for caching).</param>
        /// <returns>An IMesh instance containing the optimized chunk geometry.</returns>
        public IMesh Build(Chunk chunk, ChunkNeighborContext neighbours, string meshName)
        {
            // ═══ Clear previous mesh data
            verts.Clear();
            indices.Clear();
            baseIndex = 0;

            // ═══ Process all 6 faces with greedy meshing
            // ═══ Order: Top, Bottom, Front, Back, Right, Left
            BuildFace(chunk, neighbours, 1,  1); // ═══ +Y Top
            BuildFace(chunk, neighbours, 1, -1); // ═══ -Y Bottom
            BuildFace(chunk, neighbours, 2,  1); // ═══ +Z Front
            BuildFace(chunk, neighbours, 2, -1); // ═══ -Z Back
            BuildFace(chunk, neighbours, 0,  1); // ═══ +X Right
            BuildFace(chunk, neighbours, 0, -1); // ═══ -X Left

            // ═══ Create mesh and upload data to GPU
            var mesh = meshService.CreateMesh(meshName);
            if (verts.Count > 0)
                mesh.Create(verts.ToArray(), indices.ToArray(),
                    VertexLayout.PositionTexCoordAtlas());

            return mesh;
        }

        // ════════════════════════════════════════════════════════════
        // GREEDY MESHING ALGORITHM (per face direction)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Performs greedy meshing for one face direction of the chunk.
        /// Merges adjacent visible faces of the same block type into larger quads.
        /// Algorithm: slice-by-slice along normal axis, greedy expansion in U then V directions.
        /// </summary>
        /// <param name="chunk">The chunk to process.</param>
        /// <param name="neighbours">Chunk neighbor process</param>
        /// <param name="axis">Normal axis for this face (0=X, 1=Y, 2=Z).</param>
        /// <param name="direction">Direction along the normal axis (+1 or -1).</param>
        private void BuildFace(Chunk chunk, ChunkNeighborContext neighbours, int axis, int direction)
        {
            // ═══ Determine the two axes that span the face plane (perpendicular to normal)
            int u = (axis + 1) % 3; // ═══ First Spanning axis
            int v = (axis + 2) % 3; // ═══ Second Spanning axis

            // ═══ Get UV mapping axes for texture coordinates
            // ═══ Different for each face type to maintain consistent texture orientation
            var (uvU, uvV) = GetUVAxes(axis);

            // ═══ Working position and normal vectors
            var pos = new int[3];
            var normal = new int[3];
            normal[axis] = direction;

            int size = Chunk.Size;

            // ═══ Merged mask: tracks which blocks in current slice have been processed
            // ═══ Prevents re-processing blocks that are already part of a merged quad
            bool[,] merged = new bool[size, size];

            // ═══ Process chunk slice-by-slice along the normal axis
            for (int d = 0; d < size; d++)
            {
                // ═══ Reset merge tracking for this slice
                Array.Clear(merged, 0, merged.Length);

                // ═══ Scan each position in the slice
                for (int i = 0; i < size; i++)
                    for (int j = 0; j < size; j++)
                    {
                        // ═══ Skip if already merged into a larger quad
                        if (merged[i, j]) continue;

                        // ═══ Calculate 3D position for current block
                        pos[axis] = d;
                        pos[u] = i;
                        pos[v] = j;

                        // ═══ Get block ID at this position
                        ushort blockId = GetBlock(chunk, pos[0], pos[1], pos[2]);
                        if (blockId == 0) continue; // ═══ Skip air blocks

                        // ═══ Check if face is visible (neighboring block in normal direction is air)
                        int nx = pos[0] + normal[0];
                        int ny = pos[1] + normal[1];
                        int nz = pos[2] + normal[2];
                        if (!IsNeighbourAir(chunk, neighbours, nx, ny, nz))
                            continue;

                        // ════════════════════════════════════════════════════════════
                        // GREEDY EXPANSION: Expand in U direction first
                        // ════════════════════════════════════════════════════════════
                        int width = 1;
                        while (i + width < size)
                        {
                            // ═══ Stop if next block already merged
                            if (merged[i + width, j]) break;

                            // ═══ Check if next block has same type
                            pos[u] = i + width;
                            ushort nextId = GetBlock(chunk, pos[0], pos[1], pos[2]);
                            if (nextId != blockId) break;

                            // ═══ Check if next block's face is also visible
                            int nnx = pos[0] + normal[0];
                            int nny = pos[1] + normal[1];
                            int nnz = pos[2] + normal[2];

                            if (!IsNeighbourAir(chunk, neighbours, nnx, nny, nnz)) break;

                            width++;
                        }

                        // ════════════════════════════════════════════════════════════
                        // GREEDY EXPANSION: Expand in V direction
                        // ════════════════════════════════════════════════════════════
                        int height = 1;
                        bool canExpand = true;

                        while (canExpand && j + height < size)
                        {
                            // ═══ Check entire row of width blocks
                            for (int k = 0; k < width; k++)
                            {
                                // ═══ Stop if any block in row is already merged
                                if (merged[i + k, j + height])
                                {
                                    canExpand = false;
                                    break;
                                }

                                // ═══ Check if block has same type
                                pos[u] = i + k;
                                pos[v] = j + height;
                                ushort nextId = GetBlock(chunk, pos[0], pos[1], pos[2]);
                                if (nextId != blockId)
                                {
                                    canExpand = false;
                                    break;
                                }

                                // ═══ Check if block's face is visible
                                int nnx = pos[0] + normal[0];
                                int nny = pos[1] + normal[1];
                                int nnz = pos[2] + normal[2];
                                if (!IsNeighbourAir(chunk, neighbours, nnx, nny, nnz))
                                {
                                    canExpand = false;
                                    break;
                                }
                            }

                            if (canExpand) height++;
                        }

                        // ═══ Mark all blocks in merged quad as processed
                        for (int di = 0; di < width; di++)
                            for (int dj = 0; dj < height; dj++)
                                merged[i + di, j + dj] = true;

                        // ════════════════════════════════════════════════════════════
                        // TEXTURE LOOKUP
                        // ════════════════════════════════════════════════════════════
                        // ═══ Get global resource ID from chunk-local block ID
                        // ═══ Get block definition from registry

                        // ═══ ResourceId comes from the BlockDefinition itself — no palette lookup
                        var blockDef = blockRegistry.Get(blockId);
                        if (blockDef is null || blockDef.IsAir) continue;

                        // ═══ Get visual data (textures per face)
                        var visual = visualRegistry.Get(blockDef.Id);
                        var face = AxisToFace(axis, direction);
                        var textureName = visual.GetTexture(face);

                        // ═══ Get texture atlas region for this texture
                        var region = textureService.GetBlockUV(textureName);

                        // ════════════════════════════════════════════════════════════
                        // GENERATE QUAD GEOMETRY
                        // ════════════════════════════════════════════════════════════
                        // ═══ Reset position to origin of merged quad
                        pos[u] = i;
                        pos[v] = j;

                        // ═══ Add quad with merged dimensions
                        AddQuad(pos[0], pos[1], pos[2],
                            axis, direction,
                            u, v,
                            uvU, uvV,
                            width, height,
                            region
                        );
                    }
            }
        }

        // ════════════════════════════════════════════════════════════
        // QUAD GENERATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Adds a quad (two triangles) to the mesh with specified dimensions and texture coordinates.
        /// Supports tiled UVs for merged faces - textures repeat across the quad surface.
        /// Handles correct winding order for face culling based on normal direction.
        /// </summary>
        /// <param name="x">World X coordinate of quad origin.</param>
        /// <param name="y">World Y coordinate of quad origin.</param>
        /// <param name="z">World Z coordinate of quad origin.</param>
        /// <param name="axis">Normal axis (0=X, 1=Y, 2=Z).</param>
        /// <param name="direction">Normal direction (+1 or -1).</param>
        /// <param name="uAxis">Geometric U axis for quad plane.</param>
        /// <param name="vAxis">Geometric V axis for quad plane.</param>
        /// <param name="uvUAxis">Texture U axis for UV mapping.</param>
        /// <param name="uvVAxis">Texture V axis for UV mapping.</param>
        /// <param name="width">Width of quad in blocks (U direction).</param>
        /// <param name="height">Height of quad in blocks (V direction).</param>
        /// <param name="region">Texture atlas region for this block face.</param>
        private void AddQuad(
            int x, int y, int z,
            int axis, int direction,
            int uAxis, int vAxis,       // ═══ Geometric axes
            int uvUAxis, int uvVAxis,   // ═══ UV axes
            int width, int height,
            AtlasRegion region)
        {
            // ════════════════════════════════════════════════════════════
            // CALCULATE QUAD CORNERS
            // ════════════════════════════════════════════════════════════
            // ═══ Four corners of the quad in 3D space
            var corners = new int[4][];
            var pos = new int[] { x, y, z };

            // ═══ Offset quad by 1 block in normal direction if positive (for correct positioning)
            int offset = direction > 0 ? 1 : 0;

            // ═══ Corner 0: Origin
            corners[0]        = (int[])pos.Clone();
            corners[0][axis] += offset;

            // ═══ Corner 1: Origin + width in U direction
            corners[1]         = (int[])pos.Clone();
            corners[1][axis]  += offset;
            corners[1][uAxis] += width;

            // ═══ Corner 2: Origin + width in U + height in V
            corners[2]         = (int[])pos.Clone();
            corners[2][axis]  += offset;
            corners[2][uAxis] += width;
            corners[2][vAxis] += height;

            // ═══ Corner 3: Origin + height in V
            corners[3]         = (int[])pos.Clone();
            corners[3][axis]  += offset;
            corners[3][vAxis] += height;

            // ════════════════════════════════════════════════════════════
            // CALCULATE TILED UV COORDINATES
            // ════════════════════════════════════════════════════════════
            // ═══ Tiling UVs: range from 0 to width/height to repeat texture
            // ═══ Shader uses fract() to wrap UVs back into [0,1] atlas region
            // ═══ This allows textures to tile seamlessly across merged faces
            (float u, float v)[] uvs = new (float, float)[4];
            for (int i = 0; i < 4; i++)
            {
                // ═══ UV coordinate = distance from quad origin along UV axes
                float uCoord = corners[i][uvUAxis] - pos[uvUAxis];
                float vCoord = corners[i][uvVAxis] - pos[uvVAxis];
                uvs[i]       = (uCoord, vCoord);
            }

            // ════════════════════════════════════════════════════════════
            // ADD VERTEX DATA
            // ════════════════════════════════════════════════════════════
            // ═══ Each vertex: position (3 floats) + tiled UV (2 floats) + atlas region (4 floats)
            for (int i = 0; i < 4; i++)
            {
                // ═══ Position (x, y, z)
                verts.Add(corners[i][0]);
                verts.Add(corners[i][1]);
                verts.Add(corners[i][2]);

                // ═══ Tiled UV coordinates (u, v) - can exceed [0,1] for tiling
                verts.Add(uvs[i].u);
                verts.Add(uvs[i].v);

                // ═══ Atlas region bounds (u0, v0, u1, v1) - normalized [0,1] within atlas
                verts.Add(region.U0);
                verts.Add(region.V0);
                verts.Add(region.U1);
                verts.Add(region.V1);
            }

            // ════════════════════════════════════════════════════════════
            // ADD TRIANGLE INDICES
            // ════════════════════════════════════════════════════════════
            // ═══ Winding order determines which side is front-facing (for backface culling)
            if (direction > 0)
            {
                // ═══ Positive direction: counter-clockwise winding (front-facing outward)
                indices.Add(baseIndex + 0);
                indices.Add(baseIndex + 1);
                indices.Add(baseIndex + 2);
                indices.Add(baseIndex + 2);
                indices.Add(baseIndex + 3);
                indices.Add(baseIndex + 0);
            }
            else
            {
                // ═══ Negative direction: clockwise winding (front-facing inward)
                indices.Add(baseIndex + 0);
                indices.Add(baseIndex + 3);
                indices.Add(baseIndex + 2);
                indices.Add(baseIndex + 2);
                indices.Add(baseIndex + 1);
                indices.Add(baseIndex + 0);
            }

            baseIndex += 4;
        }

        // ════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Safe block getter with bounds checking.
        /// Returns air (0) if coordinates are out of bounds.
        /// </summary>
        private static ushort GetBlock(Chunk chunk, int x, int y, int z)
        {
            if (!chunk.IsInBounds(x, y, z)) return 0;
            return chunk.GetBlock(x, y, z);
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Maps face normal axis to UV mapping axes.
        /// Determines which spatial axes map to texture U and V for correct orientation.
        /// </summary>
        /// <param name="axis">Normal axis (0=X, 1=Y, 2=Z).</param>
        /// <returns>Tuple of (U axis, V axis) for texture mapping.</returns>
        private static (int uAxis, int vAxis) GetUVAxes(int axis) => axis switch
        {
            0 => (2, 1), // ═══ X-Face (Left/Right): U=Z, V=Y
            1 => (0, 2), // ═══ Y-Face (Top/Bottom): U=X, V=Z
            2 => (0, 1), // ═══ Z-Face (Front/Back): U=X, V=Y
            _ => (0, 1)
        };

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Converts axis and direction to a BlockFace enum value.
        /// Used to lookup the correct texture for each face from block visual data.
        /// </summary>
        /// <param name="axis">Normal axis (0=X, 1=Y, 2=Z).</param>
        /// <param name="direction">Direction along axis (+1 or -1).</param>
        /// <returns>The corresponding BlockFace enum value.</returns>
        private static BlockFace AxisToFace(int axis, int direction) => (axis, direction) switch
        {
            (0, 1) => BlockFace.Right,     // ═══ +X
            (0, -1) => BlockFace.Left,      // ═══ -X

            (1, 1) => BlockFace.Top,       // ═══ +Y
            (1, -1) => BlockFace.Bottom,    // ═══ -Y

            (2, 1) => BlockFace.Front,     // ═══ +Z
            (2, -1) => BlockFace.Back,      // ═══ -Z
            _ => BlockFace.Top
        };

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Returns true if the block at (x, y, z) is air — including cross-chunk boundary lookups.
        /// Coordinates may be one step outside chunk bounds (e.g. x == -1 or x == Chunk.Size).
        /// If the neighbour chunk is not loaded, the face is treated as visible (rendered).
        /// </summary>
        private static bool IsNeighbourAir(Chunk chunk, ChunkNeighborContext n, int x, int y, int z)
        {
            int size = Chunk.Size;

            // ═══ Within bounds — normal lookup
            if (chunk.IsInBounds(x, y, z))
                return chunk.IsAir(x, y, z);

            // ═══ Cross-boundary — resolve via neighbour context
            // ═══ Null neighbour = not loaded = treat as air (face is visible)
            if (x == size) return n.PosX is null || n.PosX.IsAir(0, y, z);
            if (x == -1) return n.NegX is null || n.NegX.IsAir(size - 1, y, z);
            if (y == size) return n.PosY is null || n.PosY.IsAir(x, 0, z);
            if (y == -1) return n.NegY is null || n.NegY.IsAir(x, size - 1, z);
            if (z == size) return n.PosZ is null || n.PosZ.IsAir(x, y, 0);
            if (z == -1) return n.NegZ is null || n.NegZ.IsAir(x, y, size - 1);

            // ═══ More than one step outside — should never happen
            return true;
        }
    }
}