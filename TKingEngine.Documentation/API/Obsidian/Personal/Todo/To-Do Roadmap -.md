# Plan – 3D-Block + **Kamera**

**Endziel:**

> TKE rendert einen einzelnen 3D-Block mit einer **16×16-Textur**. Das Game besitzt über die **Public API** Zugriff auf eine Kamera. Eine 3D-Kamera kann Position und Rotation verändern und über Keyboard + Maus gesteuert werden. Die Architektur berücksichtigt bereits eine spätere 2D-Kamera für UI/Menüs.

Dabei wird vorhandenes `TKE.Math` verwendet – insbesondere **Vectoren, Matrixen und Quaternionen**. Die Mathematik wird nicht in das Camera Module dupliziert.

---

# Phase 0 – Bestandsaufnahme / Architektur-Scan 🔎

**Noch keine Implementierung.**

Wir untersuchen den aktuellen Stand des gesamten TKE, der für den Meilenstein relevant ist.

### 0.1 TKE.Math

Prüfen:

- Vector-Typen
    
- Matrix-Typen
    
- Quaternion
    
- Transformationen
    
- Matrix Multiplication
    
- Rotation
    
- Translation
    
- Perspective Projection
    
- Orthographic Projection
    
- LookAt / View-Erzeugung
    
- Normalisierung
    
- Koordinatensystem
    
- Handedness
    
- NDC-Konventionen
    

**Ziel:** Kamera soll exakt auf der vorhandenen Mathematik aufbauen.

---

### 0.2 TKE.API

Prüfen:

- vorhandene Public Interfaces
    
- vorhandene Data Types
    
- Graphics API
    
- Input API
    
- Asset API
    
- Mesh API
    
- Material API
    
- Shader API
    
- Texture API
    

Frage:

> Was kann ein Game aktuell sehen und benutzen?

---

### 0.3 TKE.Root

Prüfen:

- Module
    
- Manager
    
- Facades
    
- Lifecycle
    
- Registrierung
    
- Dependency Injection
    
- Engine-Zugriff
    

Feststellen, **wo die Kamera in die Engine-Komposition gehört**.

---

### 0.4 TKE.Modules

Insbesondere:

```text
Graphics
Renderer
Mesh
Shader
Assets
Input
Window
```

und natürlich prüfen, ob bereits ein Camera Module existiert.

---

### 0.5 Graphics

Prüfen:

```text
Mesh
Vertex
Index
Buffer
Shader
Material
Texture
Frame
Context
Draw
```

und deren aktuelle Verantwortlichkeiten.

---

### 0.6 Input

Prüfen:

- Keyboard State
    
- Mouse State
    
- Key Binding
    
- Mouse Delta
    
- Event-/Polling-System
    
- Frame-basierte Eingaben
    

Wir wollen später **das vorhandene Input-System** verwenden.

---

### 0.7 Asset / Shader / Texture

Prüfen:

- Texture Loading
    
- Shader Loading
    
- Asset Loading
    
- Material-Erstellung
    
- UVs
    
- Texture Binding
    
- Texture Format
    
- 16×16 Texture-Unterstützung
    

---

### 0.8 Ergebnis von Phase 0

Am Ende entsteht eine konkrete Liste:

```text
Bereits vorhanden
Fehlt
Muss angepasst werden
Muss neu erstellt werden
Architekturproblem
Abhängigkeiten
```

**Erst danach beginnen wir mit Phase 1.**

---

# Phase 1 – Camera Foundation 📷

Jetzt entsteht das eigentliche Camera Module.

Ziel:

> Eine funktionierende interne 3D-Kamera, unabhängig vom Input-System.

Voraussichtlich unter:

```text
TKE.Modules.Camera
```

Mögliche Bestandteile:

```text
Camera
CameraManager
CameraTransform
Camera3D
Rotation
Projection
```

Die konkrete Struktur entscheidet sich anhand von Phase 0.

---

## 1.1 Kamerazustand

Die Kamera benötigt mindestens:

```text
Position
Rotation
Projection
```

Rotation basiert auf dem vorhandenen Quaternion-System.

---

## 1.2 Rotation

Unterstützung für:

```text
Pitch
Yaw
Roll
```

Wichtig:

- keine eigenen Quaternion-Implementierungen
    
- keine Graphics-API-Abhängigkeit
    
- keine Vulkan-/OpenGL-Typen
    

---

## 1.3 View Matrix

Die Kamera erzeugt aus ihrer Transformation die View Matrix.

---

## 1.4 Projection Matrix

Die 3D-Kamera bekommt eine perspektivische Projektion.

Dabei werden vorhandene `TKE.Math`-Funktionen verwendet.

---

## 1.5 ViewProjection

Falls sinnvoll, wird daraus:

```text
View
Projection
   ↓
ViewProjection
```

bereitgestellt.

---

## 1.6 Noch kein Input

Die Kamera funktioniert zunächst komplett unabhängig von:

```text
WASD
Mouse
Space
Ctrl
```

Das kommt später.

---

# Phase 2 – Camera Public API 🎮

Jetzt wird die Kamera für das Game zugänglich.

Ziel:

```text
Game.Camera
```

Die Public API darf dabei **keine interne Implementierung und keine Graphics-Backend-Typen nach außen leaken**.

Konzeptionell beispielsweise:

```text
Game.Camera.Position
Game.Camera.RotateYaw(...)
Game.Camera.RotatePitch(...)
Game.Camera.RotateRoll(...)
```

und Bewegungsoperationen:

```text
Game.Camera.MoveForward(...)
Game.Camera.MoveRight(...)
Game.Camera.MoveUp(...)
```

**Aber:** Die konkrete API wird erst nach dem Scan festgelegt.

---

## 2.1 Public Camera Contract

Definieren:

- Kamera-Interface
    
- benötigte Daten
    
- Rotation
    
- Position
    
- eventuell Projection-Einstellungen
    

---

## 2.2 Internal Implementation

Public API:

```text
ICamera
```

↓

intern:

```text
Camera
CameraManager
...
```

---

## 2.3 Game-Zugriff

Ziel:

```text
Game.Camera
```

ohne:

```text
Game → CameraManager
Game → TKE.Modules.Camera
Game → Vulkan
Game → OpenGL
```

---

# Phase 3 – Camera ↔ Renderer 🔗

Jetzt wird die Kamera tatsächlich für das Rendering verwendet.

Pipeline:

```text
Camera
   │
   ├── View
   └── Projection
          │
          ▼
       Renderer
          │
          ▼
       Shader
```

---

## 3.1 Frame-Kontext

Festlegen, wie Kameradaten in den Rendering-Frame gelangen.

Zum Beispiel konzeptionell:

```text
Frame
 ├── View
 ├── Projection
 └── ViewProjection
```

Die konkrete Struktur muss zu deiner aktuellen Graphics-Architektur passen.

---

## 3.2 Shader-Anbindung

Der Shader erhält die benötigten Transformationsdaten.

Typischerweise:

```text
Model
View
Projection
```

oder:

```text
Model
ViewProjection
```

---

## 3.3 Backend-Übersetzung

Die Camera selbst bleibt neutral.

Das Backend kümmert sich um die jeweiligen GPU-Konventionen.

```text
TKE Camera
     ↓
Neutral Graphics Data
     ↓
OpenGL / Vulkan / D3D12
```

---

# Phase 4 – 3D-Block Mesh 🧱

Jetzt kommt das eigentliche Objekt.

Ziel:

> Ein einzelner Würfel wird korrekt gerendert.

---

## 4.1 Block-Mesh

Der Würfel benötigt:

```text
Vertices
Indices
Normals / benötigte Vertex-Daten
UV Coordinates
```

Je nach bestehendem Mesh-System.

---

## 4.2 Cube Geometry

Ein klassischer:

```text
      +-------+
     /       /|
    +-------+ |
    |       | |
    |       | +
    |       |/
    +-------+
```

mit korrekten Flächen und UVs.

---

## 4.3 Transform

Der Block bekommt eine Model-Transformation.

Damit haben wir:

```text
Model
   +
View
   +
Projection
```

---

# Phase 5 – Texture + Material 🟪

Jetzt bekommt der Block seine **16×16-Textur**.

Ziel:

```text
Cube
 ↓
Material
 ├── Shader
 └── Texture
       └── 16×16
```

---

## 5.1 Texture Loading

Über das bestehende Asset-System.

---

## 5.2 UV Mapping

Die Cube-Flächen erhalten korrekte UV-Koordinaten.

---

## 5.3 Texture Binding

Die Texture wird über die bestehende Graphics-/Material-Architektur an den Shader übergeben.

---

## 5.4 Filtering / Sampling

Für einen Block ist hier besonders wichtig, dass wir bewusst entscheiden, wie die 16×16-Textur behandelt wird.

Zum Beispiel später:

```text
Nearest
```

für pixelartige Blocktexturen.

Das konkrete Verhalten wird anhand deiner bestehenden Texture-API festgelegt.

---

# Phase 6 – Camera Controller 🎮🖱️

Erst jetzt kommt die Steuerung.

Ganz bewusst getrennt von `Camera`.

```text
Input
  ↓
CameraController
  ↓
Camera
```

---

## 6.1 Keyboard

Standard-Bewegung:

```text
W → Forward
S → Backward

A → Left
D → Right

Space → Up
Ctrl → Down
```

---

## 6.2 Mouse

```text
Mouse X → Yaw
Mouse Y → Pitch
```

---

## 6.3 Rotation

Der Controller benutzt die Camera API bzw. den internen Camera-Contract:

```text
RotateYaw
RotatePitch
RotateRoll
```

Roll muss nicht zwingend über die Maus gesteuert werden.

---

## 6.4 Bewegung relativ zur Kamera

Wichtig ist:

```text
Forward
Right
Up
```

sollen aus der aktuellen Kameraorientierung entstehen.

Damit funktioniert:

```text
W
```

auch dann korrekt, wenn der Spieler in eine andere Richtung schaut.

---

# Phase 7 – Input ↔ Game Camera 🔌

Jetzt wird der Controller sauber in die Engine integriert.

Ziel:

```text
Game
 │
 ├── Camera
 │
 └── Input
       │
       ▼
 CameraController
       │
       ▼
    Camera
```

---

## 7.1 Lifecycle

Der Controller muss passend zum Engine Loop aktualisiert werden.

Zum Beispiel:

```text
PreTick
Tick
FixedTick
PostTick
Render
```

Wir entscheiden anhand des bestehenden TKE-Lifecycles, wo er hingehört.

---

## 7.2 Delta Time

Bewegung darf nicht von der FPS abhängig sein.

Also:

```text
Movement × DeltaTime
```

---

## 7.3 Mouse Delta

Mausbewegung ebenfalls sauber frame-/delta-basiert verarbeiten.

---

# Phase 8 – 2D Camera Foundation 🖥️

Jetzt wird die zweite Kameradimension konkret.

Die Architektur muss bereits darauf vorbereitet sein.

```text
Camera
├── Camera3D
└── Camera2D
```

oder eine andere, nach Phase 0 sinnvollere Struktur.

---

## 8.1 Orthographic Projection

2D verwendet grundsätzlich:

```text
Orthographic Projection
```

statt Perspective.

---

## 8.2 UI / Menü

Die 2D-Kamera soll später für Dinge wie:

```text
Main Menu
HUD
Inventory
UI
Debug UI
```

verwendbar sein.

---

## 8.3 Keine unnötige 2D-Implementierung

Wir müssen an dieser Stelle **nicht das komplette UI-System bauen**.

Nur:

> Die Camera-Architektur darf 2D nicht verbauen.

Wenn der konkrete Meilenstein nur den 3D-Block benötigt, kann die 2D-Kamera auch zunächst als sauber definierte Foundation enden.

---

# Phase 9 – Integration / Vertical Slice 🧪

Jetzt wird alles zusammengeführt.

Ziel:

```text
TKE
 │
 ├── Window
 ├── Input
 ├── Camera
 ├── Graphics
 ├── Renderer
 ├── Mesh
 ├── Shader
 ├── Texture
 └── Material
```

---

## 9.1 Start

Engine startet normal.

---

## 9.2 Block

Ein einzelner 3D-Block wird erzeugt.

---

## 9.3 Texture

Der Block besitzt seine 16×16-Textur.

---

## 9.4 Camera

Kamera steht in einer sinnvollen Ausgangsposition.

---

## 9.5 Steuerung

Der Nutzer kann:

```text
W
A
S
D
Space
Ctrl
Mouse
```

verwenden.

---

## 9.6 Rotation

Die Kamera unterstützt:

```text
Pitch
Yaw
Roll
```

---

## 9.7 Rendering

Der Würfel wird perspektivisch korrekt dargestellt.

---

# Phase 10 – Architektur- und Cleanup-Pass 🧹

**Erst wenn der Vertical Slice funktioniert.**

Jetzt schauen wir nicht mehr primär:

> „Funktioniert es?“

sondern:

> „Ist es wirklich TKE-konform?“

---

## 10.1 Verantwortlichkeiten

Prüfen:

```text
Camera
CameraController
Input
Renderer
Graphics
Mesh
Material
Texture
Shader
Assets
```

ob jeder nur seine eigene Verantwortung besitzt.

---

## 10.2 API Leak Check

Suchen nach:

```text
Vk*
OpenGL
Silk.NET
D3D12
Backend-Typen
```

in Public API.

---

## 10.3 Dependency Check

Prüfen:

```text
Game
 ↓
API
 ↓
Module
 ↓
Graphics
 ↓
Backend
```

und ob irgendwo Abhängigkeiten falsch herum laufen.

---

## 10.4 Lifecycle Check

Camera und Controller müssen sauber:

```text
Create
Initialize
Update
Dispose
```

in die bestehende Engine-Struktur passen.

---

## 10.5 Codequalität

- unnötige Klassen entfernen
    
- doppelte Mathematik entfernen
    
- falsche Verantwortlichkeiten verschieben
    
- Naming prüfen
    
- Interfaces prüfen
    
- Public API minimieren
    
- interne Details intern halten
    

---

# 🏁 Endzustand dieses Meilensteins

Wenn **Phase 0–10** abgeschlossen sind, haben wir nicht einfach „einen Würfel“.

Wir haben den ersten echten kleinen **TKE-3D-Vertical-Slice**:

```text
                       ┌──────────────┐
                       │    Game      │
                       └──────┬───────┘
                              │
                  ┌───────────┴───────────┐
                  │                       │
             Game.Camera              Game/Input
                  │                       │
                  │                 CameraController
                  │                       │
                  └───────────┬───────────┘
                              │
                         Camera3D
                              │
                     View + Projection
                              │
                              ▼
                         Renderer
                              │
                     ┌────────┴────────┐
                     │                 │
                   Mesh             Material
                     │              ┌───┴───┐
                     │           Shader Texture
                     │                    │
                     │                 16×16
                     │                    │
                     └─────────┬──────────┘
                               ▼
                          3D Block
                               │
                               ▼
                              GPU
```

Und **parallel dazu ist die Architektur bereits so gedacht, dass später daraus wird:**

```text
Camera
├── Camera3D
│    ├── PlayerController
│    ├── SpectatorController
│    └── EditorController
│
└── Camera2D
     ├── UI
     ├── Menu
     └── HUD
```

### Die Reihenfolge für unsere späteren Prompts wäre damit:

**Phase 0 → Scan**  
**Phase 1 → Camera Foundation**  
**Phase 2 → Public Camera API**  
**Phase 3 → Camera + Renderer**  
**Phase 4 → 3D Block Mesh**  
**Phase 5 → 16×16 Texture + Material**  
**Phase 6 → Camera Controller**  
**Phase 7 → Input Integration**  
**Phase 8 → 2D Camera Foundation**  
**Phase 9 → kompletter Vertical Slice**  
**Phase 10 → Architektur-/Cleanup-Pass**

Damit können wir jetzt wirklich **Schritt für Schritt Prompts schreiben**, statt Copilot auf einmal auf das gesamte Kamera-/Rendering-System loszulassen.