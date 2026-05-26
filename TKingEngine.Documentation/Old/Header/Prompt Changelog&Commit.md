## Commit Format

### Aufbau

"[Titel]" --- DD - MM - YYYY

Added:
+ [text]

Changes:
~ [text]

Fixed:
* [text]

Removed:
- [text]

---

### Regeln für Commit
- Titel kurz und prägnant auf Englisch
- Keine langen Erklärungen
- Nur die wichtigsten Punkte
- Gleiche Reihenfolge wie Changelog
- Englisch durchgehend

---

### Beispiel Referenz:
{
"Voxel Raycasting Foundation (DDA)" 03 - 04 - 2026

Added:
+ `IRaycaster` interface for hybrid raycasting
+ `RaycastHit` allocation-free `readonly struct`
+ `VoxelRaycaster` with `Amanatides & Woo DDA`

Changes:
~ `ChunkManager` implements IChunkProvider
~ `WorldAccessor` uses IChunkProvider instead of Singleton

Fixed:
* `VoxelRaycaster` `tMax` calculation for negative step directions
* `GameLoop` chunk coordinate floor division for negative values

Removed:
- `ChunkManager.Render()` moved to `GameLoop.OnRender()`

}
---

## Output Reihenfolge
Gib immer ZUERST den Changelog, DANN den Commit aus.
Trenne beide klar mit einer Linie:

═══════════════════════════════════
CHANGELOG
═══════════════════════════════════
[Changelog hier]

═══════════════════════════════════
COMMIT
═══════════════════════════════════
[Commit hier]