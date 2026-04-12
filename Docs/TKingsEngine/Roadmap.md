🧭 CYA – Chunk Phase 2 Roadmap (April, überarbeitet & priorisiert)

Ich mache das bewusst in Reihenfolge, nicht nur als Liste.


---

🔴 PHASE 2.1 – Core Runtime Stabilität (Pflicht zuerst)

- [X] 1. 🧱 Dirty Chunk System

IsDirty Flag pro Chunk

optional:

- [X] NeedsRemesh

- [X] NeedsNeighborUpdate


Trigger:

- [X] Block setzen / abbauen

- [X] Neighbor geändert



👉 Ziel: Kein unnötiges Rebuild mehr


---

- [X] 2. 🔗 Neighbor Chunk System

Chunk kennt seine 6 Nachbarn

Cross-Chunk Face Culling

Wenn Randblock geändert → Nachbar dirty


👉 Ziel: keine offenen Faces / keine Overdraw Bugs


---

- [X] 3. 🌍 Multi-Chunk System

ChunkManager → Dictionary / Grid

Load Radius (z. B. 3x3, später dynamisch mit Y Coord)

Basis für Streaming


👉 Ziel: erste echte Welt


---

- [X] 🟠 PHASE 2.2 – Player Interaction & Welt wird „spielbar“

- [X] 4. ⛏️ Block Interaction

- [X] Raycast (Camera → World)

- [X] Block abbauen / setzen

- [X] Chunk dirty setzen


👉 Ziel: erstes echtes Gameplay


---

5. 🌄 Simple World Generation

erstmal simpel:

Heightmap (Perlin / Value Noise)


KEIN komplexer Generator am Anfang


👉 Ziel: du siehst eine Welt, nicht nur Testchunks


---

🟡 PHASE 2.3 – Rendering Core verbessern

6. 🎥 Frustum Culling (mit Camera koppeln)

Chunk Bounding Box vs Camera Frustum

nur sichtbare Chunks rendern


👉 Ziel: massiver Performance Boost


---

7. 🌌 Origin Shifting (Far Lands Fix)

Kamera bleibt bei (0,0,0)

Welt verschiebt sich relativ


👉 Ziel:

kein Floating Point Drift

keine Far Lands

riesige Welt stabil



---

🟢 PHASE 2.4 – Mesh & Block Erweiterungen

8. 🧩 Greedy Mesh – Erweiterung

stabilisieren

Bugfixes

Vorbereitung für Erweiterungen



---

9. 🪵 Slabs (Sub-Mesh System)

eigener Mesh-Type (kein Full Cube)

nicht in Greedy integrieren!

separate Render Pipeline oder Branch


👉 Ziel:

einfache Erweiterung ohne Greedy zu zerstören



---

10. 🌿 Rendering Types korrekt

Opaque

Cutout (Alpha Test)

Transparent (Sortierung beachten!)


👉 Ziel:

visuell korrekt + erweiterbar



---

🔵 PHASE 2.5 – Feinschliff & Vorbereitung auf Zukunft

11. 🧪 Bugfixes & UV Fixes

Rotation Issues

Atlas Bleeding (falls noch Restfehler)

Face Orientation

Texture Mipmaps und Texture Filtering

Chunks unter Frames Limitieren

Dirty Flag mit Frame Limitieren



---

12. 💾 Save / Load vorbereiten (noch nicht final)

Chunk → Datenstruktur definieren

BlockPalette berücksichtigen

Life Cycle bauen

👉 Ziel:

Grundlage für Serialization



---

⚫ PHASE 2.6 – Später (NICHT jetzt erzwingen)

🪜 Stairs (komplex!)

🌊 Liquids

🌫️ Lighting System

🌐 Async Chunk Loading

🧠 Advanced Terrain (Josh etc.)



---

⚠️ Wichtige Design-Entscheidungen (sehr wichtig für dich)

❗ Greedy Mesh + Custom Blocks

👉 Trenne:

Full Blocks → Greedy

Custom Blocks (Slabs, später Stairs) → eigenes System


Sonst:

> du zerstörst deine Performance + Codebase




---

❗ Frustum + Origin Shift früh einbauen

Viele machen das zu spät → riesiger Refactor

Du machst es richtig:

> jetzt schon einplanen = kein späterer Schmerz

---

ALS NÄCHSTES ROADMAP FÜR GAMELOOP VON SINGLE TON ZU SYSTEMS AKA DI
ALS NÄCHSTES FILE SYSTEM NEU AUSLEGEN AKA CHUNKS
	- Alles was zur Gameplay gehört (CyA)
	- Alles was zur Engine gehört (King's Engine)
	- Unabhängigkeit von Silk.NET
		- Beispiel: Vector3D zu umwandeln auf meinem Version
ALS NÄCHSTES DOKUMENTE REFRACTION
	BEISPIEL
	Docs/Engine/Block
					- Pipeline
					- Block Systems
					- Task (was da verbessert werden sollte)

ALS NÄCHSTES (erstmal) MIT StbImageSharp EIN DEBUG OVERLAY
	- ENGINE / CyA Version
	- FPS mit 1% Low
	- Coords (WorldSpace, Chunk Location, Chunk Local, Blockkoords, Origin Float, Offset Origin (und was noch wichtig ist) )
	- Camera Winkel (Yaw, Pitch, Roll, (Quaternion) )
	- Block State/Data/Definition/Face/RenderType/ (und was noch wichtig ist)

ALS NÄCHSTES COPILOT IM ERINNERUNGEN ALLES NÖTIGE ANGEBEN WAS ER ZUM GENERIEREN BRAUCHT


---

🚀 Kurz-Zusammenfassung (für dein Reminder)

👉 Deine To-Do Reihenfolge:

1. Dirty Chunks


2. Neighbor Chunks


3. Multi-Chunk System


4. Block Interaction


5. Simple World Generation


6. Frustum Culling


7. Origin Shifting (Far Lands Fix)


8. Greedy Mesh stabilisieren


9. Slabs (Sub-Mesh)


10. Render Types (Cutout/Transparent)


11. Bugfixes


12. Save/Load vorbereiten
	1. 
	
```mermaid
graph TD
    A[OriginShift] --> B[Chunk Loading]
    B --> C[Block Analysis]
    C --> D[Raycasting]
    D --> E[Mesh Generation]
```