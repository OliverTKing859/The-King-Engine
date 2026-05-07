# Todo / Bug / Optimierung Analyse: Chunk System

---

## 1. 🐛 BUGS & Kritische Probleme

| Betroffene Klasse | Priorität | Problem | Grund |
|---|---|---|---|
| `ChunkManager.cs` | 🟣 KRITISCH | Tippfehler `MarkNeightborDirty` statt `MarkNeighborDirty` | Wartungsfehler bei Refactoring, schlechte Lesbarkeit |
| `ChunkManager.cs` | 🔴 HOCH | `Update()` ruft `RemoveMesh` für jedes dirty Chunk, auch wenn Mesh identisch bleibt | Unnötige GPU-Freigaben und Neuzuordnungen |
| `ChunkManager.cs` | 🔴 HOCH | `MarkNeighborUpdated` wird nur auf dem auslösenden Chunk aufgerufen, nicht konsistent auf Nachbarn | Edge-Cases bei nicht geladenen Nachbarn führen zu Lücken |
| `GreedyChunkMeshBuilder.cs` | 🔴 HOCH | `GetBlock` und `IsNeighbourAir` rufen `IsInBounds` in jedem Hot-Path Loop auf | 4096 Iterationen mit unnötigen Method-Calls und Index-Checks |
| `ChunkGridSystem.cs` | 🟡 MITTEL | `RebuildGrid()` Logik für `activeCoords` ist umständlich | Bei häufiger Bewegung unnötige Lookups |

---

## 2. 🟤 Performance / 🔵 Speicher Leaks

| Betroffene Klasse | Priorität | Problem | Lösung |
|---|---|---|---|
| `GreedyChunkMeshBuilder.cs` | 🔴 HOCH | `verts` und `indices` Listen ohne `EnsureCapacity` — häufige interne Resizes | `ArrayPool<float>.Shared.Rent()` oder `EnsureCapacity` vor dem Loop |
| `GreedyChunkMeshBuilder.cs` | 🔴 HOCH | `new int[3]` und `new int[4][]` Allokationen pro Quad im Loop | `stackalloc Span<int>` für lokale temporäre Arrays nutzen |
| `ChunkManager.cs` | 🟡 MITTEL | `GetRenderData()` berechnet `GetChunkLocalPosition` (Matrix) pro Frame für jeden Chunk | Position cachen in `Dictionary<ChunkCoord, Vector3D<float>>` |
| `ChunkManager.cs` | 🟡 MITTEL | `yield return` in `GetRenderData()` erzeugt Iterator-Objekt pro Frame | `IReadOnlyList<(IMesh, Matrix4X4<float>)>` gepoolte Liste zurückgeben |
| `ChunkGridSystem.cs` | 🟡 MITTEL | `desiredCoords` und `toRemove` bei großem Radius (32+) teuer durch `GetHashCode` Aufrufe | `HashSet.SymmetricExceptWith` für Diff-Berechnung nutzen |
| `FlatWorldPopulator.cs` | 🟢 NIEDRIG | `SetBlock` ruft für jeden Block `MarkDirty` und `MarkNeedsToMesh` auf | Flags erst nach dem kompletten Populate-Durchlauf setzen |

---

## 3. TODOs

| Betroffene Klasse | Todo | Aufwand |
|---|---|---|
| `ChunkGridSystem.cs` | Vertical Layers — aktuell nur Y=0, 3D-Grid fehlt | 🔴 Groß |
| `ChunkManager.cs` | Async Meshing — Mesh-Generierung blockiert Hauptthread | 🔴 Groß |
| `ChunkManager.cs` | Persistence — kein Save/Load via `IChunkSerializer` | 🟡 Mittel |
| `ChunkManager.cs` | Mesh Caching — kein `DirtyMeshCache`, jedes dirty Chunk wird komplett neu gebaut | 🔴 Groß |
| `GreedyChunkMeshBuilder.cs` | LOD System — keine Mesh-Reduktion bei weiter Entfernung | 🟡 Mittel |
| `ChunkGridSystem.cs` | Dynamic Radius — fixer Radius, kein adaptiver Radius bei Spieler-Speed | 🟢 Klein |
| `FlatWorldPopulator.cs` | Biome Support — `dirtId` ist hardcoded, kein Biome-System | 🟡 Mittel |

---

## 4. Optimierungsvorschläge

### A. Direct Array Access
Ersetze `GetBlock(x, y, z)` durch direkten `chunk.blocks[x, y, z]` Zugriff im Hot-Loop von `GreedyChunkMeshBuilder`. `IsInBounds` wird ohnehin vorab geprüft — der Method-Call Overhead ist unnötig.

### B. ArrayPool für Mesh-Daten
`verts` und `indices` in `GreedyChunkMeshBuilder` mit `ArrayPool<float>.Shared` verwalten statt `List<T>` — eliminiert GC-Pressure im Hot-Path komplett.

### C. Mesh Reuse statt Rebuild
`MeshManager` sollte `RebuildMesh(meshKey, data)` anbieten statt `RemoveMesh` + `CreateMesh`. Ein `MeshPool` verhindert unnötige GPU-Allokationen bei jedem dirty Chunk.

### D. Manuelles DI — GameStartup.cs
```csharp
// ═══ Layer 1: Basis
var textureManager = new TextureManager(gl);
var meshManager = new MeshManager(gl, textureManager);

// ═══ Layer 2: Chunk
var meshBuilder = new GreedyChunkMeshBuilder(blockRegistry, visualRegistry);
var chunkManager = new ChunkManager(meshManager, meshBuilder);
var chunkGrid = new ChunkGridSystem(chunkManager, new FlatWorldPopulator(blockRegistry));

// ═══ Layer 3: Events
var eventBus = new ChunkEventBus();
chunkManager.SetEventBus(eventBus);
chunkGrid.SetEventBus(eventBus);
renderer.SubscribeToEvents(eventBus);
```
Kein `Microsoft.Extensions.DependencyInjection` — rein konstruktorbasiert.

### E. Event Bus Architektur
Statt direkter Methodenaufrufe zwischen Systemen:

| Event | Ausgelöst von | Empfänger |
|---|---|---|
| `ChunkAddedEvent` | `ChunkGridSystem` | `ChunkManager`, `Renderer` |
| `ChunkRemovedEvent` | `ChunkGridSystem` | `ChunkManager`, `MeshManager` |
| `MeshRebuildEvent` | `ChunkManager` | `RenderingSystem` |
| `PlayerPositionChangedEvent` | `CameraSystem` | `ChunkGridSystem` |

### F. HashSet Optimierung
```csharp
// Statt manueller Diff-Logik:
activeCoords.SymmetricExceptWith(desiredCoords);
```

---

## 5. Checkliste

### 🔴 Sofort
 [X] Typo `MarkNeightborDirty` → `MarkNeighborDirty` fixen
 [ ] Direct Array Access in `GreedyChunkMeshBuilder` Hot-Loop
 [ ] `ArrayPool` für `verts` und `indices` integrieren
 [ ] `MeshManager.RebuildMesh` statt Remove+Create implementieren
 [ ] Null-Check Konsistenz in `ChunkNeighborContext.GetBorderBlock`

### 🟡 Später
 [ ] Manuelles DI — Singletons in `ChunkManager` und `ChunkGridSystem` entfernen
 [ ] Event Bus `IChunkEventBus` implementieren
 [ ] Async Meshing mit Task-Pool
 [ ] Persistence via `IChunkSerializer`
 [ ] LOD System in `IChunkMeshBuilder`

### 🟢 Nice to have
 [ ] Dynamic Radius in `ChunkGridSystem`
 [ ] Biome System in `IChunkPopulator`
 [ ] Vertical Layers Y-Stacking
 [ ] SIMD für `IsNeighbourAir` Checks
 [ ] Debug Overlay für Chunk-Performance

---

## Erstellung / Aktualisierung

| Version | Datum | Beschreibung |
|---|---|---|
| 1.0 | 05-04-2026 | Zusammenführung beider Analysen, DI & Event Bus Architektur ergänzt |