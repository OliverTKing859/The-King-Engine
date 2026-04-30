# 'WorldRelevanceFilter' 'DEUTSCH'

## Zweck

Kamera-basierter Relevanz-Filter, der bestimmt, welche Chunks gerendert, simuliert, geladen oder entladen werden sollen. 
Nutzt Distanz-Checks und Frustum-Culling.

---

## Verantwortlichkeiten

•	Konfigurierbare Distanz-Zonen: Render (16), Simulation (24), Load (32), Unload (40) in Chunk-Einheiten
•	Frustum-Culling gegen Chunk-AABBs für Render-Entscheidungen
•	Metadata-basierte Ausnahmen (aktive Entities verhindern Unload, Wasser erzwingt Simulation)
•	Prioritäts-Update: kombiniert Frustum-Visibility mit Distanz-basierter Priorität
•	Kamera-Synchronisation über CameraVisibilityContext

---

## Architektur

---

## Pipeline

[UpdateFromCamera (CameraVisibilityContext)] → 
[ShouldLoad / ShouldRender / ShouldSimulate / ShouldUnload Checks] → 
[Frustum-Culling + Distanz-Check] → 
[UpdateChunkPriority]

---

## Abhängigkeiten

•	CameraVisibilityContext (struct) — Kamera-Position, Matrizen, Frustum, Render-Distanz
•	ViewFrustum (struct) — 6-Plane-Frustum mit AABB-Intersection-Test
•	ChunkJob — Chunk-Daten und Prioritäts-Logik
•	ChunkCoord — Distanzberechnung
•	ChunkMetadata — Metadata-Checks (HasWater, HasActiveEntities)
•	Silk.NET.Maths — Box3D<float>, Vector3D<float>, Matrix4X4<float>

---

## Geplante Implementierungen

•	GetChunkAABB(ChunkCoord) berechnet localPos relativ zur Kamera, verwendet aber absolute Koordinaten für die zurückgegebene AABB — potentieller Bug
•	Keine Integration in eine aktive Game-Loop sichtbar (WorldRelevanceFilter wird nirgends referenziert außer intern)

---

## Zukünftige Ideen

•	Octree/Spatial-Index für effizientere Relevanz-Prüfung bei vielen Chunks
•	LOD-Integration basierend auf Distanz-Zonen
•	Streaming-Priorität aus Relevanz-Filter ableiten