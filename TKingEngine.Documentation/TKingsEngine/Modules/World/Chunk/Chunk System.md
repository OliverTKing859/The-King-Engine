# Dokumentation Titel: Chunk System

## Kurzbeschreibung
Das Chunk-System ist der Kern der Voxel-Weltverwaltung, der eine unendliche Welt in feste 16x16x16 große Einheiten (Chunks) partitioniert. Es besteht aus einer Singleton-basierten Registry (`ChunkManager`), die den Lebenszyklus (Laden/Entladen) steuert, sowie einem `ChunkGridSystem`, das eine dynamische Sichtbarkeitszelle um den Spieler herum verwaltet. Die Systemarchitektur trennt strikt die Datenlogik (Blöcke) von der Geometrie-Erstellung (Meshing) und ermöglicht performante Rendering-Ergebnisse durch greedy Meshing und Cross-Chunk-Face-Rendering.

---

## Zweck
Das Ziel ist es, eine performante, skalierbare und modular erweiterbare Basis für eine Voxel-Welt zu schaffen. Es muss in der Lage sein, große Welten ohne Performance-Einbrüche darzustellen, indem es nur den für den Spieler relevanten Bereich in den Arbeitsspeicher lädt und die Geometrie so weit wie möglich optimiert (versteckte Flächen entfernen, große Quads bilden).

---

## Verantwortlichkeiten

*   **ChunkCoord**: Stellt den eindeutigen, speicherfreundlichen Index für Chunks im 3D-Gitter dar.
*   **Chunk**: Representiert die 16x16x16 Datenstruktur, speichert Block-IDs (ushort) und verwaltet Dirty/Dirtying-Flags.
*   **ChunkManager**: Singleton-Registry für alle aktiven Chunks, verwaltet das Mesh-System von Chunks und koordiniert Update-Zyklen.
*   **ChunkGridSystem**: Überwacht die Spielerposition, entscheidet über Lade- und Entlade-Operationen basierend auf einem Radius.
*   **IChunkPopulator**: Definiert Schnittstellen für verschiedene Weltgenerierungstypen (z.B. Flat, Noise).
*   **IChunkMeshBuilder**: Definiert Schnittstellen für die Geometrie-Erstellung (Naiv vs. Greedy).
*   **ChunkNeighborContext**: Paketiert Referenzen auf direkte Nachbarn für Cross-Chunk-Abfragen ohne globale Suche.

### Nicht-Verantwortlichkeiten

*   **Kein Rendering**: Das System rendert nicht selbst; es gibt nur Render-Daten (Meshes) und Modells Matrizen an das Rendering-System zurück.
*   **Keine Persistenz**: Das System speichert Chunks nicht direkt auf die Festplatte (dafür müsste `ChunkManager` erweitert werden).
*   **Kein Biome-System**: Das aktuelle `FlatWorldPopulator`-Implementierung ignoriert Biome; die Logik dafür ist als TODO markiert.
*   **Kein Async-Streaming**: Der Ladevorgang ist synchron und blockierend innerhalb des `Update`-Zyklus (für den Prototyp).

---

## Architektur

*   **Pattern**: Singleton-Management (`ChunkManager`, `ChunkGridSystem`) mit Strategien für Populatoren und Mesh-Buildern (Interface `I...`).
*   **Datenfluss**:
    1.  `ChunkGridSystem` bestimmt `which` Chunks benötigt werden.
    2.  `ChunkManager` instanziiert `Chunk`-Objekte und speichert sie in einem Dictionary.
    3.  `ChunkGridSystem` wendet `IChunkPopulator` an.
    4.  `ChunkManager.Update()` prüft Flags und delegiert an `IChunkMeshBuilder`.
    5.  `IChunkMeshBuilder` nutzt `ChunkNeighborContext` für Culling und erstellt Meshes.
*   **Speicher**: Chunk-Daten liegen in einem `ushort[,,]` Array (4096 Blöcke pro Chunk). Meshes werden zentral im `MeshManager` gepuffert.

---

## Datenstrukturen

```csharp
// ChunkCoord: Werttyp (struct), immutable, nutzt long für Weltkoordinaten
public readonly struct ChunkCoord 
{
    public readonly long X;
    public readonly long Y;
    public readonly long Z;
}

// Chunk: Hauptdatenklasse
public class Chunk
{
    public readonly ChunkCoord Coord;
    public bool IsDirty;
    public bool NeedsToMesh;
    public bool NeedsNeighborUpdate;
    private readonly ushort[,,] blocks; // 16x16x16
}

// ChunkNeighborContext: Daten-Packet für Nachbarn
public readonly struct ChunkNeighborContext
{
    public readonly Chunk? PosX, NegX, PosY, NegY, PosZ, NegZ;
}
```

---

## Pipeline des Systems

### Pipeline

```mermaid
graph TD
    A[GameLoop Start] --> B[CameraManager Updates PlayerPos]
    B --> C[ChunkGridSystem.Update]
    C --> D{Center Changed?}
    D -- Yes --> E[Calculate Active Chunks]
    D -- No --> F[Skip Grid Rebuild]
    E --> G[Unload Out of Bounds]
    E --> H[Load New Chunks]
    H --> I[IChunkPopulator.Populate]
    I --> J[Add Chunk to Manager]
    G --> J
    J --> K[ChunkManager.Update]
    K --> L[Pass 1: Propagate Neighbor Flags]
    L --> M[Pass 2: Mesh Rebuild if NeedsToMesh]
    M --> N[Generate Mesh Greedy/Naive]
    N --> O[MeshManager Cache]
    O --> P[GameLoop Render Pass]
```

### Pipeline Beschreibung

1.  **Init & Update Start**: Der Spieler bewegt sich. `ChunkGridSystem` prüft, ob die Zentrumschunk-Position (Spieler-Position) sich geändert hat.
2.  **Grid Rebuild**: Wenn sich die Position geändert hat:
    *   Berechnet das gewünschte Set an Chunks im Radius.
    *   Entfernt Chunks, die nicht mehr im Radius sind (`ChunkManager.RemoveChunk`).
    *   Erstellt neue `Chunk` Objekte, ruft `Populator.Populate()` auf und registriert sie.
3.  **Mesh Update**:
    *   **Pass 1**: Chunks mit `NeedsNeighborUpdate` geben ihre Nachbarflags an direkte Nachbarn weiter (Cascade), um Konsistenz an Rändern sicherzustellen.
    *   **Pass 2**: Chunks mit `NeedsToMesh` werden an den MeshBuilder übergeben. Der Builder erhält den `Chunk` und einen `ChunkNeighborContext` (Referenzen auf 6 direkte Nachbarn).
4.  **Rendering**: `GetRenderData` liefert eine Liste von Meshes und ihren Positions-Matrizen für das Rendering-System.

---

## Inputs / Outputs

### Inputs

*   `ChunkCoord cameraChunk`: Aktuelle Position des Spielers (Spieler-Chunk-Koordinaten).
*   `IChunkPopulator`: Instanzierung einer Generierungsschnittstelle (z.B. `FlatWorldPopulator`).
*   `IChunkMeshBuilder`: Schnittstelle für die Mesh-Generierung (z.B. `GreedyChunkMeshBuilder`).
*   `ChunkCoord coord`: Zielkoordinate für spezifische Operationen (Add/Get).

### Outputs

*   `IEnumerable<(IMesh, Matrix4X4<float>)>`: Render-Daten (Mesh und Transformationsmatrix) für den Render-Loop.
*   `Chunk`: Das instanziierte Chunk-Objekt (in der Registry).
*   `int Count`: Gesamtzahl der geladenen Chunks.
*   `ushort`: Block-ID bei Abfragen.

---

## Abhängigkeiten

*   `Create_your_Adventure.Source.Debug.Logger`: Für Logging.
*   `Create_your_Adventure.Source.Engine.Mesh`: `MeshManager`, `IMesh`.
*   `Create_your_Adventure.Source.Engine.Texture`: `TextureManager` (für UV-Mapping).
*   `Create_your_Adventure.Source.Engine.World.Block`: `IBlockRegistry`, `ResourceId` (für Block-Typen).
*   `Silk.NET.Maths`: `Matrix4X4`, `Vector3D`.

---

## State / Determinismus

*   **Deterministisch**: Ja. Bei gleicher `cameraChunk` und gleichem Radius wird immer dieselbe Set von Chunks geladen und generiert.
*   **Frame-Dependent**: Der `ChunkManager.Update()` muss *einmal pro Frame* aufgerufen werden, um Mesh-Updates zu verarbeiten.
*   **Reaktiv**: Das System reagiert sofort auf `IsDirty` oder `NeedsToMesh` Flags, die durch Blockänderungen gesetzt werden.

## Constraints (falls vorhanden)

*   **Performance Limits**: 
    *   Chunk-Größe fest auf 16x16x16 (4096 Blöcke).
    *   Meshing muss im Update-Loop schnell sein (daher Greedy Algorithmus).
    *   Keine Allokationen im Hot-Path (`ChunkGridSystem` reused `HashSet`/`List` Buffers).
*   **Memory**: Chunks sind im RAM (nicht auf Festplatte). `ChunkCoord` nutzt `long` für Weltkoordinaten (unterstützt sehr große Welten).
*   **Thread Safety**: Aktuell nicht thread-safe (Singletons nutzen direkte Instanzen). Meshing und World-Update laufen synchron im Hauptthread.

---

## Fehlerfälle / Edge Cases

*   **Nachbar nicht geladen**: Wenn ein Nachbar-Chunk nicht geladen ist, wird `GetBorderBlock` als `0` (Luft) behandelt. Dies stellt sicher, dass die Kante des Chunks sichtbar bleibt (kein Loch in der Welt).
*   **Out-of-Bounds Access**: Die Methode `GetBlock` wirft keine Exceptions bei falschen Indices, sondern gibt sicher `0` zurück (via `IsInBounds` Checks).
*   **Leeres Mesh**: Wenn ein Chunk nur aus Luft besteht oder nicht geladen wird, wird ein leeres Mesh erstellt oder nicht generiert.

---

## Erweiterbarkeit

*   **Neue Weltgenerierung**: Implementiere `IChunkPopulator` mit eigenem Noise-Algorithmus (Perlin, Simplex).
*   **Andere Meshing-Algorithmen**: Implementiere `IChunkMeshBuilder` für alternative Algorithmen (z.B. Voxel-Occlusion-Culling, LOD).
*   **Vertical Layers**: Das `ChunkGridSystem` ist aktuell auf `Y=0` beschränkt (2D-Grid um Spieler). Für 3D-Welten muss die Y-Iteration im `RebuildGrid` erweitert werden.
*   **Async Loading**: Der `Update`-Methoden ist synchron. Für sehr große Welten könnte `AddChunk` asynchron ausgeführt werden, um Hänger zu vermeiden.

---

## Coding Konventionen

*   **Naming**: `ChunkCoord` (Position), `Chunk` (Daten), `ChunkManager` (Registrierung).
*   **Flags**: Verwendung von `bool` mit privaten Settern (`IsDirty`, `NeedsToMesh`), um explizite `MarkDirty()`/`MarkClean()` Methoden zu erzwingen.
*   **Comments**: Block-Kommentare trennen Logik-Blöcke durch ASCII-Linien (`═════════`).
*   **Interfaces**: Alle externen Abhängigkeiten (Populator, MeshBuilder, Provider) sind über Interfaces definiert.

---

## Offene Punkte / TODOs

*   **Vertical Layers**: Aktuell ist das `ChunkGridSystem` nur in der XZ-Ebene. Y-Schichtung (Höhenlayer) muss implementiert werden.
*   **Streaming**: Ladevorgänge sind synchron. Async-Laden von Chunks (Disk -> RAM -> Mesh) fehlt.
*   **Biome Generation**: `FlatWorldPopulator` ist ein Platzhalter. Biome-System (Temperatur, Feuchte) und `ChunkMetadata` müssen integriert werden.
*   **Persistence**: Keine Funktion zum Speichern/Laden der Welt auf Festplatte.
*   **Optimierung**: UV-Mapping für geteilte Texturen (Tile-Logic) ist implementiert, aber `TextureManager` Integration muss vollständig getestet werden.

*   **ChunkState** (geplant):
    - Created
    - Populated
    - Dirty
    - MeshingQueued
    - Meshed
    - Active

---

## Erstellung / Aktualisierung der Dokumentation
| Version | Datum | Kurze Beschreibung |
|---|---|---|
| 1.0 | 05-04-2026 | Ursprüngliche Erstellung basierend auf Source-Code Analyse |

## Bekannte Probleme / Limitierungen

* Singleton Pattern macht Unit-Testing schwierig
* Synchrones Meshing kann bei vielen Dirty-Chunks 
  einen Frame-Hänger verursachen