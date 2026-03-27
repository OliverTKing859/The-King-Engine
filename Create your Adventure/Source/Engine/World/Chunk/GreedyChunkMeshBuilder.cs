using Create_your_Adventure.Source.Engine.Mesh;
using Create_your_Adventure.Source.Engine.Texture;
using Create_your_Adventure.Source.Engine.Texture.Atlase;
using Create_your_Adventure.Source.Engine.World.Block;

namespace Create_your_Adventure.Source.Engine.World.Chunk
{
    public class GreedyChunkMeshBuilder
    {
        private readonly List<float> verts = new();
        private readonly List<uint> indices = new();
        private uint baseIndex = 0;

        private readonly IBlockRegistry blockRegistry;
        private readonly IBlockVisualRegistry visualRegistry;
        private readonly IBlockPalette blockPalette;

        // ══════════════════════════════════════════════════
        // CONSTRUCTOR
        // ══════════════════════════════════════════════════
        public GreedyChunkMeshBuilder(
            IBlockRegistry blockRegistry,
            IBlockVisualRegistry visualRegistry,
            IBlockPalette blockPalette
            )
        {
            this.blockRegistry = blockRegistry;
            this.visualRegistry = visualRegistry;
            this.blockPalette = blockPalette;
        }

        // ══════════════════════════════════════════════════
        // BUILD
        // ══════════════════════════════════════════════════
        public IMesh Build(Chunk chunk, string meshName)
        {
            verts.Clear();
            indices.Clear();
            baseIndex = 0;

            // ═══ 6 directions — one greedy pass each
            BuildFace(chunk, 1,  1, false); // ═══ +Y Top
            BuildFace(chunk, 1, -1, false); // ═══ -Y Bottom

            BuildFace(chunk, 2,  1, false); // ═══ +Z Front
            BuildFace(chunk, 2, -1, false); // ═══ -Z Back

            BuildFace(chunk, 0,  1, false); // ═══ +X Right
            BuildFace(chunk, 0, -1, false); // ═══ -X Left

            var mesh = MeshManager.Instance.CreateMesh(meshName);
            if (verts.Count > 0)
                mesh.Create(verts.ToArray(), indices.ToArray(),
                    VertexLayout.PositionTexCoordAtlas());

            return mesh;
        }

        // ══════════════════════════════════════════════════
        // GREEDY PASS PRO ACHSE
        // axis:      0=Y, 1=X, 2=Z  (which axis is the face normal)
        // direction: +1 or -1
        // ══════════════════════════════════════════════════
        private void BuildFace(Chunk chunk, int axis, int direction, bool _)
        {
            // ═══ Determine which two axes span the face plane
            int u = (axis + 1) % 3; // ═══ First Spanning axis
            int v = (axis + 2) % 3; // ═══ Second Spanning axis

            // ═══ UV axes (texture orientation — explicitly per face)
            var (uvU, uvV) = GetUVAxes(axis);

            var pos = new int[3];
            var normal = new int[3];
            normal[axis] = direction;

            int size = Chunk.Size;

            // ═══ Visited mask — which fields in this layer have already been processed
            bool[,] merged = new bool[size, size];

            // ═══ Per slice along the normal axis
            for (int d = 0; d < size; d++)
            {
                Array.Clear(merged, 0, merged.Length);  // ═══ Reset mask

                for (int i = 0; i < size; i++)
                    for (int j = 0; j < size; j++)
                    {
                        if (merged[i, j]) continue;

                        pos[axis] = d;
                        pos[u] = i;
                        pos[v] = j;

                        // ═══ Block at this position
                        ushort blockId = GetBlock(chunk, pos[0], pos[1], pos[2]);
                        if (blockId == 0) continue;

                        // ═══ Neighbor in the normal direction — Is the face visible?
                        int nx = pos[0] + normal[0];
                        int ny = pos[1] + normal[1];
                        int nz = pos[2] + normal[2];
                        if (chunk.IsInBounds(nx, ny, nz) && !chunk.IsAir(nx, ny, nz))
                            continue; // ═══ hidden

                        // ═══ Greedy: how far can we expand in the U direction?
                        int width = 1;
                        while (i + width < size)
                        {
                            if (merged[i + width, j]) break;

                            pos[u] = i + width;
                            ushort nextId = GetBlock(chunk, pos[0], pos[1], pos[2]);
                            if (nextId != blockId) break;

                            // ═══ Is the neighbor free too?
                            int nnx = pos[0] + normal[0];
                            int nny = pos[1] + normal[1];
                            int nnz = pos[2] + normal[2];
                            if (chunk.IsInBounds(nnx, nny, nnz) && !chunk.IsAir(nnx, nny, nnz)) break;

                            width++;
                        }

                        // ═══ Greedy: how far can we expand in the V direction?
                        int height = 1;
                        bool canExpand = true;

                        while (canExpand && j + height < size)
                        {
                            for (int k = 0; k < width; k++)
                            {
                                if (merged[i + k, j + height])
                                {
                                    canExpand = false;
                                    break;
                                }

                                pos[u] = i + k;
                                pos[v] = j + height;
                                ushort nextId = GetBlock(chunk, pos[0], pos[1], pos[2]);
                                if (nextId != blockId)
                                {
                                    canExpand = false;
                                    break;
                                }

                                int nnx = pos[0] + normal[0];
                                int nny = pos[1] + normal[1];
                                int nnz = pos[2] + normal[2];
                                if (chunk.IsInBounds(nnx, nny, nnz) && !chunk.IsAir(nnx, nny, nnz))
                                {
                                    canExpand = false;
                                    break;
                                }
                            }

                            if (canExpand) height++;
                        }

                        // ═══ Select mask
                        for (int di = 0; di < width; di++)
                            for (int dj = 0; dj < height; dj++)
                                merged[i + di, j + dj] = true;

                        // ═══ UV from Atlas
                        var resourceId = blockPalette.GetResourceId(blockId);
                        if (resourceId is null) continue;

                        var blockDef = blockRegistry.Get(resourceId.Value);
                        if (blockDef is null || blockDef.IsAir) continue;

                        var visual = visualRegistry.Get(blockDef.Id);
                        var face = AxisToFace(axis, direction); // ← Helper
                        var textureName = visual.GetTexture(face);
                        var region = TextureManager.Instance.GetBlockUV(textureName);

                        // ═══ Print Quad
                        pos[u] = i; pos[v] = j;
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

        // ══════════════════════════════════════════════════
        // PRINT QUAD
        // ══════════════════════════════════════════════════
        private void AddQuad(
            int x, int y, int z,
            int axis, int direction,
            int uAxis, int vAxis,       // ═══ Geometric axes
            int uvUAxis, int uvVAxis,   // ═══ UV axes
            int width, int height,
            AtlasRegion region)
        {
            // ═══ 4 corner positions of the quad
            var corners = new int[4][];
            var pos = new int[] { x, y, z };

            // ═══ Offset in the normal direction if direction is positive
            int offset = direction > 0 ? 1 : 0;

            corners[0] = (int[])pos.Clone();
            corners[0][axis] += offset;

            corners[1] = (int[])pos.Clone();
            corners[1][axis] += offset;
            corners[1][uAxis] += width;

            corners[2] = (int[])pos.Clone();
            corners[2][axis] += offset;
            corners[2][uAxis] += width;
            corners[2][vAxis] += height;

            corners[3] = (int[])pos.Clone();
            corners[3][axis] += offset;
            corners[3][vAxis] += height;

            // ═══ Tiling UVs — range from 0 to width/height
            // ═══ The shader uses `fract()` to map them back into the atlas region
            (float u, float v)[] uvs = new (float, float)[4];
            for (int i = 0; i < 4; i++)
            {
                // ═══ UV = Position of the corner on the UV axes relative to the origin
                float uCoord = corners[i][uvUAxis] - pos[uvUAxis];
                float vCoord = corners[i][uvVAxis] - pos[uvVAxis];
                uvs[i] = (uCoord, vCoord);
            }
            

            for (int i = 0; i < 4; i++)
            {
                verts.Add(corners[i][0]);
                verts.Add(corners[i][1]);
                verts.Add(corners[i][2]);
                verts.Add(uvs[i].u);
                verts.Add(uvs[i].v);
                verts.Add(region.U0);
                verts.Add(region.V0);
                verts.Add(region.U1);
                verts.Add(region.V1);
            }

            if (direction > 0)
            {
                // ═══ Positive direction — normal winding order
                indices.Add(baseIndex + 0);
                indices.Add(baseIndex + 1);
                indices.Add(baseIndex + 2);
                indices.Add(baseIndex + 2);
                indices.Add(baseIndex + 3);
                indices.Add(baseIndex + 0);
            }
            else
            {
                // ═══ Negative direction — reverse winding order
                indices.Add(baseIndex + 0);
                indices.Add(baseIndex + 3);
                indices.Add(baseIndex + 2);
                indices.Add(baseIndex + 2);
                indices.Add(baseIndex + 1);
                indices.Add(baseIndex + 0);
            }

            baseIndex += 4;
        }

        // ══════════════════════════════════════════════════
        // HELPER
        // ══════════════════════════════════════════════════
        private static ushort GetBlock(Chunk chunk, int x, int y, int z)
        {
            if (!chunk.IsInBounds(x, y, z)) return 0;
            return chunk.GetBlock(x, y, z);
        }

        private static (int uAxis, int vAxis) GetUVAxes(int axis) => axis switch
        {
            0 => (2, 1), // ═══ X-Face (Left/Right) (0 (X)) U=Y + V=Z
            1 => (0, 2), // ═══ Y-Face (Top/Bottom) (1 (Y)) U=X + V=Z
            2 => (0, 1), // ═══ Z-Face (Front/Back) (2 (Z)) U=X + V=Y
            _ => (0, 1)
        };

        private static BlockFace AxisToFace(int axis, int direction) => (axis, direction) switch
        {
            (0,  1) => BlockFace.Right,     // ═══ +X
            (0, -1) => BlockFace.Left,      // ═══ -X

            (1,  1) => BlockFace.Top,       // ═══ +Y
            (1, -1) => BlockFace.Bottom,    // ═══ -Y

            (2,  1) => BlockFace.Front,     // ═══ +Z
            (2, -1) => BlockFace.Back,      // ═══ -Z
            _ => BlockFace.Top
        };
    }
}