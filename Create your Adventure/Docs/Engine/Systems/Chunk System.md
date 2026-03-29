# Chunk & GreedyChunkMeshBuilder – Chunk-System DEUTSCH

> Verwendende Systeme: WorldManager, ChunkManager, RenderPipeline, MeshManager

## Zweck

Verwaltet die Aufteilung der Spielwelt in 16×16×16-Block-Segmente (Chunks) und generiert daraus optimierte Render-Meshes mittels Greedy-Meshing. Reduziert die Polygonanzahl durch das Zusammenfassen angrenzender, gleichartiger Blockflächen in größere Quads.

---

## Verantwortlichkeiten

- Speicherung und Verwaltung von Block-IDs im 3D-Array pro Chunk
- Bereitstellung von Block-Zugriff, Bounds-Prüfung und Luft-Erkennung
- Generierung optimierter Chunk-Meshes mit Greedy-Meshing
- Korrekte UV-Tiling-Berechnung für Textur-Wiederholung über zusammengefasste Faces
- Auflösung von Block-IDs zu Textur-Atlas-Regionen über Palette und Registries
- Übergabe fertiger Mesh-Daten an den MeshManager für GPU-Upload

---

## Architektur

- **Chunk** – Reiner Datenbehälter (Data Class). Kein Verhalten außer Block-Zugriff und Bounds-Prüfung.
- **GreedyChunkMeshBuilder** – Zustandsbehafteter Builder (Builder Pattern). Verarbeitet einen Chunk und gibt ein `IMesh` zurück. Abhängig von drei Interfaces für Block-Auflösung.

---

## Pipeline

`Chunk (Blockdaten)` → `GreedyChunkMeshBuilder.Build()` → `BuildFace() × 6 Achsen` → `AddQuad() (Vertices + Indices)` → `MeshManager.CreateMesh()` → `IMesh (GPU-ready)`

---

## Abhängigkeiten

- `MeshManager` – Erstellt und verwaltet GPU-Meshes
- `IBlockRegistry` – Liefert Block-Definitionen anhand globaler Resource-IDs
- `IBlockVisualRegistry` – Liefert visuelle Daten (Textur pro Face) für Block-Definitionen
- `IBlockPalette` – Übersetzt chunk-lokale Block-IDs in globale Resource-IDs
- `TextureManager` – Liefert Atlas-UV-Regionen anhand von Textur-Namen
- `ChunkCoord` – Identifiziert die Position eines Chunks im Weltgitter
- `IMesh` – Interface für erstellte Mesh-Objekte

---

## Geplante Implementierungen

- Neighbor-Chunk-Abfragen bei Chunk-Grenzen für korrekte Face-Culling-Berechnung
- Dirty-Flag oder Event in `Chunk.SetBlock` für automatisches Re-Meshing bei Blockänderungen
- Thread-sichere Puffer in `Build()` statt instanzgebundener Felder (`verts`, `indices`, `baseIndex`)
- Debug-Bounds-Prüfung in `GetBlock` und `SetBlock`
- `IsEmpty()`-Methode in `Chunk` für Early-Exit bei leeren Chunks
- Entfernung des ungenutzten `bool _`-Parameters aus `BuildFace`
- Pre-allozierte Puffer statt `List<float>` / `List<uint>` zur GC-Reduzierung
- Benannte Konstanten für Achsen (`AxisX`, `AxisY`, `AxisZ`) und Richtungen (`Positive`, `Negative`)

---

## Zukünftige Ideen

- Run-Length-Encoding (RLE) zur Speicherkompression homogener Chunks
- Level-of-Detail (LOD) – vereinfachte Meshes für entfernte Chunks
- Chunk-Serialisierung und -Deserialisierung für Welt-Persistenz
- Asynchrones Meshing im Hintergrund-Thread für flüssiges Laden