# Plan – Game API, Time & Renderer

## Phase 1 – Time Module

**Ziel:** Die interne Engine-Zeit und die öffentliche Game-Zeit sauber voneinander trennen.

### Umsetzen

- `TKE.Modules.Time` erstellen bzw. bestehende Time-Strukturen dorthin überführen.
- Public `ITime` in `TKE.API`.
- Interne `TimeFacade`.
- Interne Engine-Ticks bleiben bestehen:
    - `PreTick`
    - `FixedTick`
    - `Tick`
    - `PostTick`
- `TimeFacade` stellt die für Game relevanten Werte bereit.
- `DeltaTime`, `FixedDeltaTime`, `TotalTime`, `Frame` zunächst ausreichend.
- Keine neuen öffentlichen Tick-Interfaces für `PreTick`/`PostTick`.

### Zielbild

```
EngineLoop
│
├── PreTick
│
├── FixedTick
│      ↓
│   Game.FixedUpdate()
│
├── Tick
│      ↓
│   Game.Update()
│
├── PostTick
│
└── Render
```

Game sieht dagegen:

```
game.Time.DeltaTime
game.Time.FixedDeltaTime
game.Time.TotalTime
game.Time.Frame
```

**Wichtig für OpenCode:** Nicht die bestehende Engine-Lifecycle-Architektur auflösen. Nur eine saubere öffentliche Übersetzung darauf setzen.

---

# Phase 2 – Public Game Contract

**Ziel:** `CyAGame` soll nicht mehr direkt von `TKE.Internal.Core.Game.*` abhängig sein.

Hier definieren wir den eigentlichen Game-Vertrag.

Voraussichtliche Richtung:

```
public interface IGame
{
    void Initialize(IGameContext game);
    void Update();
    void FixedUpdate();
}
```

Dabei muss OpenCode zuerst den bestehenden Game-Lifecycle untersuchen und feststellen, **wie `IGame` tatsächlich in den vorhandenen Lifecycle integriert werden muss**.

### Entfernen als Game-Programmiermodell

```
IInitializable
IPreTickable
IFixedTickable
ITickable
IPostTickable
IRenderable
```

Diese bleiben intern Bestandteil der Engine.

Game soll nicht wissen, dass es diese Interfaces überhaupt gibt.

---

# Phase 3 – `IGameContext`

**Ziel:** Das bisherige

```
LoadServices(IGameServices context)
```

wird durch einen stabilen Game-Kontext ersetzt.

Zielrichtung:

```
IGame
   │
   └── IGameContext
          ├── Logger
          ├── Time
          ├── Input
          ├── Cursor
          ├── Assets
          ├── Mesh
          ├── Texture
          ├── Shader
          ├── Material
          └── Renderer
```

Damit kann Game-Code später natürlich schreiben:

```
game.Input
game.Time
game.Assets
game.Mesh
game.Texture
game.Shader
game.Material
game.Renderer
```

statt:

```
LoadServices(context);
```

### Wichtig

Hier **keine GPU-Objekte** hinein:

```
❌ GraphicsDevice
❌ GraphicsBuffer
❌ GraphicsImage
❌ GraphicsCommandEncoder
❌ GraphicsPresenter
❌ Vulkan
❌ OpenGL
❌ D3D12
```

Der Game Context ist eine **Game-API**, keine Graphics-API.

---

# Phase 4 – Renderer Public API

**Ziel:** Game bekommt eine Möglichkeit, Renderabsichten zu übergeben.

`IRenderer` bekommt:

```
Submit(IMesh mesh, IMaterial material);
```

oder die letztendlich im vorhandenen Code sinnvollste Variante.

Wichtig ist das Prinzip:

```
Game
 ↓
Renderer.Submit(...)
 ↓
RenderQueue
 ↓
Renderer
 ↓
TKE.Graphics
 ↓
Backend
```

Game bekommt **keinen** Zugriff auf:

```
CommandEncoder
RenderEncoder
Submission
Presenter
Swapchain
```

Die bleiben Engine/Graphics-intern.

---

# Phase 5 – CyAGame auf die neue API umstellen

Jetzt erst wird der eigentliche Game-Code umgebaut.

Vorher:

```
internal sealed class CyAGame :
    IGameApplication,
    IInitializable,
    IPreTickable,
    ITickable,
    IFixedTickable,
    IPostTickable,
    IRenderable
```

Danach ungefähr:

```
internal sealed class CyAGame : IGame
{
    public void Initialize(IGameContext game)
    {
        ...
    }

    public void Update()
    {
        ...
    }

    public void FixedUpdate()
    {
        ...
    }
}
```

Und beispielsweise:

```
game.Input
game.Cursor
game.Assets
game.Time
game.Renderer
```

statt direkter `TKE.Internal`-Abhängigkeiten.

---

# Phase 6 – Controlled Public API Test

Jetzt kommt der Test, den wir vorher eigentlich machen wollten.

Nicht direkt ein großes Spielsystem.

Sondern:

```
CyAGame
 ↓
Game Context
 ↓
Assets
 ↓
Shader
 ↓
Mesh
 ↓
Material
 ↓
Renderer.Submit()
 ↓
Graphics
 ↓
Backend
 ↓
Presentation
```

Als Test kann weiterhin das einfache Dreieck bzw. die `dirt.png`-Darstellung dienen.

Der entscheidende Punkt:

> **Kann ein Game ausschließlich über die vorgesehene Public API etwas Sichtbares auf den Bildschirm bringen?**

Wenn nein, untersuchen wir **welche konkrete API oder interne Verbindung fehlt**, anstatt blind weitere Public Interfaces zu erfinden.

---

# Phase 7 – Architekturprüfung

Erst danach überprüfen wir:

```
TKE.API
   ↓
Game
   ↓
IGame
   ↓
IGameContext
   ↓
Modules
   ↓
TKE.Graphics
   ↓
Backend
```

Prüfen:

- keine `TKE.Internal`-Abhängigkeit im Game
- keine Vulkan-Abhängigkeit im Game
- kein direkter Graphics-Zugriff
- keine alten `LoadServices`
- keine parallelen Lifecycle-Pfade
- kein zweiter Renderpfad
- `Renderer.Submit()` ist der aktive Weg
- Time läuft über das neue Time-Modul
- Build funktioniert
- bestehender Runtime-Pfad bleibt erhalten