# Block System - DEUTSCH

## Zweck

Das Block System verwaltet alle Blocktypen in der Spielwelt — von der Definition und Registrierung über die visuelle Darstellung bis hin zur kompakten Chunk-Speicherung. Es bildet die Grundlage für Rendering, Kollision, Modding und Welt-Serialisierung.

---

## Verantwortlichkeiten

- Blocktypen definieren (ID, Kollision, Gameplay-Flags)
- Blocktypen und Visuals zentral registrieren und per ID nachschlagen
- Numerische IDs für kompakte Chunk-Speicherung (ushort/int) verwalten
- Visuelle Eigenschaften (Texturen pro Face, RenderType) bereitstellen
- Palette-Mapping für Save/Load erhalten
- Fallback-Verhalten bei fehlenden Blöcken (Missing Block, Debug Visual)
- Mod-Kompatibilität durch Namespace-basierte ResourceIds sicherstellen

---

## Architektur

**Definition / Data Layer**
- `IBlockDefinition` / `BlockDefinition` — immutable Block-Typ-Daten
- `IBlockVisual` / `BlockVisual` — immutable visuelle Eigenschaften pro Block
- `ResourceId` — Namespace:Path-Identifier als Value Type

**Registry Layer**
- `BlockRegistry` — globale Registrierung aller Blockdefinitionen mit numerischer ID
- `BlockVisualRegistry` — globale Registrierung aller Block-Visuals, nie null (Fallback)
- `BlockPalette` — pro-Chunk-Mapping zwischen kompakten IDs und ResourceIds

**Bootstrap Layer**
- `BlockRegister` — registriert alle Vanilla-Blöcke (statische readonly Felder)
- `BlockVisualRegister` — registriert alle Vanilla-Block-Visuals

**Enums**
- `BlockRenderType` — Render-Pass-Zuweisung (Opaque, Transparent, Cutout, Liquid, Custom)
- `BlockFace` — sechs Würfelseiten für Textur-Zuweisung und Mesh-Generierung
- `CollisionShape` — Kollisionsform (None, Full, Custom)

---

## Pipeline

```
[Engine Init]
     |
     v
[BlockRegister.RegisterAll → BlockRegistry]
     |
     v
[BlockVisualRegister.RegisterAll → BlockVisualRegistry]
     |
     v
[Welt laden / generieren]
     |
     +--> [Neue Welt]                    [Welt laden]
     |    BlockPalette (leer)             BlockPalette.Deserialize(savedData, registry)
     |         |                                   |
     v         v                                   v
[Chunk: Block setzen]               [Chunk: Block-IDs aus Datei lesen]
BlockPalette.Register(ResourceId)   BlockPalette.RegisterWithId(id, resourceId)
→ gibt numericId zurück                            |
     |                                             v
     v                              [Palette: numericId → ResourceId]
[Chunk speichert ushort/int IDs]
     |
     v
[MeshBuilder: Chunk rendern]
numericId → BlockRegistry.Get → IBlockDefinition (IsAir? überspringen)
         → BlockVisualRegistry.Get → IBlockVisual (Texturen, RenderType, CullFace)
         → Geometry generieren pro Face
```

---

## Abhängigkeiten

- `ResourceId` — Basis-Identifier für alle Block-Lookups
- `BlockRegistry` — Quelle für alle BlockDefinition-Lookups
- `BlockVisualRegistry` — Quelle für alle Render-Entscheidungen
- `BlockPalette` — Brücke zwischen Chunk-Storage und globalem Registry
- `Logger` — Diagnostik in Registry, Palette und Visual-Registry
- `IBlockRegistry` / `IBlockVisualRegistry` / `IBlockPalette` — Interface-Abstraktionen für Testbarkeit und Modding

---

## Geplante Implementierungen

**Bugs / Inkonsistenzen**
- `BlockVisualRegistry.Register()`: überspringt Duplikate statt sie zu überschreiben — widerspricht dem Interface-Vertrag (Texture Pack Switching kaputt)
- `BlockVisual`: private Felder sind nicht `readonly` — Immutability nicht vollständig erzwungen
- `BlockRegistry`: kein Guard gegen doppelte Air-Registrierung (ID 0 überschreibbar)
- `ResourceId.TryParse` vs `Parse`: asymmetrisches Verhalten beim Default-Namespace — potenzieller Save/Load-Bug
- `ResourceId`: kein Null-Guard im Konstruktor und in `Parse` / `TryParse`
- `ResourceId.FullName`: wiederholte String-Allokation statt einmaligem Caching im Konstruktor

**Fehlende Systeme**
- `Custom CollisionShape`: Enum-Wert existiert, aber keine Datenstruktur (AABB, ConvexHull)
- Save/Load-Anbindung: `BlockPalette.Serialize()` / `Deserialize()` sind implementiert, aber noch nicht an ein Save-System angeschlossen
- Initialization-Guard: kein Schutz gegen Late-Registration nach Engine-Init

**Organisation**
- `BlockPalette` und `BlockRegistry` sind nicht miteinander verknüpft — Air@ID0 muss manuell in beiden Systemen konsistent gehalten werden
- `cya:missing` wird in `BlockVisualRegistry` als statisches Fallback-Visual und zusätzlich durch `BlockVisualRegister.RegisterAll()` registriert — redundante Dopplung

---

## Zukünftige Ideen

- **Texture Pack System**: visuelle Overrides zur Laufzeit über `BlockVisualRegistry` (Grundlage vorhanden, Override-Logik fehlt)
- **Liquid Rendering**: spezieller Render-Pass mit UV-Animation, Normalmap und Refraktion (`BlockRenderType.Liquid` definiert, kein Shader-Hook vorhanden)
- **Custom Renderer für Mods**: `BlockRenderType.Custom` als Einstiegspunkt für Mod-spezifische Render-Logik (Interface fehlt noch)
- **Biome-abhängige Texturen**: Visuals könnten Biome-Tint-Farben unterstützen (z.B. Gras, Blätter)
- **Block State System**: Erweiterung von `BlockDefinition` um Zustandsvarianten (z.B. Facing, powered, waterlogged)
- **LOD-Support**: unterschiedliche Visuals je nach Render-Distanz (grobe Geometrie für weit entfernte Chunks)

---
---

# Block System - ENGLISH

<!-- Keep the documentation short and technical. -->
<!-- Used by: World, Chunk, MeshBuilder, SaveLoad, ModLoader -->

## Purpose

The Block System manages all block types in the game world — from definition and registration to visual representation and compact chunk storage. It forms the foundation for rendering, collision, modding, and world serialization.

---

## Responsibilities

- Define block types (ID, collision, gameplay flags)
- Centrally register and look up block types and visuals by ID
- Manage numeric IDs for compact chunk storage (ushort/int)
- Provide visual properties (per-face textures, RenderType)
- Preserve palette mapping for save/load
- Handle fallback behaviour for missing blocks (Missing Block, Debug Visual)
- Ensure mod compatibility through namespace-based ResourceIds

---

## Architecture

**Definition / Data Layer**
- `IBlockDefinition` / `BlockDefinition` — immutable block type data
- `IBlockVisual` / `BlockVisual` — immutable visual properties per block
- `ResourceId` — namespace:path identifier as value type

**Registry Layer**
- `BlockRegistry` — global registration of all block definitions with numeric IDs
- `BlockVisualRegistry` — global registration of all block visuals, never null (fallback)
- `BlockPalette` — per-chunk mapping between compact IDs and ResourceIds

**Bootstrap Layer**
- `BlockRegister` — registers all vanilla blocks (static readonly fields)
- `BlockVisualRegister` — registers all vanilla block visuals

**Enums**
- `BlockRenderType` — render pass assignment (Opaque, Transparent, Cutout, Liquid, Custom)
- `BlockFace` — six cube faces for texture assignment and mesh generation
- `CollisionShape` — collision shape (None, Full, Custom)

---

## Pipeline

```
[Engine Init]
     |
     v
[BlockRegister.RegisterAll → BlockRegistry]
     |
     v
[BlockVisualRegister.RegisterAll → BlockVisualRegistry]
     |
     v
[World load / generate]
     |
     +--> [New World]                    [Load World]
     |    BlockPalette (empty)            BlockPalette.Deserialize(savedData, registry)
     |         |                                   |
     v         v                                   v
[Chunk: place block]                [Chunk: read block IDs from file]
BlockPalette.Register(ResourceId)   BlockPalette.RegisterWithId(id, resourceId)
→ returns numericId                                |
     |                                             v
     v                              [Palette: numericId → ResourceId]
[Chunk stores ushort/int IDs]
     |
     v
[MeshBuilder: render chunk]
numericId → BlockRegistry.Get → IBlockDefinition (IsAir? skip)
         → BlockVisualRegistry.Get → IBlockVisual (textures, RenderType, CullFace)
         → generate geometry per face
```

---

## Dependencies

- `ResourceId` — base identifier for all block lookups
- `BlockRegistry` — source for all BlockDefinition lookups
- `BlockVisualRegistry` — source for all render decisions
- `BlockPalette` — bridge between chunk storage and global registry
- `Logger` — diagnostics in registry, palette and visual registry
- `IBlockRegistry` / `IBlockVisualRegistry` / `IBlockPalette` — interface abstractions for testability and modding

---

## Planned Implementations

**Bugs / Inconsistencies**
- `BlockVisualRegistry.Register()`: skips duplicates instead of overriding — breaks interface contract (Texture Pack Switching broken)
- `BlockVisual`: private fields are not `readonly` — immutability not fully enforced
- `BlockRegistry`: no guard against duplicate Air registration (ID 0 overwritable)
- `ResourceId.TryParse` vs `Parse`: asymmetric behaviour for default namespace — potential save/load bug
- `ResourceId`: no null guard in constructor and in `Parse` / `TryParse`
- `ResourceId.FullName`: repeated string allocation instead of caching once in constructor

**Missing Systems**
- `Custom CollisionShape`: enum value exists but no data structure (AABB, ConvexHull)
- Save/Load integration: `BlockPalette.Serialize()` / `Deserialize()` implemented but not yet wired to a save system
- Initialization guard: no protection against late registration after engine init

**Organisation**
- `BlockPalette` and `BlockRegistry` are not linked — Air@ID0 must be kept consistent manually across both systems
- `cya:missing` is registered both as a static fallback in `BlockVisualRegistry` and again via `BlockVisualRegister.RegisterAll()` — redundant duplication

---

## Future Ideas

- **Texture Pack System**: runtime visual overrides via `BlockVisualRegistry` (foundation exists, override logic missing)
- **Liquid Rendering**: dedicated render pass with UV animation, normal mapping and refraction (`BlockRenderType.Liquid` defined, shader hook missing)
- **Custom Renderer for Mods**: `BlockRenderType.Custom` as entry point for mod-specific render logic (interface not yet defined)
- **Biome-dependent Textures**: visuals could support biome tint colours (e.g. grass, leaves)
- **Block State System**: extend `BlockDefinition` with state variants (e.g. facing, powered, waterlogged)
- **LOD Support**: different visuals based on render distance (coarse geometry for distant chunks)