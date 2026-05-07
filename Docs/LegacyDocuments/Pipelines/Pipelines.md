# KingsEngine — Alle Pipelines

> Vollständige Übersicht aller Systemflüsse. Jede Pipeline zeigt den exakten Datenpfad von Eingabe bis Ausgabe.
> Stand: Block-System + Chunk-System integriert.

---

## 1. Engine Bootstrap (Startup → Shutdown)

```
KingsEngine.Main()
  → WindowManager.Initialize()          [Silk.NET Window + GL + Input Context]
  → GameLoop erstellen                   [verdrahtet alle Events automatisch]
  → windowManager.Run()                  [blockierender Main-Loop]
      → OnLoad()                         [Initialisierung aller Manager]
      → OnUpdate() × N                   [Frame-Loop]
      → OnRender() × N                   [Render-Loop]
      → OnClose()                        [LIFO Dispose]
  → windowManager.Dispose()
```

---

## 2. Manager-Initialisierungsreihenfolge (OnLoad)

```
[01] WindowManager       → Fenster + GL-Kontext + Input-Kontext bereit
[02] RendererManager     → IRenderContext (OpenGL) + Viewport init
[03] ShaderManager       → Factory registrieren (GL-Backend erkennen)
[04] TextureManager      → Factory registrieren + BlockAtlas bauen
[05] MeshManager         → Factory registrieren
[06] InputManager        → KeyboardDevice + MouseDevice + GamepadDevice init
[07] TimeManager         → Akkumulatoren, WorldTime reset
[08] CameraManager       → Transform + Projection + MotionModel init
[09] BlockRegister       → BlockRegistry befüllen (alle Vanilla-Blöcke)
[10] BlockVisualRegister → BlockVisualRegistry befüllen (alle Vanilla-Visuals)

Dispose (LIFO): [10] → [09] → [08] → ... → [01]
```

---

## 3. Block-System Bootstrap

```
[Engine Init]
  │
  ├─ BlockRegister.RegisterAll()
  │     → BlockRegistry.Register(BlockDefinition)  pro Vanilla-Block
  │     → vergibt numerische ID (ushort) ab ID 1
  │     → ID 0 = Air (reserviert, immer zuerst)
  │
  └─ BlockVisualRegister.RegisterAll()
        → BlockVisualRegistry.Register(ResourceId, BlockVisual)  pro Block
        → cya:missing als statisches Fallback-Visual registriert
```

---

## 4. Block-Lookup (zur Laufzeit)

```
numericId (ushort, aus Chunk-Array)
  │
  ├─ BlockPalette.Resolve(numericId)
  │     → ResourceId  (z.B. "cya:grass")
  │
  ├─ BlockRegistry.Get(ResourceId)
  │     → IBlockDefinition
  │     → IsAir? → Mesh-Generierung überspringen
  │     → CollisionShape, Flags, etc.
  │
  └─ BlockVisualRegistry.Get(ResourceId)
        → IBlockVisual  (nie null — Fallback: cya:missing)
        → RenderType (Opaque / Transparent / Cutout / Liquid / Custom)
        → Textur pro BlockFace (Top, Bottom, North, South, East, West)
```

---

## 5. Frame-Loop (OnUpdate)

```
OnUpdate(rawDelta)
  │
  ├─ [Phase 1] TimeManager.BeginFrame(rawDelta)
  │               → DeltaTime berechnen (skaliert + unskaliert)
  │               → FixedTick-Akkumulator befüllen
  │               → WorldTime fortschreiben
  │
  ├─ [Phase 1] InputManager.BeginFrame()
  │               → InputState zurücksetzen (FrameStart-Flags)
  │
  ├─ [Phase 2] TimeManager.ConsumeFixedTicks()
  │               → Schleife: solange Akkumulator >= FixedDeltaTime (1/60s)
  │                   → [STUB] PhysicsSystem.Tick(fixedDt)
  │                   → [STUB] Player Logic
  │                   → [STUB] Chunk Simulation
  │               → Max. 5 Ticks pro Frame (Spiral-of-Death-Schutz)
  │
  ├─ [Phase 3] CameraManager.Update(deltaTime)
  │               → InputManager: Movement + Look Vektoren lesen
  │               → CameraMotionModel: Beschleunigung + Smoothing
  │               → CameraTransform: Position + Rotation aktualisieren
  │               → CameraWorldBinding: Chunk-Tracking + Origin-Shift
  │               → View-/Projektionsmatrix invalidieren (lazy cache)
  │
  └─ [Phase 4] InputManager.EndFrame(deltaTime)
                  → GamepadDevice.Poll()
                  → InputRegistry.ProcessActions()
                  → InputState.EndFrame() (PreviousFrame <- CurrentFrame)
```

---

## 6. Render-Loop (OnRender)

```
OnRender(deltaTime)
  │
  ├─ RendererManager.BeginFrame()
  │     → gl.Clear(Color | Depth)
  │
  ├─ ShaderManager.UseProgram("block")
  │     → State-Check (bereits aktiv? → kein redundanter GL-Call)
  │     → gl.UseProgram(id)
  │
  ├─ CameraManager → Uniforms setzen
  │     → GetVisibilityContext()          [lazy: berechnet View/Proj nur wenn dirty]
  │     → SetUniform("uView", viewMatrix)
  │     → SetUniform("uProjection", projMatrix)
  │
  ├─ TextureManager.BindAtlas("blocks")
  │     → State-Check (bereits gebunden?)
  │     → gl.BindTexture(atlasId)
  │
  ├─ [pro sichtbarem Chunk-Mesh]
  │     → chunk.IMesh.Bind()   → gl.BindVertexArray(vao)
  │     → chunk.IMesh.Draw()   → gl.DrawElements(Triangles, indexCount, ...)
  │
  └─ RendererManager.EndFrame()
        → [Swap Buffers via Silk.NET]
```

---

## 7. Chunk-Mesh-Generierung (GreedyChunkMeshBuilder)

```
Chunk (16x16x16 Block-IDs als ushort[])
  │
  └─ GreedyChunkMeshBuilder.Build(chunk, palette, blockRegistry, visualRegistry)
        │
        ├─ BuildFace() x 6  [Top, Bottom, North, South, East, West]
        │     │
        │     └─ Pro Schicht (Slice) entlang der Achse:
        │           → visited[,] Maske aufbauen
        │           → Greedy-Expansion: angrenzende gleiche Blöcke zusammenfassen
        │           → AddQuad(pos, width, height, face, blockId)
        │                 → BlockPalette.Resolve(numericId)  → ResourceId
        │                 → BlockRegistry.Get(ResourceId)    → IsAir? → skip
        │                 → BlockVisualRegistry.Get(ResourceId) → IBlockVisual
        │                 → TextureManager.GetBlockUV(texName) → AtlasRegion
        │                 → UV-Tiling (width x height x tileSize)
        │                 → 4 Vertices + 6 Indices anhängen
        │
        └─ MeshManager.CreateMesh(name)
              → mesh.Create(vertices[], indices[], VertexLayout)
              → OpenGLMesh: VAO + VBO + EBO → GPU-Upload
              → IMesh zurückgeben (GPU-ready)
```

---

## 8. Chunk-Daten & Palette

```
[Neue Welt]                              [Welt laden]
BlockPalette (leer)                      BlockPalette.Deserialize(data, registry)
  │                                              │
  ▼                                             ▼
Chunk.SetBlock(x, y, z, ResourceId)     Chunk: Block-IDs aus Datei lesen
  → BlockPalette.Register(ResourceId)   → BlockPalette.RegisterWithId(id, rid)
  → gibt numericId (ushort) zurück
  → _blocks[x + y*16 + z*256] = numericId

Chunk-Zugriff (flaches 3D-Array):
  GetBlock(x, y, z)  → _blocks[x + y*16 + z*256]
  IsAir(x, y, z)     → _blocks[idx] == 0
  InBounds(x, y, z)  → 0 <= x,y,z < 16
```

---

## 9. Camera-Pipeline

```
Input (Move/Look Vector)
  → CameraMotionModel
  │     → Geschwindigkeit + Beschleunigung berechnen
  │     → Preset je CameraMotionMode (Walk/Fly/Glider/Cinematic/Spectator/Debug)
  │
  → CameraTransform
  │     → Position += PositionDelta
  │     → Euler-Winkel (Yaw/Pitch, clamped)
  │     → Quaternion + Richtungsvektoren (Forward/Right/Up) ableiten
  │
  → CameraWorldBinding
  │     → ChunkCoord aus Weltposition ableiten
  │     → Origin-Shift bei Chunk-Wechsel (Event feuern)
  │     → Koordinatenkonvertierung Welt <-> Render-Space
  │
  → Matrix-Generierung (lazy cached)
  │     → ViewMatrix       = Matrix4X4.CreateLookAt(pos, pos+forward, up)
  │     → ProjectionMatrix = Matrix4X4.CreatePerspective(fov, aspect, near, far)
  │
  → CameraVisibilityContext (readonly snapshot)
        → Position, ViewMatrix, ProjectionMatrix
        → ViewFrustum (6-Plane-Extraktion aus ViewProjection)
        → RenderDistance
```

---

## 10. Input-Pipeline

```
Engine-Start
  WindowManager.Initialize()
    → InputManager.Initialize(IInputContext)
        → KeyboardDevice.Initialize()
        → MouseDevice.Initialize()
        → GamepadDevice.Initialize()

Pro Frame
  BeginFrame()
    → InputState.BeginFrame()
    → [Events feuern]
        KeyboardDevice  → InputState.SetKey(key, pressed)
        MouseDevice     → InputState.SetMouseButton / SetMouseDelta / SetScroll
        GamepadDevice   → InputState.SetAxis / SetButton

  EndFrame(deltaTime)
    → GamepadDevice.Poll()
    → InputRegistry.ProcessActions()
    → InputState.EndFrame()   [Current → Previous]

Abfrage
  InputAnalyzer.IsKeyHeld / IsKeyPressed / IsKeyReleased
  InputAnalyzer.GetMovementVector / GetLookVector
  InputRegistry.Action("Jump").IsActive()
```

---

## 11. Shader-Pipeline

```
WindowManager.Initialize()
  → ShaderManager.Initialize()
        → GL-Kontext erkennen → OpenGL-Factory registrieren

  → ShaderManager.LoadFromFiles("block", vertPath, fragPath)
        → AssetLoader.GetShaderPath(name)   [Cache → base → modded]
        → File.ReadAllText(vertPath / fragPath)
        → IShaderProgram.Compile(vertSrc, fragSrc)
              → gl.CreateShader(Vertex)   → CompileShader → CheckError
              → gl.CreateShader(Fragment) → CompileShader → CheckError
              → gl.CreateProgram() → AttachShader x2 → LinkProgram
              → gl.DeleteShader x2
        → shaderCache[name] = program

  → ShaderManager.UseProgram("block")
        → State-Check: bereits aktiv? → skip
        → gl.UseProgram(program.Id)

  → ShaderManager.SetUniform("uView", matrix)
        → gl.UniformMatrix4fv(location, ...)

  Dispose() → gl.DeleteProgram(id) pro gecachtem Shader
```

---

## 12. Texture & Atlas-Pipeline

```
Initialize(GlContext)
  → textureFactory = () => new OpenGLTexture2D(gl)
  → atlasFactory   = () => new OpenGLTextureAtlas(gl)

Einzeltextur
  LoadTextureFromAssets(category, name, settings?)
    → AssetLoader.GetTexturePath(name) → Cache-Check
    → ITexture.LoadFromFile()
          → StbImage → RGBA-Buffer → gl.TexImage2D → Sampler-Params → Mipmap
    → textures[name] = texture

Atlas
  BuildBlockAtlas()
    → BuildAtlasFromFolder("textures/blocks", "blocks", TextureSettings.Atlas)
          → LoadTexture x N
          → OpenGLTextureAtlas.Build()
                → [1] Alle Images via StbImage laden
                → [2] Power-of-2 Groesse berechnen (256–4096)
                → [3] Grid-Packing: Pixel-Copy in Atlas-Buffer
                → [4] gl.TexImage2D(atlasBuffer) + Mipmap
          → AtlasRegion pro Textur (UVMin, UVMax)
    → atlases["blocks"] = atlas

Binden (State-optimiert)
  BindAtlas("blocks") → bereits gebunden? → skip → gl.BindTexture(atlas.Id)

UV-Zugriff
  GetBlockUV("grass_top") → AtlasRegion { UVMin, UVMax, PixelX/Y, Width, Height }
```

---

## 13. Mesh-Pipeline

```
MeshManager.Initialize(GlContext)
  → meshFactory = (name) => new OpenGLMesh(gl, name)

CreateMesh(name) → meshFactory(name) → IMesh → meshCache[name]

mesh.Create(vertices, indices, layout)
  → gl.GenVertexArray() → BindVertexArray(vao)
  → OpenGLVertexBuffer.SetData(vertices)   [VBO]
  → SetupVertexAttributes(layout)          [VertexAttribPointer pro Attribut]
  → OpenGLIndexBuffer.SetData(indices)     [EBO]
  → gl.BindVertexArray(0)

Render
  mesh.Bind() → gl.BindVertexArray(vao)
  mesh.Draw() → gl.DrawElements(Triangles, indexCount, UnsignedInt, 0)

Dispose
  MeshManager.Dispose()
    → alle meshCache.Values → mesh.Dispose()
        → gl.DeleteVertexArray(vao)
        → gl.DeleteBuffer(vbo / ebo)
```

---

## 14. Asset-Auflösung (AssetLoader)

```
GetShaderPath("block") / GetTexturePath("grass") etc.
  │
  ├─ PathCache[name]? → return cached path
  ├─ Suche: assets/base/{subfolder}/   (rekursiv) → match → Cache → return
  ├─ Suche: assets/modded/{subfolder}/ (rekursiv) → match → Cache → return
  └─ Nicht gefunden → Logger.Error → return string.Empty
```

---

## 15. World-Scheduler (Frame-Budget)

> Infrastruktur vollständig — Verarbeitungslogik noch nicht implementiert.

```
RequestChunkLoad(coord)  → chunkQueue.Enqueue(job, priority)
RequestSimulation(job)   → simulationQueue.Enqueue(job, priority)

ProcessFrame(deltaTime)
  ├─ Budget ~8ms, Deadline = Stopwatch.Now + Budget
  ├─ ProcessTask(ChunkLoad,   slice) → ProcessChunkLoad()    [STUB]
  ├─ ProcessTask(ChunkMesh,   slice) → ProcessChunkMesh()    [STUB]
  ├─ ProcessTask(BlockUpdate, slice) → ProcessBlockUpdates() [STUB]
  ├─ ProcessTask(Lightning,   slice) → ProcessLightning()    [STUB]
  └─ ProcessTask(Entities,    slice) → ProcessEntities()     [STUB]

ProcessTask(type, budget)
  → while queue.Count > 0 && verbleibend > 0.5ms
  │     → job = queue.Dequeue() → Process*(job)
  └─ Early-Exit bei Budget-Erschoepfung
```

---

## 16. WorldRelevanceFilter

> Noch nicht in den GameLoop integriert — eigenstaendiges System in Vorbereitung.

```
UpdateFromCamera(CameraVisibilityContext)
  → cameraPos = context.Position
  → frustum   = context.ViewFrustum

ShouldLoad(chunk)     → dist <= LoadRadius²     (32 Chunks)
ShouldRender(chunk)   → dist <= RenderRadius²   (16) AND frustum.Intersects(AABB)
ShouldSimulate(chunk) → dist <= SimRadius²      (24) OR chunk.Metadata.HasWater
ShouldUnload(chunk)   → dist >  UnloadRadius²   (40) AND NOT HasActiveEntities

UpdateChunkPriority(job)
  → isVisible = frustum.Intersects(GetChunkAABB(coord))
  → job.UpdatePriority(cameraChunk, isVisible)
```

---

## 17. Time-Pipeline

```
BeginFrame(rawDelta)
  → rawDelta clamp (max 0.1s)
  → DeltaTime         = rawDelta x SimulationTimeScale
  → UnscaledDeltaTime = rawDelta
  → TotalTime        += UnscaledDeltaTime
  → WorldTime        += rawDelta x WorldTimeScale  (falls !IsWorldPaused)
  → FixedAccumulator += rawDelta

ConsumeFixedTicks()
  → while FixedAccumulator >= FixedDeltaTime (1/60s) AND tickCount < 5
  │     → FixedAccumulator -= FixedDeltaTime
  │     → yield FixedDeltaTime
  └─ InterpolationAlpha = FixedAccumulator / FixedDeltaTime
```

---

## 18. Window-Lifecycle

```
WindowSettings (Titel, Aufloesung, VSync, Fullscreen, GL-Version)
  → WindowManager.Initialize()
  → Silk.NET Window.Create(WindowOptions)
  → window.Load    → HandleLoad()
  │                    → GL.GetApi(window)      → GlContext bereit
  │                    → window.CreateInput()   → IInputContext bereit
  │                    → CenterWindow()
  │                    → Loaded?.Invoke()       → GameLoop.OnLoad()
  → window.Update  → Updated?.Invoke(dt)        → GameLoop.OnUpdate()
  → window.Render  → Rendered?.Invoke(dt)       → GameLoop.OnRender()
  → window.Resize  → OnResize?.Invoke(size)     → RendererManager.SetViewport()
  → window.Closing → OnClose?.Invoke()          → GameLoop.OnClose()
  → windowManager.Run()   [blockiert]
  → windowManager.Dispose()
```

---

*KingsEngine · C# .NET 10 · Silk.NET · OpenGL 4.6 · Vulkan abstraction layer prepared*
