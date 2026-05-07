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
	
---

---

---

---

Perfekt – das ist genau der richtige Moment, dein altes CyA-Input-System **sauber zu entkoppeln und in deine neue Architektur zu überführen**.

Ich gebe dir jetzt eine **klare Roadmap + Zielstruktur + konkrete Schritte**, damit du nicht wieder im Chaos landest.

---

# 🧠 ZIEL: Was wir bauen

Am Ende hast du:

```text
[Infrastructure Devices]
        ↓
    (Events)
        ↓
[InputSystem (Module)]
        ↓
[InputState (Frame Snapshot)]
        ↓
[Game / Camera / etc.]
```

👉 **Kein Device kennt mehr InputState**
👉 **Alles läuft über Events / Sink**

---

# 🗺️ ROADMAP (Schritt für Schritt)

---

# 🔥 PHASE 1 – CLEANUP (WICHTIGSTER SCHRITT)

## ❌ Entfernen / Entkoppeln

Diese Dinge müssen aus Infrastructure raus:

* `InputState` ❗
* alles was `SetKeyDown`, `SetMouseDelta` etc. macht

---

## ✔ Ziel nach Phase 1

Deine Devices machen NUR noch:

```csharp
sink.OnKeyDown(...)
sink.OnMouseMove(...)
```

---

# 🧩 PHASE 2 – NEUE ABSTRACTIONS

## ➕ NEU erstellen

### 1. IInputSink

```csharp
public interface IInputSink
{
    void OnKeyDown(KeyCode key);
    void OnKeyUp(KeyCode key);

    void OnMouseMove(Vec2D<float> pos, Vec2D<float> delta);
    void OnMouseButtonDown(MouseButton btn);
    void OnMouseButtonUp(MouseButton btn);
    void OnScroll(float delta);

    void OnGamepadAxis(GamepadAxis axis, float value);
    void OnGamepadButtonDown(GamepadButton btn);
    void OnGamepadButtonUp(GamepadButton btn);
}
```

---

### 2. IInputDevice anpassen

```csharp
void RegisterEvents(IInputSink sink);
void Poll(IInputSink sink);
```

❌ kein InputState mehr

---

# 🧱 PHASE 3 – INFRASTRUCTURE FIX

## Deine Klassen bleiben:

* GamepadDevice ✅
* KeyboardDevice ✅
* MouseDevice ✅

---

## 🔧 Änderung

Statt:

```csharp
state.SetKeyDown(...)
```

machst du:

```csharp
sink.OnKeyDown(...)
```

---

## ✔ Converter bleiben

* KeyConverter ✅
* MouseConverter ✅
* GamepadConverter ✅

👉 perfekt für Infrastructure

---

# 🧠 PHASE 4 – INPUT SYSTEM (MODULE / CORE)

Jetzt kommt das Herzstück:

---

## ➕ InputSystem erstellen

```csharp
public class InputSystem : IInputSink
{
    private readonly InputState state = new();

    public void BeginFrame()
    {
        state.ResetFrame();
    }

    public InputState GetState() => state;

    // Events kommen hier an ↓
}
```

---

## ➕ InputState (aus deinem alten Code)

👉 bleibt, aber:

* NUR intern genutzt
* keine Dependencies nach außen

---

# 🧠 PHASE 5 – DEIN BESTEHENDER CODE EINORDNEN

Jetzt kommt der wichtige Teil:

---

## 🎮 Was gehört wohin?

---

### 🧩 Abstractions

* IInputDevice ✅
* IInputSink ✅ (neu)
* Enums:

  * KeyCode
  * MouseButton
  * GamepadButton
  * GamepadAxis
  * CursorMode
  * InputActionType

---

### ⚙️ Infrastructure

* GamepadDevice ✅
* KeyboardDevice ✅
* MouseDevice ✅
* Converter (alle) ✅

---

### 🧠 Modules / Core

#### ✔ behalten & reinziehen:

* InputState ✅
* InputAnalyzer ✅
* InputAction ✅
* InputBinding ✅
* InputRegistry ✅

---

# 🔥 WICHTIG: Neue Struktur

---

## 🧠 InputSystem Layer

```text
InputSystem
 ├── InputState
 ├── InputAnalyzer
 ├── InputRegistry
 ├── InputAction
 └── InputBindings
```

---

# 💥 PHASE 6 – ACTION SYSTEM (optional danach)

Später:

```text
W → MoveForward
MouseX → LookX
```

👉 über:

* InputBinding
* InputAction
* InputRegistry

---

# 🚀 KONKRETE TODO LISTE (für dich)

## 🔧 STEP 1

* IInputSink erstellen

---

## 🔧 STEP 2

* IInputDevice anpassen (Sink statt State)

---

## 🔧 STEP 3

* Devices refactoren

  * ❌ InputState entfernen
  * ✔ sink verwenden

---

## 🔧 STEP 4

* InputSystem bauen (implementiert IInputSink)

---

## 🔧 STEP 5

* InputState reinziehen (aus CyA)

---

## 🔧 STEP 6

* Poll + Events verbinden

```csharp
device.RegisterEvents(inputSystem);
device.Poll(inputSystem);
```

---

# 🧠 WICHTIGSTER ARCHITEKTUR-SATZ

> Infrastructure erzeugt Input
> Module interpretiert Input
> Game benutzt Input

---

# 🔥 Was du NICHT mehr tun darfst

❌ Device → Engine State schreiben
❌ InputState global machen
❌ Input direkt im Game lesen (ohne System)

---

# ⚡ Wenn du bereit bist

👉 Nächster Schritt wäre:

* Ich baue dir **InputSystem komplett fertig (inkl. Code)**
* oder
* wir bauen direkt **Camera Movement + Input Integration**

Sag einfach, was du willst 😄
