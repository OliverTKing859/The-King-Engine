using Create_your_Adventure.Source.Engine.Mesh;
using Create_your_Adventure.Source.Engine.Texture;
using Silk.NET.Maths;

namespace Create_your_Adventure.Source.Engine.World.Chunk
{
    public class ChunkMeshBuilder
    {
        // ══════════════════════════════════════════════════
        // FACE DEFINITIONS
        // Each Face: 4 Vertices (Quad), 5 floats each  (X Y Z U V)
        // ══════════════════════════════════════════════════

        // ═══ Offset vectors per face (local space, 1x1x1 block)
        private static readonly Vector3D<float>[][] FaceVertices = new[]
        {
            // ═══ +Y (Top)
            new[]
            {
                new Vector3D<float>( 0, 1, 0 ), new Vector3D<float>( 1, 1, 0 ),
                new Vector3D<float>( 1, 1, 1 ), new Vector3D<float>( 0, 1, 1)
            },
            
            // ═══ -Y (Bottom)
            new[]
            {
                new Vector3D<float>( 0, 0, 1 ), new Vector3D<float>( 1, 0, 1 ),
                new Vector3D<float>( 1, 0, 0 ), new Vector3D<float>( 0, 0, 0 )
            },

            // ═══ +Z (Front)
            new[]
            {
                new Vector3D<float>( 0, 0, 1 ), new Vector3D<float>( 1, 0, 1 ),
                new Vector3D<float>( 1, 1, 1 ), new Vector3D<float>( 0, 1, 1 )
            },

            // ═══ -Z (Back)
            new[]
            {
                new Vector3D<float>( 1 ,0 ,0 ), new Vector3D<float>( 0, 0, 0 ),
                new Vector3D<float>( 0, 1, 0 ), new Vector3D<float>( 1, 1, 0 )
            },

            // ═══ +X (Right)
            new[]
            {
                new Vector3D<float>( 1, 0, 1 ), new Vector3D<float>( 1, 0, 0 ),
                new Vector3D<float>( 1, 1, 0 ), new Vector3D<float>( 1, 1, 1 )
            },
            
            // ═══ -X (Left)
            new[]
            {
                new Vector3D<float>( 0, 0, 0 ), new Vector3D<float>( 0, 0, 1 ),
                new Vector3D<float>( 0, 1, 1 ), new Vector3D<float>( 0, 1, 0 )
            },
        };

        private static readonly (float u, float v)[] FaceUVs = new[]
        {
            ( 0f, 1f ), ( 1f, 1f ), ( 1f, 0f ), ( 0f, 0f )
        };

        // ══════════════════════════════════════════════════
        // BUILD
        // ══════════════════════════════════════════════════
        public IMesh Build(Chunk chunk, string meshName)
        {
            var verts = new List<float>();
            var indices = new List<uint>();
            uint baseIndex = 0;

            for ( int x = 0; x < Chunk.Size; x++ )
                for ( int y = 0; y < Chunk.Size; y++ )
                    for ( int z = 0; z < Chunk.Size; z++ )
                    {
                        byte blockId = chunk.GetBlock(x, y, z);
                        if (blockId == 0) continue; // ═══ Skip Air

                        // ═══ UV from Atlas — blockId 1 = “dirt” hardcoded for now,
                        // ═══ later: BlockRegistry.GetName(blockId
                        var region = TextureManager.Instance.GetBlockUV("dirt");

                        for ( int face = 0; face < 6; face++ )
                        {
                            // ═══ (Coming soon: Neighbor Check for Face Culling)
                            AddFace(verts, indices, ref baseIndex,
                                x, y, z, face, region.U0, region.V0, region.U1, region.V1
                                );

                        }
                    }

            // ═══ Empty chunk → Return empty mesh
            var mesh = MeshManager.Instance.CreateMesh(meshName);

            if (verts.Count > 0)
                mesh.Create(verts.ToArray(), indices.ToArray(),
                    VertexLayout.PositionTexCoord()
                    );

            return mesh;
        }

        // ══════════════════════════════════════════════════
        // HELPERS
        // ══════════════════════════════════════════════════
        private static void AddFace(
            List<float> verts, List<uint> indices, ref uint baseIndex,
            int bx, int by, int bz, int face,
            float u0, float v0, float u1, float v1
            )
        {
            var corners = FaceVertices[face];

            // ═══ UV corners compatible with the Atlas region
            (float u, float v)[] uvs =
            {
                ( u0, v1 ), ( u1, v1 ), ( u1, v0 ), ( u0 , v0 )
            };

            for ( int i = 0; i < 4; i++ )
            {
                var pos = corners[i];
                verts.Add(bx + pos.X);
                verts.Add(by + pos.Y);
                verts.Add(bz + pos.Z);
                verts.Add(uvs[i].u);
                verts.Add(uvs[i].v);
            }

            // ═══ Two triangles per quad
            indices.Add(baseIndex + 0);
            indices.Add(baseIndex + 1);
            indices.Add(baseIndex + 2);
            indices.Add(baseIndex + 2);
            indices.Add(baseIndex + 3);
            indices.Add(baseIndex + 0);

            baseIndex += 4;
        }
    }
}
