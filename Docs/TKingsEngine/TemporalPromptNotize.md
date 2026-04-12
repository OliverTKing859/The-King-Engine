# Optimierung der Architektur der TKingEngine

## Was gemacht werden sollte

### Problem 1: ChunkChoord

- ChunkCoord muss Abstrahiert werden.
- Aktuell IChunkChoord wurde erstellt hat aber keine Funktion

### Problem 2: MeshManager ist nicht generisch sondern Voxelartig

- MeshManager ist für das Meshen zuständig
- Lösung: VoxelMeshBuilder unter CyA

### Problem 3: IRenderContext hat keine Verweise

## Summarys / Kommentare fehlen

- `IAssetLoader`
- `Mathematics`
- `Geometry`

- `AssetLoader`
- `OpenGLRenderContext`
- `OpenGLShaderProgram`
- `OpenGLVertexBuffer`
- `OpenGLIndexBuffer`
- `OpenGLTexture2D`
- `OpenGLTextureAtlas`

## Fehlen Summarys / Kommentare überarbeitet werden

- `ConsoleLogger`