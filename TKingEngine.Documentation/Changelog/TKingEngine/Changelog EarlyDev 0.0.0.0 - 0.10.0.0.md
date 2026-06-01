# Early Development / TKingEngine 0.0.0.0 - 0.10.0.0

---

## 0.0.0.0 EarlyDev | Projekt Start - 10.01.2026

Initialer Projekt-Start. Repository angelegt, Grundstruktur erstellt.

### Hinzugefügt:
+ Projekt gestartet
+ Repository erstellt

---

## 0.1.0.0 EDev | Hello World - 20.01.2026

Erster lauffähiger Code.

### Hinzugefügt:
+ Hello World Ausgabe

---

## 0.1.1.0 EDev | Create Window - 20.01.2026

Erstellt ein Fenster in C# mit Silk.NET auf OpenGL-Basis.

### Hinzugefügt:
+ Fenster in HD-Auflösung mit OpenGL 4.6
+ Methoden: `OnLoad`, `OnRender`, `OnUpdate`, `OnClose`
+ Hintergrundfarbe (fast Schwarz, RGB)

---

## 0.1.2.0 EDev | KHR Debug - 24.01.2026

Debug-Unterstützung für OpenGL hinzugefügt.

### Hinzugefügt:
+ Unsafe Code Unterstützung (Unsafe `OnLoad`)
+ KHR Debug Fenster mit Konsolen-Ausgabe für Debug-Nachrichten

---

## 0.1.3.0 EDev | Create Triangle - 30.01.2026

Erstes gerendetes Objekt: ein farbiges Dreieck.

### Hinzugefügt:
+ Dreieck-Rendering mit `VBO`, `VAO` und `EBO`
+ Vertex & Fragment Shader (GLSL 4.6)
+ RGB-Farben für das Dreieck

---

## 0.1.4.0 EDev | Create Cube - 26.01.2026

Erweiterung des Renderings auf einen Würfel.

### Hinzugefügt:
+ Würfel-Rendering mit `VBO`, `VAO` und `EBO`
+ Vertex & Fragment Shader (GLSL 4.6)
+ RGB-Farben für den Würfel

---

## 0.1.5.0 EDev | Create Camera - 26.01.2026

Erste Kamera mit Matrix-Transformationen.

### Hinzugefügt:
+ Kamera mit Model-, View- und Projection-Matrix
+ Yaw und Pitch Rotation

---

## 0.1.6.0 EDev | Camera Controls - 27.01.2026

Interaktive Kamerasteuerung über Maus und Tastatur.

### Hinzugefügt:
+ Maussteuerung (Gyro) und Tastatursteuerung (`WASD`, `Space`, `Left Shift`)
+ Delta Time für frame-unabhängige Bewegung
+ Pitch-Begrenzung auf -89° bis +89°

---

## 0.1.7.0 EDev | Acceleration / Deceleration, Smooth - 29.01.2026

Flüssigere Kamerabewegung durch Beschleunigung und Glättung.

### Hinzugefügt:
+ Beschleunigung und Verzögerung für Kamerabewegung
+ Smooth Mouse Movement
+ Erhöhte maximale Kamerageschwindigkeit

---

## 0.1.8.0 EDev | Mouse Sensitivity / Smoothing Factor - 29.01.2026

Feinabstimmung der Maussteuerung.

### Hinzugefügt:
+ Maus-Sensitivität einstellbar
+ Maus-Smoothing-Faktor einstellbar

### Verändert:
~ `Left Shift` ersetzt durch `Left STRG`

---

## 0.1.9.0 EDev | Revision of Camera Functions - 30.01.2026

Überarbeitung der Kamerabewegungslogik für horizontale und vertikale Trennung.

### Verändert:
~ Beschleunigung/Verzögerung aufgeteilt auf horizontale und vertikale Achse
~ Aufbauende und abbauende Geschwindigkeit neu implementiert
~ Smoothing Factor überarbeitet

---

## 0.1.10.0 EDev | Fine-tuning the Camera - 30.01.2026

Code-Qualität und Vorbereitung auf Abstraktion verbessert.

### Verändert:
~ Variablennamen überarbeitet und vereinheitlicht
~ Code-Optimierungen durchgeführt
~ Vorbereitung auf Kamera-Klassen-Abstraktion

---

## 0.1.11.0 EDev | Smoothing Reworked Again - 30.01.2026

Weiterer Durchgang der Smoothing-Implementierung.

### Verändert:
~ Smoothing-Logik erneut überarbeitet

---

## 0.1.12.0 EDev | Abstraction Camera To Camera Class - 01.02.2026

Kamera in eine eigene Klasse ausgelagert.

### Hinzugefügt:
+ Eigenständige `Camera`-Klasse

---

## 0.1.13.0 EDev | Added Commentary Improvements - 01.02.2026

Dokumentation der Kamera-Klasse verbessert.

### Hinzugefügt:
+ Kommentare zur `Camera`-Klasse hinzugefügt

---

## 0.1.14.0 EDev | Texture Support - 02.02.2026

Textur-Unterstützung für den Würfel implementiert.

### Hinzugefügt:
+ `StbImageSharp` Integration für Textur-Dekodierung
+ Textur-Loader mit `dirt.png` (RGBA, Mipmaps, Nearest Filtering)
+ Überarbeitete Shader mit Textur-Unterstützung (`vec2 aTexCoord`, `sampler2D uTexture`)
+ 24 Vertices (4 pro Seite) für korrektes UV-Mapping

---

## 0.1.15.0 EDev | GPU Instancing - 02.02.2026

Performantes Rendering vieler Blöcke durch GPU-Instancing.

### Hinzugefügt:
+ GPU-Instancing mit 1 Draw Call für 4096 Blöcke (16×16×16 Grid)
+ Instance `VBO` mit `Model-Matrizen` (`Matrix4X4[]`)
+ Vertex Attribute Divisor für per-instance Daten
+ Shader-Fehlerprüfung: `CheckShaderCompileErrors()` und `CheckProgramLinkErrors()`
+ `CreateInstanceData()` für Instanz-Matrizen-Generierung (zentriertes Grid)

### Verändert:
~ Vertex Shader: Explizite `vec4`-Attribute (`aInstanceMatrix0-3`) für Treiber-Kompatibilität
~ Fragment Shader: Konsistente `vec2 vTexCoord`

### Entfernt:
- `uModel` Uniform (ersetzt durch per-instance `aInstanceMatrix`)

---

## 0.1.16.0 EDev | Chunk Coordinate System - 03.02.2026

Grundlegendes Koordinatensystem für Chunks implementiert.

### Hinzugefügt:
+ `ChunkPosition` (Chunk-Koordinaten in 3D)
+ `LocalPosition` (relative Koordinaten 0–15 innerhalb eines Chunks)
+ `WorldPosition` (absolute Welt-Koordinaten)
+ Konvertierungsfunktionen: `LocalToWorld()`, `WorldToChunkPosition()`, `WorldToLocal()`
+ Instance-Daten basierend auf Chunk-Position berechnet

---

## 0.1.17.0 EDev | Chunk Class Abstraction & Naming Conventions - 04.02.2026

Chunk-Logik in eine eigene Klasse abstrahiert, Naming Conventions eingeführt.

### Hinzugefügt:
+ `Chunk`-Klasse mit `InstanceMatrices`, `InstanceCount` und `RebuildInstanceData()`

### Verändert:
~ C# Naming Conventions eingeführt (`PascalCase` für Constants/Properties, `camelCase` für Parameter)
~ `Program.cs` liest nun `chunk.InstanceMatrices` und `chunk.InstanceCount`

### Gefixt:
* Typo: `RebuildInsanceData()` → `RebuildInstanceData()`

---

## 0.2.0.0 EDev | XML Documentation & AssetLoader - 04.02.2026

Dokumentation und Asset-Verwaltung eingeführt.

### Hinzugefügt:
+ XML-Dokumentation (Summaries) für alle Public-Methoden in `Chunk.cs`, `Camera.cs` und `AssetLoader.cs`
+ `AssetLoader`-Klasse mit Asset-Suche in `assets/base/` und `assets/modded/`
+ Caching für schnelle wiederholte Asset-Lookups
+ Methoden: `GetAudioPath`, `GetModelPath`, `GetShaderPath`, `GetTexturePath`

### Gefixt:
* Typo: `RebuildInsanceData()` → `RebuildInstanceData()`
* Typo: `WorldTolocal()` → `WorldToLocal()`

---

## 0.2.1.0 EDev | Logger System Implementation - 05.02.2026

Strukturiertes Logging-System für alle Hauptklassen implementiert.

### Hinzugefügt:
+ `Logger`-Klasse mit `Info`, `Warn`, `Error` und `Debug` Methoden
+ Farbcodierte Konsolen-Ausgabe (Weiß, Gelb, Rot, Grau)
+ `EnableDebug` Toggle für Debug-Nachrichten
+ Kategorisierte Log-Nachrichten: `[ENGINE]`, `[OPENGL]`, `[SHADER]`, `[TEXTURE]`, `[CHUNK]`, `[ASSETLOADER]`, `[CAMERA]`, `[INPUT]`
+ OpenGL Debug Callback kategorisiert nach Severity (`High`/`Medium`/`Low`)

### Verändert:
~ `Console.WriteLine()` durch Logger-Aufrufe ersetzt

---

## 0.2.2.0 EDev | Infinite World Architecture - 06.02.2026

Architektur für eine unendliche Welt vorbereitet.

### Hinzugefügt:
+ 64-Bit Chunk-Koordinaten (`Vector3D<long>`) für ±9,2 Trillionen Chunks pro Achse
+ TODO-Kommentare für Block-Daten, Visibility Culling, Face Culling, Greedy Meshing
+ Kommentierte Beispiel-Methode `LocalToWorldRelative()` für World-Offset Rendering

### Verändert:
~ `WorldToChunkPosition()` und `WorldToLocal()` zu `public static` geändert
~ XML-Dokumentation mit Architektur-Hinweisen erweitert

### Gefixt:
* Typo: `WorldTolocal()` → `WorldToLocal()`

---

## 0.2.3.0 EDev | ImGui Debug Display - 08.02.2026

Debug-Overlay mit FPS-Anzeige und Performance-Statistiken.

### Hinzugefügt:
+ `DebugDisplay.cs` als Static-Klasse mit `Update()` und `RenderImGui()`
+ FPS-Tracking mit Min/Max-Statistiken und Frame-Time in Millisekunden
+ Dynamische FPS-Farbcodierung: Grün ≥60, Gelb ≥30, Rot <30
+ ImGui-Fenster: transparenter Hintergrund (Alpha `0.35`), oben links (`10, 10`), Auto-Resize
+ Reset-Stats-Button

---

## 0.2.3.1 EDev | Fix: DebugDisplay General Fixes - 08.02.2026

Allgemeine Bugfixes und Verbesserungen am Debug-Display.

### Verändert:
~ FPS-Farbcodierung zuverlässiger implementiert
~ ImGui-Layout und Abstände optimiert
~ Floating-Point-Formatierung vereinheitlicht

### Gefixt:
* Reset Stats Funktionalität stabilisiert

---

## 0.2.4.0 EDev | ImGui Debug Display Improvements - 08.02.2026

Stabilitäts- und Layout-Verbesserungen am Debug-Display.

### Verändert:
~ Stabile FPS-Berechnung mit Akkumulator und 1s-Updateintervall
~ ImGui-Fensterflags, Positionierung und Transparenz optimiert

### Gefixt:
* Min-/Max-FPS-Tracking und Frame-Time-Anzeige korrigiert
* Reset-Stats-Button repariert

---

## 0.3.0.0 EDev | Refactor: WindowManager Abstraction - 08.02.2026 ⚠️ BROKEN

Beginn der Architektur-Refaktorierung. Programm läuft aktuell nicht.

### Hinzugefügt:
+ `WindowManager` als Singleton (zentralisiert Fenster, GL Context und Input)
+ `WindowSettings` für flexible Fensterkonfiguration (`Title`, `Width`, `Height`, `GL Version`, `Debug Context`)
+ Event-basierte Architektur: `OnLoad`, `OnUpdate`, `OnRender`, `OnClose`

### Verändert:
~ `Program.Main()` auf ~10 Zeilen vereinfacht
~ Globale statische Variablen für `Window`/`GL`/`Input` entfernt

---

## 0.3.1.0 EDev | Refactor: RenderManager Abstraction - 09.02.2026

Zentrale Render-Verwaltung implementiert, Integration ausstehend.

### Hinzugefügt:
+ `RenderManager` Singleton als zentrale Rendering-Verwaltung
+ `IRenderContext` Interface (Graphics API agnostisch): `BeginFrame`, `EndFrame`, `SetViewport`, etc.
+ `OpenGLRenderContext` als konkrete `IRenderContext`-Implementierung
+ Viewport-Management mit automatischem Window-Resize-Handling

---

## 0.3.2.0 EDev | ShaderProgram Class Finalization - 13.02.2026

Vollständige `ShaderProgram`-Klasse mit Compile-, Link- und Uniform-Management.

### Hinzugefügt:
+ `ShaderProgram`-Klasse: Vertex & Fragment Shader Kompilierung mit Fehlerprüfung
+ Uniform-Caching mit `GetUniformLocation()` und `Dictionary`-Cache
+ `SetUniform()` Überladungen für `int`, `float`, `Vector2D`, `Vector3D`, `Vector4D`, `Matrix4X4`
+ `CheckShaderCompileStatus()` und `CheckProgramLinkStatus()` Validierung
+ Dispose Pattern mit `isDisposed` Flag

---

## 0.3.3.0 EDev | ShaderManager Implementation & Documentation - 15.02.2026

Zentrale Shader-Verwaltung als Singleton implementiert.

### Hinzugefügt:
+ `ShaderManager` Singleton mit Thread-safe Initialization (Lock-Pattern)
+ Shader-Caching: `LoadProgram()`, `GetProgram()`
+ Aktive Program-Verwaltung: `UseProgram()`, `UnbindProgram()`
+ XML-Dokumentation für alle Public Methods
+ Logger-Integration mit `[SHADER]`-Kategorie

### Verändert:
~ `Program.cs` nutzt `ShaderManager` statt direkter `ShaderProgram`-Verwaltung

---

## 0.3.4.0 EDev | API Abstraction: Graphics API Agnostic Shader System - 15.02.2026

Vollständige Graphics-API-Abstraktionsschicht für Shader.

### Hinzugefügt:
+ `IShaderProgram` Interface (API-agnostisch): `Compile`, `Use`, `SetUniform`
+ Factory Pattern im `ShaderManager` für automatische Backend-Erkennung
+ `OpenGLShaderProgram` als konkrete OpenGL-Implementierung mit injiziertem GL-Context

### Verändert:
~ `ShaderManager` arbeitet ausschließlich mit `IShaderProgram` Interface

---

## 0.3.5.0 EDev | Shader System Abstraction & File Loading - 15.02.2026

Shader-System vollständig funktional mit Datei-Loading und Performance-Optimierungen.

### Hinzugefügt:
+ Shader-Dateisystem: `.vert` und `.frag` aus `assets/base/shaders/opengl/` laden
+ `basic.vert` (Vertex Shader mit Instancing-Support) und `basic.frag` (Fragment Shader)
+ State-Tracking in `UseProgram()` (bindet nur wenn nicht bereits aktiv)
+ Initialisierungs-Reihenfolge: `OnLoad`: `WindowManager` → `RendererManager` → `ShaderManager`
+ Vollständige XML-Dokumentation für `IShaderProgram`, `ShaderManager`, `OpenGLShaderProgram`

### Verändert:
~ `Program.cs` Shader-Code von >100 auf ~15 Zeilen reduziert

---

## 0.4.0.0 EDev | Texture System Part 1: API Abstraction - 16.02.2026 ⚠️ IN ENTWICKLUNG

Interfaces und Manager für das Textur-System fertig, noch nicht startbereit.

### Hinzugefügt:
+ `ITexture` Interface: `LoadFromFile()`, `LoadFromData()`, `Bind()`, `Unbind()`
+ `ITextureAtlas` Interface: `AddTexture()`, `Build()`, `GetRegion()`
+ `AtlasRegion` Struct mit Pixel- und normalisierten UV-Koordinaten
+ `TextureSettings` Record mit Presets: `PixelArt`, `Smooth`, `Atlas`
+ `TextureManager` Singleton mit Factory Pattern, Texture-Caching und Atlas-Caching

---

## 0.4.1.0 EDev | Texture System Part 2: Implementation - 16.02.2026

Textur-Management vollständig implementiert und getestet.

### Hinzugefügt:
+ `OpenGLTexture2D`: `LoadFromFile()` mit `StbImageSharp`, `LoadFromData()`, Mipmaps/Filtering/Wrapping
+ `OpenGLTextureAtlas`: Grid-Packing, automatische Größenberechnung (Potenz von 2), normalisierte UV-Koordinaten
+ `TexWrapMode` Enum: `Repeat`, `ClampToEdge`, `MirroredRepeat`
+ `TexMinFilter` Enum: 6 Optionen inkl. Mipmaps
+ `TexMagFilter` Enum: `Nearest`, `Linear`
+ `BuildBlockAtlas()` für schnelles Laden aus `assets/base/textures/blocks/`
+ `BindTexture()` / `BindAtlas()` mit State-Tracking
+ `GetBlockUV()` für UV-Zugriff

---

## 0.5.0.0 EDev | Mesh System Part 1: VAO/VBO/EBO Abstraction - 20.02.2026 🔄 IN ARBEIT

Interfaces und OpenGL-Implementierung abgeschlossen, Integration ausstehend.

### Hinzugefügt:
+ `IMesh` Interface: `Create()`, `Bind`/`Unbind`, `Draw()`, `DrawInstanced()`
+ `IVertexBuffer` Interface: `SetData<T>()`, `UpdateData<T>()`
+ `IIndexBuffer` Interface: `SetData()`
+ `VertexAttribute` Struct mit Factory Methods: `Position()`, `TexCoord()`, `Normal()`
+ `VertexLayout` Klasse mit Fluent API (`Add()`) und automatischer Stride-Berechnung
+ `VertexAttributeType` Enum: `Float`, `Int`, `UInt`, `Byte`
+ `OpenGLMesh`, `OpenGLVertexBuffer`, `OpenGLIndexBuffer` Implementierungen
+ `MeshManager` Singleton mit Factory Pattern und Mesh-Caching
+ `[MESH]`, `[VBO]`, `[EBO]` Logger-Kategorien

---

## 0.5.1.0 EDev | Project Documentation: LICENSE & README - 20.02.2026

Projekt-Dokumentation für Open-Source-Veröffentlichung erstellt.

### Hinzugefügt:
+ MIT License
+ `README.md` mit Projekt-Übersicht, Feature-Liste, Setup-Anleitung, Architektur-Dokumentation, Roadmap und Contributing Guidelines

---

## 0.5.2.0 EDev | Mesh System Part 2: Complete Implementation - 22.02.2026

Mesh-Abstraktionssystem vollständig implementiert und validiert.

### Hinzugefügt:
+ `OpenGLMesh`: `Create<T>()` für indizierte und nicht-indizierte Meshes, VAO State Management
+ `CreateQuad()` und `CreateCube()` Convenience-Methoden im `MeshManager`
+ Vollständige XML-Dokumentation für `IMesh`, `IVertexBuffer`, `IIndexBuffer`

### Verändert:
~ VAO State Pattern: 1 Bind statt VBO + EBO + Attributes (reduziert OpenGL State Changes)

---

## 0.6.0.0 EDev | Input System Part 1: Enums, State & Bindings - 24.02.2026 🔄 IN ENTWICKLUNG

Vollständiges Input-Abstraktionssystem mit Enums, State-Management und Binding-System.

### Hinzugefügt:
+ `CursorMode` Enum: `Visible`, `Hidden`, `Locked`, `Confined`, `ConfinedHidden`
+ `KeyCode` Enum: 60+ Tasten (`A`–`Z`, `0`–`9`, `F1`–`F12`, Modifiers, Navigation, Numpad, etc.)
+ `MouseButton` Enum: `Left`, `Right`, `Middle`, `Button4`, `Button5`
+ `GamepadButton` Enum: 15 Buttons (Face, Bumpers, Triggers, D-Pad, Sticks, Special)
+ `GamepadAxis` Enum: `LeftStickX`/`Y`, `RightStickX`/`Y`, `LeftTrigger`, `RightTrigger`
+ `InputActionType` Enum: `Pressed`, `Held`, `Released`, `LongPress`, `DoublePress`, `Axis`
+ `InputState` Klasse: Keyboard/Mouse/Gamepad State-Tracking, Long Press (`0.5s`), Double Press (`0.3s`), Key-Kombinationen
+ `InputAction` Klasse: `Name`, `Type`, `Triggered`/`AxisChanged` Events, Fluent Binding API
+ `InputBinding` System: `KeyBinding`, `MouseButtonBinding`, `GamepadButtonBinding`, `GamepadAxisBinding` mit Serialization

---

## 0.6.1.0 EDev | Input System Part 2: InputManager & Silk.NET Integration - 25.02.2026 🔄 IN ENTWICKLUNG

`InputManager` implementiert, Integration in `Program.cs` ausstehend.

### Hinzugefügt:
+ `InputManager` Singleton mit Thread-safe Initialization
+ Cursor-Control-System: `SetCursorMode()`, `LockCursor()`, `UnlockCursor()`, `ToggleCursorLock()`
+ Direct Input Query API: `IsKeyDown`/`Pressed`/`Released`/`LongPressed`, `GetMousePosition`/`Delta`, `GetGamepadAxis`, etc.
+ `GetMovementVector()`: WASD + Gamepad Fallback, normalisierte Diagonalbewegung
+ `GetLookVector()`: Mouse-Delta + Gamepad Fallback
+ `RegisterAction()`, `IsActionTriggered()`, `CheckAction()`
+ Default Action Bindings: `MoveForward`/`Backward`/`Left`/`Right`, `MoveUp`/`Down`, `Sprint`, `ToggleCursorLock`
+ Event Handler für Keyboard, Mouse und Gamepad (Silk.NET Integration)
+ `InputConverter`: `ConvertKey()`, `ConvertMouseButton()`, `ConvertGamepadButton()`

---

## 0.6.2.0 EDev | Input System Part 3: Device Abstraction & Converters - 26.02.2026 🔄 IN ENTWICKLUNG

Device-Abstraktionsschicht implementiert, Finalisierung ausstehend.

### Hinzugefügt:
+ `IInputDevice` Interface: `Name`, `IsConnected`, `Initialize()`, `RegisterEvents()`, `UnregisterEvents()`, `Poll()`
+ `KeyboardDevice`: Event-basierter Silk.NET Keyboard-Wrapper (`OnKeyDown`/`OnKeyUp`)
+ `MouseDevice`: Event-basierter Silk.NET Mouse-Wrapper inkl. `SetCursorMode()` und `RawMouse` Property
+ `GamepadDevice`: Hybrid-Wrapper (Events + Polling für Achsen), `TriggerThreshold` (`0.5f`)
+ `InputConverter` als separate Static-Klasse mit `KeyConverter`, `MouseConverter`, `GamepadConverter`
+ `InputAnalyzer` Placeholder-Klasse für zukünftige Pattern-Erkennung

### Verändert:
~ `InputState` Fields auf `internal` geändert für direkten Device-Zugriff
~ `TriggerValues` Dictionary und `SetTriggerValue()` zu `InputState` hinzugefügt

---

## 0.6.3.0 EDev | Input System Part 4: Complete Implementation - 28.02.2026

Input-System vollständig implementiert und validiert.

### Hinzugefügt:
+ `InputRegistry`: Getrennt vom `InputManager`, Engine-Defaults, `ProcessActions()`
+ `InputAnalyzer` als Query-Interface für Camera/Debug/Editor (`GetMovementVector`, `GetLookVector`, `IsDebugCombo`)
+ Vollständige Camera-Integration: `Camera.Update(deltaTime)` statt 8 `bool`-Parameter

### Verändert:
~ `InputManager` auf Device-Abstraktion refaktoriert
~ Zeit-Injektion: `EndFrame(deltaTime)` statt selbst zählen

### Gefixt:
* `MouseDevice.OnMouseDown` rief fälschlicherweise `SetMouseButtonUp` auf
* `MouseDevice.OnMouseUp` fehlte komplett
* `GamepadDevice` Tippfehler in Methodennamen
* `InputBinding` fehlende Parse-Methoden ergänzt

---

## 0.6.3.1 EDev | Bugfix: Rendering Pipeline & Input Integration - 28.02.2026

Kritische Rendering- und Input-Bugs behoben.

### Gefixt:
* `OnRender()` übergab keine View/Projection-Matrizen an Shader → Cube war unsichtbar
* `BeginFrame`/`EndFrame`-Reihenfolge korrigiert (vorher: `EndFrame` → Camera → `BeginFrame`, jetzt: `BeginFrame` → Camera → `EndFrame`)
* `Camera.Update()` rief nicht-existente Methoden auf (`ApplyMovement`/`ApplyRotation` → `ProcessMovement`/`ProcessRotation`)
* `MeshManager.CreateCube()` Signatur korrigiert (`size` → `size` + `AtlasRegion`)
* `InputAnalyzer` wurde in `InputManager.Initialize()` nicht initialisiert (`null`)
* Rotation-Berechnung Typo: `yawRad 180` → `180f`

---

## 0.6.3.2 EDev | Input System: Documentation & Code Comments - 01.03.2026

Vollständige XML-Dokumentation für das gesamte Input-System.

### Hinzugefügt:
+ XML-Dokumentation für `InputManager`, `InputState`, `InputBinding`, `InputAnalyzer`, `InputRegistry`, `InputConverter` und alle Device-Klassen
+ Enum-Dokumentation für alle Werte (`KeyCode`, `MouseButton`, `GamepadButton`, etc.)
+ Inline-Comments für komplexe Logik (Action-Evaluierung, Lifecycle, Trigger-Threshold, Delta-Berechnung)

---

## 0.7.0.0 EDev | Game Loop Architecture: Camera & Chunk System Part 1 (Skeleton) - 02.03.2026 🔄 IN ENTWICKLUNG

Architektur-Skelett implementiert, keine Funktionalität vorhanden.

### Hinzugefügt:
+ `GameLoop`: 5-Phasen-Modell (`BeginFrame`, Fixed Ticks, World Scheduler, Variable Update, Late Update)
+ `TimeManager` Singleton: Fixed Delta Time (`1/60s`), Frame Delta Time, Simulation/World Time Scale, Interpolation Alpha, Spiral of Death Prevention (max 5 Ticks)
+ `ChunkCoord` Struct: 64-Bit Koordinaten (`long X`/`Y`/`Z`), `DistanceSquaredTo()`, `IEquatable`
+ `ChunkState` Enum: `Requested`, `Loading`, `Meshing`, `Active`, `Sleeping`, `Serializing`, `Unloaded`
+ `ChunkPriority` Enum: `Critical` (60 TPS), `High` (30 TPS), `Medium` (10 TPS), `Low` (2 TPS), `Background` (1 TPS)
+ `ChunkJob` Klasse: Metadata, `UpdatePriority()`, dynamische TickRate-Anpassung
+ `WorldRelevanceFilter`: Distanz-Konfiguration (Render 16, Simulation 24, Load 32, Unload 40), `ShouldRender`/`Simulate`/`Load`/`Unload`
+ `Frustum` Struct: `ExtractFromMatrix()`, `Intersects()` für AABB (Skelett)
+ `WorldScheduler` Singleton: `8ms` Budget, 5 Task-Typen, `PriorityQueues`, Telemetry
+ `SchedulerTask` Enum: `ChunkLoading`, `ChunkMeshing`, `BlockUpdates`, `Lightning`, `EntitySimulation`

---

## 0.7.1.0 EDev | Camera Manager System Part 2: Complete Camera Implementation - 03.03.2026 🔄 IN ENTWICKLUNG

Vollständiges modulares Camera-Management-System implementiert.

### Hinzugefügt:
+ `CameraManager`: Zentrale Verwaltung mit `Update()`, `GetVisibilityContext()`, `SetMotionMode()`, `TeleportTo()`
+ `CameraTransform`: `LocalPosition`, `Yaw`/`Pitch`/`Roll`, `Forward`/`Right`/`Up`/`ForwardFlat` Vektoren, Rodrigues' Rotation für Roll
+ `CameraProjection`: `BaseFov`, `FovModifier`, `EffectiveFov`, `NearPlane` (`0.05f`), `FarPlane` (`2000f`), Presets
+ `CameraMotionModel`: `MaxSpeed`, `SprintMultiplier`, `AccelerationRate`, `DecelerationRate`, `LookSensitivity`, `LookSmoothing`, `AllowRoll`, ExpDecay-basierte Bewegungsverarbeitung
+ `CameraWorldBinding`: Floating Origin Pattern, `OriginShiftThreshold` (256 Blöcke), `OriginShifted`/`ChunkChanged` Events, `LocalToWorld`/`WorldToLocal` Koordinaten-Konvertierung
+ `CameraVisibilityContext`: `ViewMatrix`, `ProjectionMatrix`, `ViewProjectionMatrix`, `Frustum`, `RenderDistanceChunks`
+ `ViewFrustum`: `ExtractFromMatrix()`, `Intersects()` für AABB und Sphere, `Plane3D` Struct
+ `MathHelper`: `Deg2Rad`, `Rad2Deg`, `Clamp`, `Lerp`, `ExpDecay` (`float` + `Vector3D` Overloads)

### Verändert:
~ `WorldRelevanceFilter.UpdateFromCamera()` nimmt jetzt `CameraVisibilityContext` statt separater Parameter
~ `GetChunkAABB()` berechnet AABB kamera-relativ für Floating Origin

---

## 0.7.1.1 EDev | Bugfix: Camera & Frustum Culling Critical Fixes - 03.03.2026

Kritische Matrix- und Frustum-Bugs behoben.

### Gefixt:
* `CameraVisibilityContext`: `ViewProjectionMatrix` Multiplikations-Reihenfolge falsch (`viewMatrix * projectionMatrix` → `projectionMatrix * viewMatrix`)
* `ViewFrustum.ExtractFromMatrix()`: Right Plane hatte identische Formel wie Left Plane (Copy-Paste-Fehler: `+` → `-`)
* `CameraMotionModel.ComputePositionDelta()`: `VerticalVelocity` Tippfehler (`VerticalVelocity + dt` → `VerticalVelocity * dt`)
* `WorldRelevanceFilter.ShouldSimulate()`: Doppelter `HasActiveEntities`-Check statt `HasWater`-Check (Copy-Paste-Fehler)
* `WorldRelevanceFilter.GetChunkAABB()`: AABB in absoluten Welt-Koordinaten statt kamera-relativ (Float-Precision-Fehler bei >1000 Blöcken)

---

## 0.7.2.0 EDev | GameLoop Integration & Camera System Refinement - 05.03.2026 🔄 IN ENTWICKLUNG

GameLoop-Architektur nahezu vollständig integriert (~95%).

### Hinzugefügt:
+ 5-Phasen Game Loop vollständig mit `CameraManager` integriert
+ Spiral of Death Prevention validiert (max 5 Fixed Ticks)
+ Interpolation Alpha für smooth Rendering zwischen Fixed Ticks

### Verändert:
~ `Camera.Update()` nimmt `dt`, `movementInput`, `lookInput`, `verticalInput`, `isSprinting`
~ Input-Integration: `BeginFrame`/`EndFrame` Lifecycle korrekt in `GameLoop`

---

## 0.7.2.1 EDev | Bugfix: Camera Rotation Axis - 08.03.2026

Kritische Kamera-Rotationsfehler behoben.

### Verändert:
~ `CameraTransform`: Quaternionen entfernt, trigonometrische Berechnung (Industriestandard für FPS-Kameras) eingeführt
~ Forward-Vektor: `X = cos(pitch)*sin(yaw)`, `Y = sin(pitch)`, `Z = -cos(pitch)*cos(yaw)`
~ Right-Vektor: Hängt nur von Yaw ab (`Y` immer `0` für horizontale Bewegung)
~ Ausführliche Code-Kommentare zur sphärisch-kartesischen Umrechnung

### Gefixt:
* Yaw war invertiert: Maus rechts → Kamera drehte nach links (`Transform.Yaw += delta.X` → `-= delta.X`)
* Seitwärts-Rotation beim Hoch/Runter-Schauen durch Quaternion-basierte lokale Achsenkombination

---

## 0.7.2.2 EDev | Mini-Fix: Yaw Positive Direction Clarification - 08.03.2026

Yaw-Konventionen dokumentiert.

### Verändert:
~ `CameraTransform`: Yaw-Kommentar präzisiert (`0°` = `-Z`, `90°` = `+X`, `-90°` = `-X`)

---

## 0.7.3.0 EDev | Documentation Restructure & Changelog Rewrite - 15.03.2026

Dokumentationsstruktur komplett überarbeitet und neu organisiert.

### Hinzugefügt:
+ Neuer Ordner `Docs/Changelogs/` als zentrale Dokumentationsablage
+ `Changelogs Alpha.md`: Vollständig neu geschriebenes Changelog mit sauberer Struktur (`### Überschriften`, `---` Trennlinien, kategorisierte Einträge)
+ `Commit Template.txt`: Englischsprachige Commit-Vorlage mit standardisiertem Format (`Added`/`Changes`/`Fixed`/`Removed`)

### Verändert:
~ `docs/` Ordner reorganisiert zu `Docs/Changelogs/` (PascalCase, klarere Hierarchie)
~ `1 - Changelogs.md` → `Changelogs Alpha.md` (beschreibender Name, kompletter Inhalt neu verfasst)
~ `Commit-Vorlage.txt` → `Commit Template.txt` (deutscher → englischer Dateiname)
~ Changelog-Format überarbeitet: Versions-Header mit Titel & Datum, Beschreibungszeilen, kategorisierte Sektionen
~ Alle 30+ Changelog-Einträge für Konsistenz und Lesbarkeit neu formatiert

### Entfernt:
- Alte `docs/` Ordnerstruktur (`1 - Changelogs.md`, `notes/Commit-Vorlage.txt`)
- Altes unstrukturiertes Changelog-Format

---

## 0.7.3.1 EDev | Kamera XML-Summaries - 16.03.2026

### Hinzugefügt:
+ XML-Summary-Kommentare für das Kamera-System zur Verbesserung der Intellisense- und Dokumentationsqualität (z. B. `CameraManager`, `CameraTransform`, `MotionModel`, `WorldBinding`, `VisibilityContext`, `ViewFrustum`)

---

## 0.7.3.2 EDev | Input System Bugfixes - 16.03.2026

### Gefixt:
* `MouseDevice.OnMouseMove` überspringte vorher gesetztes `skipNextDelta` nicht — jetzt wird bei gesetztem Flag `lastPosition` aktualisiert, `skipNextDelta` zurückgesetzt, Position gesetzt und ohne Delta zurückgegeben (`MouseDevice.cs`).
* `InputBinding`-Unterklassen behandelten `InputActionType.DoublePress` nicht — hinzugefügt: `DoublePress`-Fall, der aktuell `false` zurückgibt und mit `// TODO: implement DoublePress timer` kommentiert ist, damit es still fehlschlägt statt durchzufallen (`InputBinding.cs`).
* `InputState.EndFrame()` verursachte jede Frame eine LINQ-Allokation beim Entfernen freigewordener Keys — ersetzt durch wiederverwendbare Liste `_keysToRemove` zur Allocation-Reduktion (`InputState.cs`).
* `InputState.BeginFrame()` kopierte Sets manuell per `foreach` — ersetzt durch `PreviousKeys.UnionWith(CurrentKeys)` (und analog für Maus/Gamepad) zur Vereinfachung und geringeren Overhead (`InputState.cs`).
* Shortcut-Methoden im `InputManager` nutzten `analyzer!` ohne Guard — `EnsureInitialized()` eingeführt und in allen Shortcut-Methoden aufgerufen, sodass Zugriff vor Initialisierung eine aussagekräftige Ausnahme wirft (`InputManager.cs`).
* `InputManager.SetCursorMode()` loggte immer, auch wenn der Modus unverändert war — früher Rückkehr wenn `currentCursorMode == mode` hinzugefügt, um unnötige Logs und Aufrufe zu vermeiden (`InputManager.cs`).
* Doppelte Hardcodierung für `LongPress`/`Deadzone` entfernt — `InputConstants` eingeführt mit `LongPressThreshold = 0.5f` und `DefaultDeadzone = 0.15f`; Verwendungen in `InputAnalyzer`, `KeyBinding` und `GamepadAxisBinding` ersetzt (`InputConstants.cs`, `InputAnalyzer.cs`, `InputBinding.cs`).

---

## 0.7.3.2 EDev | Window Manager & Window Settings Bugfixes - 17.03.2026

### Gefixt:
* `GlContext?.Dispose()` in `Dispose()` ergänzt (verhindert GPU-Leak).
* `instance = null` nach `Dispose()` im Lock gesetzt (Singleton korrekt freigegeben).
* `ObjectDisposedException`-Guard hinzugefügt in `Run()`, `Close()` und `CenterWindow()` (schützt vor Aufrufen nach Dispose).
* Events in `Dispose()` auf `null` gesetzt (verhindert Delegate-/Memory-Leaks).
* `DebugContext` mit `#if DEBUG` automatisiert (Debug-Kontext nur in Debug-Builds aktiviert).

---

## 0.7.3.3 EDev | AssetLoader: Modded precedence & thread-safe cache - 17.03.2026

### Verändert:
~ Suchreihenfolge für Assets geändert: Suche zuerst in `assets/modded/{subfolder}`, danach in `assets/base/{subfolder}` — Mods überschreiben nun Basis-Assets.  
~ Cache-Implementierung überarbeitet: `Dictionary<string,string>` → `ConcurrentDictionary<string,string>`; notwendige `using` (`System.Collections.Concurrent`) hinzugefügt; Logging ergänzt.

### Behoben:
* Prioritäts-Bug: `modded`-Assets wurden nicht vor `base` ausgewertet — korrigiert.  
* Thread-Safety: Race-Condition / gleichzeitiger Zugriff auf `PathCache` behoben durch threadsicheren Cache.

---

## 0.7.3.4 EDev | Renderer Safety & Debug - 17.03.2026

### Verändert:
~ OpenGL: Aktivierung von Debug-Output (`gl.Enable(EnableCap.DebugOutput)` / `gl.Enable(EnableCap.DebugOutputSynchronous)`) nun nur in Debug-Builds (`#if DEBUG`).
~ RendererManager: `BeginFrame()` und `EndFrame()` prüfen jetzt, ob ein `RenderContext` vorhanden und initialisiert ist; andernfalls wird eine `InvalidOperationException` geworfen.
~ RendererManager: Sichtbarkeit von `OnWindowResize` auf `private` geändert.
~ RendererManager: Singleton-Instanz wird in `Dispose()` thread-sicher zurückgesetzt (`lock (instanceLock) { instance = null; }`).

---

## 0.7.3.5 EDev | Shader-Fehlerbehebungen - 17.03.2026

### Verändert:
~ `ShaderManager`: `shaderCache` ersetzt durch `ConcurrentDictionary<string, IShaderProgram>`; alle relevanten Verwendungen (`TryGetValue`, Indexer-Zuweisung) angepasst.

### Gefixt:
* `OpenGLShaderProgram.Compile()`: Fehlermeldung bei Fragment-Shader-Kompilierung korrigiert — nun lautet die Exception-Nachricht "Fragment shader compilation failed".
* `ShaderManager.Dispose()`: Statische `instance` nach Dispose auf `null` gesetzt, so dass eine Reinitialisierung möglich ist.
* `ShaderManager.LoadFromFiles()`: Prüft jetzt `File.Exists()` für `vertexPath` und `fragmentPath` und wirft bei fehlender Datei eine klare `FileNotFoundException` mit der betroffenen Pfadangabe.

---

## 0.7.3.6 EDev | TextureManager: Binding & Safety Fixes - 17.03.2026

Kleinere Stabilitäts- und Korrekturarbeiten am `TextureManager` bzgl. Bind-State, Dispose-Guards und Atlas-Building.

### Hinzugefügt:
+ `ThrowIfDisposed()`-Hilfsmethode (verwendet `ObjectDisposedException.ThrowIf(isDisposed, this)`) und Guard-Aufrufe am Beginn aller öffentlichen Methoden
+ Ordnerprüfung in `BuildAtlasFromFolder()` (`Directory.Exists()` → wirf `DirectoryNotFoundException`) und Warnlog, wenn keine `.png` Dateien gefunden werden

### Verändert:
~ Bind-State-Felder von einfachen `string`-Flags auf `(string name, uint unit)?` umgestellt — Bindings sind jetzt einheitenbewusst  
~ ~~`BuildBlockAtlas()` verwendet nun `AssetLoader.GetTexturePath(...)` statt eines hartkodierten Pfads~~
~ `BuildAtlasFromFolder()` verwendet `Directory.GetFiles(...)` zur Anzahl-Prüfung vor dem Loop

### Behoben:
* `BindTexture()` setzte fälschlich `boundAtlas` und löschte `boundTexture` — jetzt wird `boundTexture` korrekt gesetzt (inkl. Unit)  
* Kompilationsfehler durch `.Length` auf `IEnumerable<string>` behoben (ersetzen durch `GetFiles`-Variante)
* Atlas Row-Wrap-Bug auf `currentY *= textureSize` → `currentY += textureSize`

---

## 0.7.3.7 EDev | AssetLoader: Texture folder helper - 17.03.2026

Kleine Ergänzung zur Asset-Verwaltung und Anpassung am `TextureManager`.

### Hinzugefügt:
+ `AssetLoader.GetTextureFolder(string relativePath)` — Helper zum Zurückgeben vorhandener Asset-Ordnerpfade (prüft `assets/modded/...` und `assets/base/...`)

### Verändert:
~ `TextureManager.BuildBlockAtlas()` verwendet jetzt `AssetLoader.GetTextureFolder("blocks")` statt eines hartkodierten Ordners oder `GetTexturePath(...)`

### Behoben:
* Verhindert `DirectoryNotFoundException` durch doppelte Pfadbildung beim Ermitteln von Texture-Ordnern

---

## 0.7.3.8 EDev | Mesh: Fixes und Verbesserungen - 18.03.2026

Verbesserungen und Fehlerbehebungen im Mesh-Subsystem (Vertex-Buffer, MeshManager, Primitive-Erzeugung).

### Hinzugefügt:
+ `MeshManager.RemoveMesh(string name)` — Methode zum sicheren Entfernen und Dispose eines Meshes aus dem Cache.
+ Privater `struct Vertex { float X, Y, Z, U, V; }` zur typsicheren Darstellung von Vertex-Daten für Quad/Cube-Erzeugung.

### Geändert:
~ `MeshManager.Dispose()` setzt nach Aufräumen nun `meshFactory = null` und `instance = null`, damit der Singleton sauber zurückgesetzt wird.
~ `CreateQuad()` / `CreateCube()` prüfen nach `CreateMesh()` jetzt `mesh.IsInitialized` und kehren bei bereits initialisiertem Mesh frühzeitig mit einer Warnung zurück.
~ `CreateQuad()` / `CreateCube()` verwenden nun das private `Vertex`-Struct statt roher `float[]` für bessere Typensicherheit.

### Behoben:
* `OpenGLVertexBuffer.SetData()` leakte GPU-Speicher bei erneutem Aufruf; alte Buffer werden jetzt vor dem Erzeugen eines neuen Buffers gelöscht.
* `OpenGLVertexBuffer.UpdateData()` stürzte ab, wenn es vor `SetData()` aufgerufen wurde; es gibt jetzt eine Guard‑Prüfung und wirft eine `InvalidOperationException` wenn der Buffer nicht initialisiert ist.

---

## 0.7.3.9 EDev | TimeManager: Clamp für TimeScale, MaxTicksPerFrame & Reset - 18.03.2026

Kurz: Verbesserte Stabilität der Game-Loop durch TimeScale-Clamping, Entfernen einer hardcodierten Grenz-Variable und Hinzufügen einer Reset-Utility.

### Hinzugefügt:
+ Private Klassenkonstante `MaxTicksPerFrame = 5`
+ `public void Reset()` Methode, die `FrameDeltaTime`, `UnscaledFrameDeltaTime`, `FrameCount`, `TickCount`, `simulationAccumulator`, `WorldTime`, `UnscaledTotalTime` zurücksetzt; setzt `SimulationTimeScale` und `WorldTimeScale` auf `1.0` und `IsWorldPaused` auf `false`

### Verändert:
~ `SimulationTimeScale` und `WorldTimeScale`: Auto-Properties → Properties mit privatem Backing-Field und `Math.Clamp` im Setter (`SimulationTimeScale`: 0.0–10.0, `WorldTimeScale`: 0.0–100.0)  
~ Ersetzte hardcodierte `5` in `ConsumeFixedTicks()` durch `MaxTicksPerFrame` Konstante

---

## 0.7.3.10 EDev | Engine Startup & Shader-Caching Fixes - 18.03.2026

### Hinzugefügt:
+ `GameLoop`: privates Feld `activeShader` vom Typ `IShaderProgram?` zur Zwischenspeicherung des geladenen Shader-Programms

### Verändert:

~ `GameLoop`: Shader-Referenz wird nun in `activeShader` gecached statt per String-Lookup bei jedem Render; `UseProgram("basic")`-Lookup entfernt und durch direkten `activeShader.Use()` ersetzt

### Behoben:
* `KingsEngine.Start()`: `windowManager.Run()` und `windowManager.Dispose()` in `try/catch/finally` gewrappt; bei Ausnahme wird `Logger.Error("[ENGINE] Fatal crash: ...")` geloggt und im `finally` `windowManager.Dispose()` + `Logger.Info("[ENGINE] Cleanup complete")` ausgeführt (stellt Dispose-Garantie sicher)
* `GameLoop.OnRender()`: Early-Return (`if (testCube is null || activeShader is null) return;`) ergänzt, um Nullzugriffe zu verhindern
* `GameLoop.OnLoad()`/`OnRender()`: `uTexture`-Uniform-Aufruf aus `OnLoad` entfernt und im `OnRender` zur Renderzeit gesetzt

---

## 0.8.0.0 EDev | 'Chunk System Foundation' - 21.03.2026

Erste Implementation des Chunk-Datensystems sowie eines naiven Mesh-Builders.
Ein einzelner 16x16x16 Chunk wird korrekt als Mesh gebaut und über den
bestehenden Render-Pfad dargestellt. Grundlage für alle weiteren World-Systeme.

### Hinzugefügt:
+ `Chunk.cs` — Blockdaten-Klasse (16x16x16, byte[,,]), mit `GetBlock`/`SetBlock`/`IsAir`/`IsInBounds`
+ `ChunkMeshBuilder.cs` — Naiver Mesh-Builder, generiert alle 6 Faces pro solidem Block
+ Face-Definitionen für alle 6 Richtungen (+Y/-Y/+Z/-Z/+X/-X) mit korrekten UVs
+ Atlas-Integration: Block-UVs werden über `TextureManager.GetBlockUV()` bezogen
+ `GameLoop`-Verdrahtung: Test-Chunk (16x16 Bodenplatte) wird geladen und gerendert

### Verändert:
~ `GameLoop`: `testCube` ersetzt durch `testChunkMesh` via `ChunkMeshBuilder`
~ `OnLoad`: Chunk-Initialisierung und Mesh-Build nach `MeshManager.Initialize()`

### Entfernt:
- `testCube` aus `GameLoop` entfernt (ersetzt durch Chunk-Mesh)

---

## 0.8.1.0 EDev | 'Chunk Face Culling' - 21.03.2026

Face Culling im ChunkMeshBuilder implementiert. Faces zwischen zwei soliden
Blöcken werden nicht mehr generiert. Vertex-Count um 62.5% reduziert.
Chunk-Grenz-Faces bleiben vorerst immer sichtbar.

### Hinzugefügt:
+ `FaceNeighbors` — Nachbar-Offset-Tabelle für alle 6 Richtungen

### Verändert:
~ `ChunkMeshBuilder.Build()` — Face wird nur generiert wenn Nachbar Luft ist
~ Chunk-Grenz-Faces gelten vorerst immer als sichtbar (Neighbor-Chunk-Support folgt)

---

## 0.8.1.1 EDev | 'Debug Visualizer & Input Fix' - 21.03.2026

`ChunkDebugVisualizer` implementiert mit Wireframe, Point Mode und Triangle Color.
Kritischer Bug im Input-System behoben: `IsKeyPressed` und `InputActionType.Pressed`
funktionierten nicht weil der Frame-Snapshot zu früh gesetzt wurde.

### Hinzugefügt:
+ `ChunkDebugVisualizer` — F1 Wireframe, F2 Point Mode, F3 Triangle Color
+ Debug-Actions über `InputRegistry` registrierbar (`Debug_Wireframe`/`PointMode`/`TriColor`)
+ `uDebugTriColor` und `uDebugColor` Uniforms im Fragment Shader
+ F1-F12 Mapping im `InputConverter`

### Verändert:
~ `InputState` — Snapshot von `BeginFrame()` nach `EndFrame()` verschoben
~ `KeyboardDevice` — Repeat-Events werden ignoriert (Key bereits in `CurrentKeys`)

### Gefixt:
* `InputActionType.Pressed` funktionierte nie — GLFW `PollEvents` läuft vor Update()
* `IsKeyPressed` gab immer false zurück wegen falschem Snapshot-Zeitpunkt

---


## 0.8.2.0 EDev | 'Input System Completion' - 21.03.2026

Alle InputActionTypes vollständig implementiert und über alle Devices konsistent.
DoublePress und LongPress funktionieren nun für Keyboard, Mouse und Gamepad.
Kritischer Frame-Timing Bug behoben der `IsKeyPressed` dauerhaft blockiert hat.
Input System gilt ab dieser Version als feature-complete für den aktuellen Scope.

### Hinzugefügt:
+ `DoublePress` — implementiert für `KeyBinding`, `MouseButtonBinding`, `GamepadButtonBinding`
+ `LongPress` — für `MouseButtonBinding` und `GamepadButtonBinding` nachgezogen
+ `InputState.KeyLastPressTime`, `MouseLastPressTime`, `GamepadLastPressTime` — typisierte DoublePress-Tracker pro Device
+ `InputState.MouseHoldTimes`, `GamepadHoldTimes` — HoldTime-Tracking für Mouse und Gamepad
+ `InputState.mouseButtonsToRemove`, `gamepadButtonsToRemove` — allokationsfreie Cleanup-Listen
+ `InputConstants.DoublePressTime` — konfigurierbares Zeitfenster (0.3s)
+ F1-F12 Mapping im `InputConverter`

### Verändert:
~ `InputBinding.IsDoublePress` — drei typisierte Überladungen statt einem String-Dictionary
~ `InputState.EndFrame` — HoldTime-Tracking und Snapshot für alle drei Devices
~ `InputState.BeginFrame` — geleert, Snapshot nach EndFrame verschoben
~ `KeyboardDevice.OnKeyDown` — Repeat-Events werden ignoriert

### Gefixt:
* `InputActionType.Pressed` feuerte nie — Frame-Snapshot kam vor `PollEvents`
* `InputActionType.DoublePress` war hardcoded false in allen Binding-Klassen
* `MouseButtonBinding` und `GamepadButtonBinding` hatten falschen Tracking-Key ("Key:X")

### Entfernt:
- String-basiertes DoublePressTracker Dictionary aus `InputState`
- Falsche `IsDoublePress` Methode aus `InputAction`

---

## 0.8.3.0 EDev | 'Greedy Meshing' - 22.03.2026

Greedy Meshing implementiert — benachbarte gleichartige Faces werden zu einem
einzigen großen Quad zusammengeführt. Drastische Reduktion der Vertex-Anzahl
bei homogenen Flächen. Atlas-Tiling im Fragment Shader ermöglicht korrekte
Textur-Wiederholung auf großen Quads ohne Stretch-Artefakte.

### Hinzugefügt:
+ `GreedyChunkMeshBuilder` — Greedy Meshing für alle 6 Face-Richtungen
+ Atlas-Tiling im Fragment Shader via `fract()` und `uAtlasMin`/`uAtlasMax` Uniforms
+ `uAtlasMin` und `uAtlasMax` Uniforms in `basic.frag` und `GameLoop.OnRender`

### Verändert:
~ `GameLoop` — `GreedyChunkMeshBuilder` ersetzt `ChunkMeshBuilder`
~ `basic.frag` — Tiling-UV Berechnung statt direktem Atlas-UV Sample

---

## 0.8.4.0 EDev | 'BackFace Culling & Winding Fix' - 22.03.2026

BackFace Culling aktiviert und Winding Order für negative Face-Richtungen
korrigiert. Alle 6 Seiten eines Chunks sind nun korrekt von allen Kamera-
Positionen aus sichtbar.

### Hinzugefügt:
+ `IRenderContext.SetBackFaceCullingEnabled()` — API-agnostische Methode
+ `OpenGLRenderContext.SetBackFaceCullingEnabled()` — GL_CULL_FACE Implementierung

### Verändert:
~ `OpenGLRenderContext.Initialize()` — BackFace Culling standardmäßig aktiviert
~ `GreedyChunkMeshBuilder.AddQuad()` — umgekehrte Index-Reihenfolge für negative Richtungen

### Gefixt:
* Negative Face-Richtungen (-Y, -Z, -X) waren durch falsche Winding Order immer gecullt
* Bottom, Back und Left Faces waren von keiner Kameraposition sichtbar

---

## 0.8.5.0 EDev | 'Block Registry Foundation' - 23.03.2026 🔄 IN ENTWICKLUNG

Erste Implementation des Block-Registry-Systems mit `ResourceLocation`, `BlockDefinition`,
`BlockRenderType` und `CollisionShape`. Registry verwaltet Blöcke über namespaced String-IDs
und vergibt numerische IDs automatisch zur Laufzeit. Vertex Layout auf 9 floats erweitert
damit verschiedene Blocktypen in einem Draw Call gerendert werden können.

### Hinzugefügt:
+ `ResourceLocation` — namespaced Block-Identifier ("cya:dirt"), in Engine.Assets
+ `IBlockDefinition` — Interface für Block-Typen mit RenderType und CollisionShape
+ `BlockDefinition` — unveränderliche Block-Datenbeschreibung mit Factory-Methode
+ `BlockRenderType` — Invisible, Opaque, Transparent, Cutout, TransparentCutout, Liquid, Custom
+ `CollisionShape` — None, Full, Custom
+ `IBlockRegistry` — Interface für bidirektionale ID-Lookup-Tabelle
+ `BlockRegistry` — automatische numerische ID-Vergabe, Lookup per byte/string/ResourceLocation
+ `BlockRegister` — Vanilla-Blöcke (Air, Dirt, Stone) mit RegisterAll()
+ `VertexAttribute.AtlasRegion()` — vec4 Atlas-Region Attribut (location 2)
+ `VertexLayout.PositionTexCoordAtlas()` — 9-float Layout (Position + UV + Atlas-Region)
+ Debug Texture Fallback in `TextureManager.GetBlockUV()` — zeigt debug Texture bei fehlendem Block

### Verändert:
~ `GreedyChunkMeshBuilder` — Atlas-Region direkt in Vertex-Daten statt als Uniform
~ `GreedyChunkMeshBuilder` — blockRegistry.Get(blockId) statt hardcoded "dirt"
~ `basic.vert` — aAtlasRegion Attribut (location 2), vAtlasRegion varying
~ `basic.frag` — uAtlasMin/uAtlasMax Uniforms entfernt, vAtlasRegion varying für Tiling
~ `GameLoop` — BlockRegister.RegisterAll() vor Mesh-Build
~ `GameLoop` — uAtlasMin/uAtlasMax Uniforms entfernt aus OnRender

### Gefixt:
* `HasRegion` → `HasTexture` in `TextureManager.GetBlockUV()`
* `byId` → `byNumericId` Tippfehler in `BlockRegistry.Count`
* `BlockRenderType` und `CollisionShape` aus `BlockDefinition` ausgelagert — eigene Dateien

### Entfernt:
- `uAtlasMin` und `uAtlasMax` Uniforms aus Shader und `GameLoop`
- using static `BlockDefinition` aus `IBlockDefinition` und `BlockRegister`
- Hardcoded "dirt" Texture-Lookup im `GreedyChunkMeshBuilder`

---

## 0.8.6.0 EDev | 'Block Visual System' - 25.03.2026 🔄 IN ENTWICKLUNG 

Block Visual System implementiert — Rendering-Daten vollständig von Gameplay-Daten
getrennt. BlockVisual verwaltet Texturen pro Face und RenderType. BlockVisualRegistry
mit Debug-Texture Fallback. BlockDefinition auf reine Gameplay-Eigenschaften reduziert.
ResourceLocation zu ResourceId umbenannt für Kompatibilität mit .NET Namespaces.

### Hinzugefügt:
+ `BlockFace` — Top, Bottom, Front, Back, Left, Right
+ `IBlockVisual` — Interface für visuelle Block-Beschreibung
+ `BlockVisual` — Textur pro Face, RenderType, CullFace, drei Factory-Methoden
+ `IBlockVisualRegistry` — Interface für Visual-Lookup mit Fallback
+ `BlockVisualRegistry` — Lookup per ResourceId, Fallback auf Debug-Visual
+ `BlockVisualRegister` — Vanilla Visuals für Dirt, Stone, Missing
+ `BlockDefinition.IsReplaceable` — Gameplay-Eigenschaft für ersetzbare Blöcke
+ `BlockDefinition.Missing` — Fallback-Block wenn Mod fehlt
+ `GreedyChunkMeshBuilder.AxisToFace()` — Achsen-zu-Face Übersetzung
+ `GreedyChunkMeshBuilder` — `IBlockVisualRegistry` als zweite Abhängigkeit

### Verändert:
~ `ResourceLocation` umbenannt zu `ResourceId` — Konflikt mit .NET Namespace vermieden
~ `CullsFace` umbenannt zu `CullFace` — Singular konsistenter
~ `BlockDefinition` — RenderType und TextureName entfernt, nur Gameplay-Daten
~ `IBlockDefinition` — RenderT

---

## 0.8.7.0 EDev | 'Block Palette & Visual System' - 26.03.2026

BlockPalette implementiert mit adaptiver ID-Breite (ushort → int automatisch).
Block Visual System vollständig getrennt von Block-Definitionen. GreedyChunkMeshBuilder
nutzt jetzt Palette → Registry → Visual Pipeline statt direkter ID-Lookups.
Chunk auf ushort umgestellt. Asset-Blacklist für unused Ordner implementiert.

### Hinzugefügt:
+ `IBlockPalette` — Interface für stabile ID-Übersetzung pro Welt
+ `BlockPalette` — ushort/int adaptive IDs, Air immer ID 0, Serialisierungs-Platzhalter
+ `BlockFace` — Top, Bottom, Front, Back, Left, Right
+ `IBlockVisual` — Interface für visuelle Block-Beschreibung pro Face
+ `BlockVisual` — drei Factory-Methoden: `Create`, `CreateDirectional`, `CreateFull`
+ `IBlockVisualRegistry` — Interface mit Fallback-Garantie
+ `BlockVisualRegistry` — debug_block Fallback, niemals null
+ `BlockVisualRegister` — Vanilla Visuals für Dirt, Stone, Missing
+ `GreedyChunkMeshBuilder.AxisToFace()` — Achse/Richtung zu BlockFace
+ Asset-Blacklist in `TextureManager` — unused/debug/wip Ordner werden ignoriert

### Verändert:
~ `Chunk` — `byte[,,]` → `ushort[,,]` für Palette-IDs
~ `Chunk.GetBlock`/`SetBlock`/`IsAir` — `byte` → `ushort`
~ `GreedyChunkMeshBuilder` — Palette → ResourceId → Registry → Visual Pipeline
~ `GreedyChunkMeshBuilder` — `IBlockPalette` als dritte Abhängigkeit
~ `IBlockRegistry.Get()` — `byte` → `ushort` Parameter
~ `BlockRegistry` — `byte` → `ushort` für numerische IDs
~ `GameLoop` — `BlockPalette` initialisiert, Builder bekommt alle drei Registries
~ `BlockDefinition` — RenderType und TextureName entfernt, nur Gameplay-Daten
~ `IBlockDefinition` — RenderType und TextureName entfernt
~ `ResourceLocation` umbenannt zu `ResourceId`
~ `CullsFace` umbenannt zu `CullFace`

### Gefixt:
* Palette-IDs und Registry-IDs waren nicht synchronisiert — Builder nahm Palette-ID direkt als Registry-ID
* MissingVisual zeigte "debug" Texture die nicht im Atlas war — auf "debug_block" geändert
* `TextureManager` Fallback suchte "debug" statt "debug_block"

### Entfernt:
- TextureName aus `IBlockDefinition` und `BlockDefinition`
- RenderType aus `IBlockDefinition` und `BlockDefinition`
- using static `BlockDefinition` aus `IBlockDefinition`

---

## 0.8.8.0 EDev | 'Texture & Mesh Fixes' - 27.03.2026

Texture Bleeding vollständig behoben durch Deaktivierung von Mipmaps im Atlas,
Padding zwischen Texturen und UV-Inset. UV-Achsen im GreedyChunkMeshBuilder
korrekt auf XYZ-Koordinatensystem ausgerichtet — Texturen sind nun auf allen
6 Faces korrekt orientiert. Koordinatensystem im Builder bereinigt.

### Hinzugefügt:
+ `GreedyChunkMeshBuilder.GetUVAxes()` — explizite UV-Achsen pro Face-Richtung
+ `GreedyChunkMeshBuilder` — separate Geometrie- und UV-Achsen in `AddQuad()`
+ `OpenGLTextureAtlas` — 1 Pixel Padding zwischen Texturen beim Packen
+ `AtlasRegion.Create()` — 0.5 Pixel UV-Inset gegen Bleeding an Regionsgrenzen
+ `TextureManager` — ExcludedFolders Blacklist (unused, debug, wip)

### Verändert:
~ `TextureSettings.Atlas` — GenerateMipmaps auf false, MinFilter auf Nearest
~ `GreedyChunkMeshBuilder.Build()` — Achsen korrigiert: axis=1 für Y (Top/Bottom), axis=0 für X (Left/Right)
~ `GreedyChunkMeshBuilder.AddQuad()` — uvUAxis/uvVAxis getrennt von uAxis/vAxis
~ `GreedyChunkMeshBuilder.AxisToFace()` — korrektes XYZ-Mapping
~ `GreedyChunkMeshBuilder.GetUVAxes()` — X=(2,1), Y=(0,2), Z=(0,1)

### Gefixt:
* Texture Bleeding an Blockrändern — Mipmaps, Padding und UV-Inset
* Texturen auf Left/Right-Faces 90° gedreht — falsche UV-Achsen
* Koordinatensystem im Builder inkonsistent — axis=0/1/2 nicht korrekt auf XYZ gemappt
* Ghost-Texture "debug.png" aus bin/Debug Output-Verzeichnis entfernt

### Entfernt:
- Hardcoded UV-Skalierung in `AddQuad` (width/height direkt) — ersetzt durch Corner-basierte UV-Berechnung
- Gespiegelte UVs für negative Richtungen — Winding Order allein steuert Seitenorientierung

---

## 0.8.8.1 EDev | XML Summaries added - 28.03.2026

### Hinzugefügt:
+ XML-Summaries für Klassen in `Source/Engine/World/Block/` und für `Chunk.cs` / `GreedyChunkMeshBuilder.cs`.

### Verändert:
~ Nur Dokumentations-Änderungen (XML-Comments), keine Laufzeit-Änderungen.

---

## 0.8.8.2 EDev | Documentation Overhaul - 29.03.2026

### Verändert:
~ Technische Dokumentation der KingsEngine vollständig überarbeitet und um `Block System` sowie `Chunk System` / `GreedyChunkMeshBuilder` erweitert.
~ `Pipelines.md` von 14 auf 18 Pipelines erweitert — neu: Block-System Bootstrap, Block-Lookup, Chunk-Mesh-Generierung (`GreedyChunkMeshBuilder`) und Chunk-Daten & Palette.
~ Manager-Initialisierungsreihenfolge in der Dokumentation aktualisiert: `BlockRegister` [09] und `BlockVisualRegister` [10] ergänzt.
~ `WorldScheduler` und `WorldRelevanceFilter` in der Dokumentation klar als nicht integriertes Rohmaterial gekennzeichnet.
~ Interface-Referenz und Datentyp-Übersicht um alle Block- und Chunk-relevanten Typen (`IBlockDefinition`, `IBlockVisual`, `IBlockRegistry`, `IBlockVisualRegistry`, `IBlockPalette`, `ResourceId`, `BlockRenderType`, `BlockFace`, `CollisionShape`) erweitert.

---

## 0.8.9.0 EDev | 'Dirty Flag & Block Interaction' - 30.03.2026

Dirty Flag System implementiert — Chunks werden nur dann neu gerendert wenn sich
ihr Inhalt verändert hat. Erster Block-Interaktionstest mit Maus-Input:
Links-Klick entfernt Block, Rechts-Klick setzt Block. Greedy Meshing passt
sich automatisch an veränderte Block-Daten an.

### Hinzugefügt:
+ `Chunk.IsDirty` — Flag wird bei `SetBlock()` automatisch gesetzt
+ `Chunk.MarkDirty()` / `Chunk.MarkClean()` — manuelle State-Kontrolle
+ `Chunk.NeedsNeighborUpdate` — Flag für zukünftige Nachbar-Chunk-Updates (vorbereitet)
+ `InputManager.IsMouseButtonPressed()` / `IsMouseButtonDown()` — direkte Mouse-Queries
+ GameLoop: Dirty-Check pro Frame — Mesh wird nur bei `IsDirty == true` neu gebaut
+ GameLoop: Mouse Left/Right Input für Block-Test (hardcoded Position 8,0,8)

### Verändert:
~ `Chunk.SetBlock()` — setzt `IsDirty = true` nur wenn sich der Block wirklich ändert
~ GameLoop — `testChunk` und `meshBuilder` als persistente Fields
~ `MeshManager.RemoveMesh()` vor Rebuild — verhindert Cache-Konflikt

### Gefixt:
* Out-of-bounds Crash bei Block-Koordinaten außerhalb [0,15] — noch offen, wird mit Neighbor-Chunks gelöst

---

## 0.8.10.0 EDev | 'Chunk & Meshing Architecture' - 31.03.2026

Vollständige Architektur-Überarbeitung des Chunk- und Meshing-Systems.
Der `GameLoop` wurde von direkter Chunk-Verwaltung befreit — ein dedizierter
`ChunkManager` übernimmt ab sofort das Laden, Verwalten und Rebuilden aller Chunks.
Das Meshing-System wurde hinter ein Interface abstrahiert und der
`GreedyChunkMeshBuilder` unterstützt nun korrekte Nachbar-Chunk-Face-Checks
an Chunk-Grenzen über den neuen `ChunkNeighbourContext`.

### Hinzugefügt:
+ `ChunkManager` — Singleton, zentrale Verwaltung aller geladenen Chunks
+ `ChunkManager.Update()` — verarbeitet dirty Chunks und rebuildet Meshes pro Frame
+ `ChunkManager.Render()` — zeichnet alle geladenen Chunk-Meshes
+ `ChunkManager.GetNeighbourContext()` — erstellt `ChunkNeighbourContext` für einen Chunk
+ `ChunkManager.SetMeshBuilder()` — registriert die aktive `IChunkMeshBuilder`-Implementierung
+ `IChunkMeshBuilder` — Interface für Mesh-Builder-Implementierungen (Naive, Greedy, etc.)
+ `ChunkNeighbourContext` — reiner Datencontainer mit Referenzen auf 6 Nachbar-Chunks
+ `Chunk.NeedsToMesh` — Flag signalisiert ob ein Chunk neu gemesht werden muss
+ `Chunk.MarkNeedsToMesh()` / `Chunk.MarkMeshed()` — State-Kontrolle für Meshing-Flag

### Verändert:
~ `GreedyChunkMeshBuilder` — implementiert `IChunkMeshBuilder`, neue `Build()`-Signatur mit `ChunkNeighbourContext`
~ `GreedyChunkMeshBuilder` — `IsNeighbourAir()` ersetzt alten `GetBlock()`-Helper, löst korrekte Nachbar-Chunk-Grenzen auf
~ `GreedyChunkMeshBuilder.BuildFace()` — ungenutzter `bool _` Parameter entfernt
~ `Chunk.SetBlock()` — ruft jetzt automatisch `MarkNeedsToMesh()` auf
~ `ChunkNeighbourContext` — reiner Datencontainer, keine Logik (Border-Lookup lebt im Builder)
~ `GameLoop` — Chunk-Verwaltung, Dirty-Check und Mesh-Rebuild vollständig in `ChunkManager` ausgelagert
~ `GameLoop.OnRender()` — delegiert an `ChunkManager.Render()` statt direkt über Meshes zu iterieren

### Entfernt:
- `GameLoop.testChunkMesh` — lebt jetzt im `MeshManager`, verwaltet durch `ChunkManager`
- `GameLoop.meshBuilder` — lebt jetzt im `ChunkManager`
- `GameLoop` Dirty-Check Loop — ersetzt durch `ChunkManager.Update()`
- `ChunkNeighbourContext.GetBorderBlock()` — Logik korrekt in `GreedyChunkMeshBuilder.IsNeighbourAir()` verschoben
- `ChunkNeighbourContext.IsComplete` / `LoadedCount` — gehören nicht in einen Datencontainer

---

## 0.8.11.0 EDev 🔄 | 'Pure World-Space & Chunk Grid Architecture' - 02.04.2026

Vollständige Architektur-Überarbeitung hin zu einem reinen World-Space-System.
Alle Origin-Shifting-Mechanismen (`CameraWorldBinding`, `WorldCameraBinding`) wurden entfernt.
`CameraManager.Transform.LocalPosition` ist ab sofort eine direkte Welt-Position (Float).
Ein neues `WorldSpace`-Singleton verwaltet die autoritative Spielerposition im Chunk-Raster.
Das `ChunkGridSystem` lädt und entlädt dynamisch ein 3×3-Chunk-Gitter um den Spieler.
Mesh-Ownership wurde vollständig in den `ChunkManager` überführt — pro Chunk wird eine
eigene Model-Matrix (`uModel`) gesetzt, damit Chunks korrekt im Weltkoordinatenraum gerendert werden.

> 🔄 **In Entwicklung** — Bekannte Fehler: Mesh-Rendering-Fehler, Camera-Matrix-Fehler
> (Float-Präzision im World-Space), verbleibende Origin-Referenzen in auskommentiertem Code.

### Hinzugefügt:
+ `WorldSpace` — Singleton, autoritative Spieler-Chunk-Position (`PlayerChunk`, `NotifyPlayerMoved()`, `PlayerChunkChanged`-Event)
+ `ChunkGridSystem` — verwaltet dynamisches 3×3-Chunk-Gitter um den Spieler in reinem World-Space
+ `IChunkPopulator` — Interface für entkoppelte Terrain-Generierung (`void Populate(Chunk chunk)`)
+ `FlatWorldPopulator` — füllt `y=0`-Layer der Y=0-Chunks mit Stein
+ `CameraManager.GetWorldChunkCoord()` — berechnet `ChunkCoord` aus Float-Weltposition via `Floor(pos / 16)`
+ `MeshManager.CreateTransientMesh()` — erstellt GPU-Mesh ohne Manager-Caching (für Chunk-Meshes)
+ `Chunk.NeedsNeighborUpdate` — Dirty-Flag für Edge-Block-Kaskaden zu Nachbar-Chunks
+ `Chunk.MarkNeedsNeighborUpdated()` / `Chunk.MarkNeighborUpdated()` — State-Kontrolle für Cascade-Flag
+ `ChunkCoord` — `Equals(object?)`, `operator ==` / `!=`, `ToString()` — vollständige Dictionary-sichere Gleichheit

### Verändert:
~ `IChunkMeshBuilder.Build()` — `string meshName`-Parameter entfernt, gibt `IMesh?` zurück (`null` = leerer Chunk)
~ `GreedyChunkMeshBuilder.Build()` — nutzt `CreateTransientMesh()`, gibt `null` zurück wenn keine Vertices generiert werden
~ `ChunkManager` — besitzt `Dictionary<ChunkCoord, IMesh> chunkMeshes`, disposed Meshes bei Remove/Replace
~ `ChunkManager.Render()` — nimmt `IShaderProgram shader` entgegen, setzt pro Chunk die `uModel`-Translations-Matrix
~ `ChunkManager.Update()` — Two-Pass: Pass 1 kaskadiert `NeedsNeighborUpdate`, Pass 2 rebuildet dirty Meshes
~ `CameraManager` — gesamter `WorldBinding`- / `OriginShift`-Code entfernt, reiner World-Space
~ `Chunk.SetBlock()` — `NeedsNeighborUpdate` wird nur gesetzt wenn Blockwert sich tatsächlich ändert (Edge-Blocks)
~ `ChunkGridSystem.Update()` — Parameter in `playerWorldChunk` umbenannt (WORLD SPACE, kein Render-Space)

### Gefixt:
* `ChunkManager.Update()` — `MarkNeighborUpdated()` (Reset) statt `MarkNeedsNeighborUpdated()` (Set) aufgerufen → unendliche Cascade-Schleife behoben
* `Chunk.SetBlock()` — `MarkNeedsNeighborUpdated()` war außerhalb der Block-Change-Guard → spurious Neighbor-Updates behoben
* `ChunkCoord` — fehlendes `Equals(object?)` verursachte Boxing-Probleme in `Dictionary<ChunkCoord, ...>`-Lookups

### Entfernt:
- `CameraWorldBinding` / `WorldCameraBinding` — gesamte Origin-Shifting-Logik entfernt
- `IChunkMeshBuilder` `string meshName`-Parameter — Mesh-Naming intern in `GreedyChunkMeshBuilder` verlagert
- `ChunkMeshKey(string)`-Pattern in `ChunkManager` — ersetzt durch `Dictionary<ChunkCoord, IMesh>`
- `MeshManager` Double-Caching von Chunk-Meshes — Chunk-Meshes sind nun transient, owned by `ChunkManager`

---

## 0.8.11.1 EDev | 'Bugfix: Per-Chunk Model Matrix & Grid Radius' - 02.04.2026

Zwei kritische Rendering-Bugs aus `0.8.11.0` behoben.
Alle 9 Chunks rendern nun an ihrer korrekten Welt-Position.
Der `ChunkGridSystem`-Radius ist ab sofort vollständig konfigurierbar.

### Hinzugefügt:
+ `ChunkManager.GetRenderData()` — gibt `(IMesh Mesh, Matrix4X4<float> Model)` Tupel pro geladenem Chunk zurück; Model-Matrix via `CameraManager.Instance.WorldBinding.GetChunkLocalPosition(coord)` berechnet

### Verändert:
~ `GameLoop.OnRender()` — globales `uModel = Matrix4X4.Identity` für alle Chunks entfernt; setzt stattdessen `uModel` pro Chunk in einem `foreach` über `ChunkManager.GetRenderData()`

### Gefixt:
* `GameLoop.OnRender()` — alle 9 Chunk-Meshes wurden auf Weltposition (0,0,0) gerendert, da `uModel` einmalig auf `Matrix4X4<float>.Identity` gesetzt wurde; jede Chunk bekommt nun ihre eigene Translations-Matrix aus dem `OriginShift`-System
* `GameLoop.OnLoad()` — `ChunkGridSystem.Instance.Initialize(radius: 1, ...)` überschrieb jede Änderung am `radius`-Feld in `ChunkGridSystem.cs`; Radius ist jetzt korrekt auf `2` (5×5-Grid) gesetzt

### Entfernt:
- `ChunkManager.Render()` — Render-Loop lebt ab sofort in `GameLoop.OnRender()` via `GetRenderData()`

---

## 0.8.12.0 EDev 🔄 | 'Voxel Raycasting Foundation (DDA)' - 03.04.2026

Grundlegendes Raycasting-System für Block-Interaktion implementiert.
Der `VoxelRaycaster` nutzt den Amanatides & Woo DDA-Algorithmus für präzises, Chunk-transparentes
Voxel-Grid-Traversal — keine Float-Drift an Chunk-Grenzen, Floating-Origin-kompatibel.
`RaycastManager`, `WorldAccessor` und `IChunkProvider` legen das Fundament für ein hybrides
Raycasting-System (Voxel + Entities, erweiterbar via `IRaycaster`).
Block-Abbauen (Links-Klick) und Hinbauen (Rechts-Klick) sind grundlegend in den `GameLoop` integriert.

> 🔄 **In Entwicklung** — Bekannte Fehler: Hinbauen platziert Stein statt Dirt
> (`selectedBlockId`-Mapping fehlerhaft).

### Hinzugefügt:
+ `IRaycaster` — Interface für hybrides Raycasting; entkoppelt Voxel- und Entity-Raycasting vollständig
+ `IWorldAccessor` — Abstraktionsschicht für Block-Lesen (`TryGetBlock`) und -Schreiben (`TrySetBlock`) im World-Space
+ `IChunkProvider` — DI-Interface für Chunk-Lookup; ermöglicht Austausch des `ChunkManager` ohne Singleton-Coupling
+ `RaycastHit` — allocationsfreier `readonly struct`; enthält Hit-Flag, Welt-Position, Block-Koordinaten, Normal, Distanz, Block-ID und `IBlockDefinition`; `PlacementPosition` als berechnetes Property
+ `VoxelRaycaster` — DDA-Traversal (Amanatides & Woo); Start-Voxel-Check, deterministischer Tie-Break (X > Y > Z), konfigurierbares Block-Filter-Predicate
+ `WorldAccessor` — übersetzt World-Koordinaten via Floor-Division in Chunk→Block-Index; zentraler Schreib- und Lesepfad, kein Aufrufer muss Koordinaten-Arithmetik selbst durchführen
+ `RaycastManager` — Hybrid-Singleton; kombiniert beliebig viele `IRaycaster`-Instanzen, gibt nächsten Hit zurück; `CastOf<T>()` für typenspezifische Queries
+ `RaycastFilters` — statische Predicate-Konstanten: `Targetable`, `Collidable`, `Solid`, `Replaceable`
+ Block-Interaktion in `GameLoop.OnUpdate()` — Abbauen (Links-Klick) und Hinbauen (Rechts-Klick) via `IsMouseButtonPressed`

### Verändert:
~ `ChunkManager` — implementiert `IChunkProvider` (bestehende `GetChunk()`-Signatur, kein Breaking Change)
~ `WorldAccessor` — nutzt `IChunkProvider` statt direktem `ChunkManager.Instance`-Zugriff; Floor-Division in `TryResolve()` zentralisiert
~ `GameLoop` — `worldAccessor` und `selectedBlockId` als Instanz-Felder; Block-Interaktions-Phase in `OnUpdate()` ergänzt
~ `CameraManager.Initialize()` — Spawn-Höhe von `worldY: 0` auf `worldY: 2` angehoben (Kamera befand sich im Block-Layer)

### Gefixt:
* `VoxelRaycaster` — `tMax`-Berechnung für negative Step-Richtungen fehlte Division durch `dx` / `dy` / `dz` — DDA traversierte bei schräg nach unten oder seitwärts gerichteter Kamera komplett falsche Voxel und lieferte keine Hits
* `GameLoop` — Chunk-Koordinatenberechnung verwendete C#-Trunkierungsdivision (`/`, `%`) statt Floor-Division — `IndexOutOfRangeException` bei negativen Block-Koordinaten behoben

---

## 0.8.12.1 EDev 🔄 | 'Bugfix: Block-ID Mapping (Registry vs. Palette)' - 03.04.2026

Block-Platzierung und FlatWorld-Generierung verwendeten unterschiedliche ID-Systeme —
`BlockPalette`-IDs wurden fälschlicherweise als `BlockRegistry`-IDs behandelt.
`GreedyChunkMeshBuilder` nutzt nun ausschließlich die `BlockRegistry` für visuelle
Block-Lookups. `FlatWorldPopulator` speichert korrekte Registry-IDs in Chunk-Daten.

> 🔄 **In Entwicklung** — Bekannter Fehler: Ursprung des ID-System-Konflikts nicht
> vollständig beseitigt. Es gibt noch einen weiteren Bug in Verbindung mit dem Origin-System
> (`origin`), dessen Details noch untersucht werden. Fix gilt als vorläufig.

### Verändert:
~ `GreedyChunkMeshBuilder` — `IBlockPalette`-Abhängigkeit vollständig entfernt; Block-Lookup
  läuft nun direkt über `blockRegistry.Get(blockId)` statt über Palette → ResourceId → Registry
~ `GreedyChunkMeshBuilder` — Konstruktor-Signatur: `(IBlockRegistry, IBlockVisualRegistry)` — 
  kein `IBlockPalette`-Parameter mehr
~ `FlatWorldPopulator` — nimmt jetzt `IBlockRegistry` statt `IBlockPalette` entgegen
~ `FlatWorldPopulator` — `dirtId` wird via `registry.GetNumericId("cya:dirt")` aufgelöst (Registry-ID 2)
~ `GameLoop` — `FlatWorldPopulator`-Konstruktor bekommt `blockRegistry` statt `blockPalette`
~ `GameLoop` — `GreedyChunkMeshBuilder`-Konstruktor ohne `blockPalette`-Argument

### Gefixt:
* `GreedyChunkMeshBuilder` — Palette-ID 2 wurde als Registry-ID 2 interpretiert:
  Palette: Stone=2 → Registry.Get(2) = Stone-Definition → Stone-Textur auf Dirt-Blöcken
* `FlatWorldPopulator` — speicherte Palette-ID 1 (Dirt) statt Registry-ID 2 (Dirt) in Chunk-Daten —
  `GreedyChunkMeshBuilder` las ID 1 = `Missing`-Block → Fallback Debug-Textur auf FlatWorld-Boden

---

## 0.8.12.2 EDev | 'Bugfix: LocalToWorld Precision & Coordinate Cast' - 03.04.2026

`OriginShift.LocalToWorld()` verlor durch implizite C# `long → float` Promotion
die doppelte Präzision des `Vector3D<double>` Rückgabetyps vollständig —
der Ray-Origin hatte nur float-Präzision, was nach mehreren Origin-Shifts ein
Off-by-one im Voxel-Floor-Step verursachte und Block-Placement an Chunk-Grenzen
um exakt einen Chunk auf der X-Achse verschob.
`CameraManager.Initialize()` nutzte C# `%` statt Floor-Modulo für `LocalPosition`
— negative Spawn-Koordinaten lieferten negative Offsets statt des korrekten [0, 16)-Wertes.

> ⚠️ **Nächste Schritte** — Der Float-Shift muss zwischen Rendering-Space und
> World-Space aufgeteilt werden (`OriginShift` trennt noch nicht klar zwischen
> Render-Koordinaten und Simulations-Koordinaten).
> Ein **IMGUI Debug-Fenster** ist für die Visualisierung von `RaycastWorldPos`,
> `OriginChunk`, `CurrentChunk` und Float/Double-Drift notwendig geworden.

### Verändert:
~ `OriginShift.LocalToWorld()` — `(double)(OriginChunk.X * ChunkSize) + localPosition.X` — expliziter `(double)`-Cast vor der Addition verhindert implizite `long → float` Promotion durch C# Numeric Promotion Rules
~ `CameraManager.Initialize()` — `Transform.LocalPosition = WorldBinding.LocalOffset` statt `worldX % ChunkSize` — nutzt die bereits korrekt berechnete Floor-Modulo-Berechnung aus `WorldToChunkLocal()`

### Gefixt:
* `OriginShift.LocalToWorld()` — `long + float` wurde von C# implizit als `float`-Arithmetik ausgewertet; `Vector3D<double>` enthielt float-präzise Werte — Ray-Origin war nach mehreren Origin-Shifts um bis zu einen Block verschoben → Chunk-Koordinaten-Shift (+1 auf X-Achse) an Chunk-Grenzen
* `CameraManager.Initialize()` — C# `%`-Operator lieferte negative Werte für negative `worldX` — `Transform.LocalPosition` divergierte von `WorldBinding.LocalOffset` bei negativen Spawn-Koordinaten

---

## 0.8.13.0 EDev | 'Engine Refactor: Manuelle DI & Architektur-Neustart' - 06.04.2026

Komplette Überarbeitung der Engine-Architektur mit Einführung eines manuellen Dependency-Injection-Musters.
Die `Manager`-Klassen wurden von `private` auf `public` geändert, um die explizite Initialisierung in `GameStartup.cs` zu ermöglichen.
Eine neue Ordnerstruktur mit eigenem `Docs`-Ordner für Header-Prompts und `OldEngine` als Backup wurde etabliert.

### Hinzugefügt:
+ `GameStartup.cs` — Zentrale Initialisierung für manuelle DI-Architektur
+ `Docs/Header/Engine/Prompt Changelog&Commit.md` — Neueste Header-Prompt-Vorlage
+ `OldEngine` Ordner — Enthält Backup-Dateien der alten Engine-Struktur

### Verändert:
~ `ChunkManager` — Sichtbarkeit und Dokumentation überarbeitet
~ `GameStartup.CreateSystems()` — Neue Implementierung zur Verwaltung von `List<IUpdateable>`
~ Manager-Klassen (`CameraManager`, `InputManager`, etc.) — Konstrukt von `private` auf `public` geändert
~ Projektstruktur — Neue Ordnerhierarchie für Docs und Code erstellt

### Gefixt:
* Architektur-Muster — Manuelle Abhängigkeitsinjektion ersetzt Singleton-Pattern

### Entfernt:
- `LICENSE` — Alte Lizenzdatei entfernt

---

## 0.9.0.0 EDev | 'KingsEngine Independence: Full Architecture Overhaul' - 09.04.2026

Vollständige 6-Phasen-Architekturüberarbeitung der KingsEngine.
Die Engine ist ab dieser Version ein **eigenständiges, spielunabhängiges Framework** —
kein einziges `CyA`-Import existiert mehr im Engine-Code. CyA ist nun ein vollwertiges
Spiel (`CyAGame`), das über das `IGame`-Interface an die Engine andockt.
Kommunikation zwischen Systemen läuft ausschließlich über den `EventBus`.
Alle Manager werden per **manueller Konstruktor-DI** über den `Bootstrapper` verdrahtet —
keine Singletons, kein globaler State, keine `.Instance`-Zugriffe.
Die Architektur folgt dem gleichen Prinzip wie professionelle Game Engines:
**Engine Core → Service Interfaces → Game Layer**.

### Hinzugefügt:

**Phase 1 — Granulare Lifecycle-Interfaces & Pipeline:**
+ `IInitializable` — Interface für einmalige Initialisierung (`Initialize()`)
+ `ITickable` — Interface für Frame-Updates (`Tick(double deltaTime)`)
+ `IRenderable` — Interface für Render-Aufrufe (`Render(double deltaTime)`)
+ `EngineLifecycle` — Pipeline-System mit 4 Stages: `PreUpdate`, `Update`, `PostUpdate`, `Render` — LIFO-Dispose-Garantie für alle registrierten Systeme

**Phase 2 — Event-System:**
+ `IEventBus` — Interface für typisierte Publish/Subscribe-Kommunikation (`Subscribe<T>`, `Publish<T>`)
+ `EventBus` — Implementierung mit `Dictionary<Type, List<Delegate>>` — kein Allokations-Overhead bei Publish
+ `MoveInputEvent` — Struct-Event: `Vector3D<float> Direction`, `bool IsSprinting`
+ `LookInputEvent` — Struct-Event: `Vector2D<float> Delta`
+ `WindowResizeEvent` — Struct-Event: `int Width`, `int Height`

**Phase 3 — PlayerController & Camera-Entkopplung:**
+ `PlayerController` — liest Input-Actions, publiziert `MoveInputEvent`/`LookInputEvent` über den EventBus
+ `CameraManager` — subscribed auf `MoveInputEvent`/`LookInputEvent` statt direkt auf `InputManager` zuzugreifen

**Phase 4 — Engine/Game-Trennung:**
+ `EngineContext` — Engine-only System-Container (`Window`, `Time`, `Renderer`, `Shader`, `Texture`, `Mesh`, `Input`, `Camera`, `Player`, `Lifecycle`, `Events`, `Initializables`)
+ `IGame` — Interface-Vertrag zwischen Engine und Game: `OnLoad(EngineContext)`, `OnUpdate(EngineContext, double)`, `OnRender(EngineContext, double)`, `OnClose()`
+ `EngineLoop` — Engine-interner Main-Loop; delegiert Game-Logik an `IGame`-Implementierung; übernimmt `BeginFrame`/`EndFrame`, Lifecycle-Ticks und Renderer-Calls
+ `CyAGame` — implementiert `IGame`; besitzt alle Spiel-Systeme (`OriginShift`, `ChunkManager`, `ChunkGridSystem`, `RaycastManager`, `BlockRegistry`, `BlockVisualRegistry`, `BlockPalette`, `WorldAccessor`)
+ `Program.cs` — `KingsEngine.Start(new CyAGame())` — eine Zeile, Game als Parameter

**Phase 5 — Service-Interface-Abstraktion:**
+ `IMeshService` — Interface: `CreateMesh`, `GetMesh`, `HasMesh`, `RemoveMesh`
+ `ITextureService` — Interface: `GetBlockUV(string textureName) → AtlasRegion`
+ `IOriginProvider` — Interface: `GetLocalPosition(long, long, long) → Vector3D<float>`

**Phase 6 — Action-basiertes Input-System:**
+ `PlayerController.Tick()` — nutzt `IsActionTriggered("MoveForward"/"MoveBack"/"MoveLeft"/"MoveRight"/"MoveUp"/"MoveDown"/"Sprint")` statt hardcodierter `GetMovementVector()`/`GetVerticalMovement()`-Queries

### Verändert:

**Engine-Kern:**
~ `KingsEngine.Start()` → `KingsEngine.Start(IGame game)` — Engine akzeptiert Spiel als Parameter
~ `Bootstrapper` — gibt `EngineContext` zurück statt `SystemContext`; erstellt ausschließlich Engine-Systeme (kein `ChunkManager`, kein `ChunkGridSystem`)
~ `CameraManager` — komplett von Chunk/World-Logik befreit: kein `WorldBinding`, kein `OriginShift`, kein `ChunkCoord`, kein `IsChunkVisible`, kein `RenderDistanceChunks`; `Initialize(float, float, float)` und `TeleportTo(float, float, float)` als reine Float-API
~ `CameraVisibilityContext` — `ChunkCoord` und `RenderDistanceChunks` entfernt; nutzt `Vector3D<float> CameraPosition`
~ `MeshManager` — implementiert `IMeshService`
~ `TextureManager` — implementiert `ITextureService`

**Game-Layer:**
~ `OriginShift` — von `KingsEngine/Camera/` nach `CyA/GameLogic/World/Camera/` verschoben; implementiert `IOriginProvider`
~ `ChunkManager` — Abhängigkeit von `MeshManager` → `IMeshService`, von `CameraManager` → `OriginShift`
~ `GreedyChunkMeshBuilder` — Abhängigkeit von `MeshManager`/`TextureManager` → `IMeshService`/`ITextureService`

### Gefixt:
* `CameraManager.Initialize()` — rekursiver Aufruf durch Selbstreferenz behoben
* `GameLoop` — doppeltes `Camera.UpdateFromInput()` pro Frame entfernt
* Alle Singleton-`.Instance`-Zugriffe zwischen Systemen eliminiert — Kommunikation nur noch über DI und EventBus

### Entfernt:
- `GameLoop.cs` — ersetzt durch `EngineLoop`
- `SystemContext` — ersetzt durch `EngineContext`
- `IUpdateable` — ersetzt durch `IInitializable`, `ITickable`, `IRenderable`
- `CameraWorldBinding` / `WorldCameraBinding` — OriginShift lebt im Game-Layer
- Alle `using Create_your_Adventure.Source.CyA.*` Imports aus der Engine (verifiziert: 0 Treffer)
- Direkte `InputManager`-Abhängigkeit in `CameraManager` — ersetzt durch EventBus-Subscriptions

---

## 0.10.0.0 EDev ✅ | 'TKingEngine Independence: Full Architecture Overhaul' - 26.05.2026

Grundlegende Architektur der `TKingEngine` vollständig restrukturiert und in eigenständige Layer aufgeteilt.
Die Engine wurde von projektspezifischer Spiellogik getrennt, wodurch `CyA` nun unabhängig auf der Engine aufbaut.
Der Fokus dieser Generation liegt auf klarer Verantwortlichkeit, modularer Erweiterbarkeit und langfristiger Wartbarkeit der gesamten Runtime-Struktur.

> **Für nächste Schritte**
>
> * Vulkan Rendering Backend in `Infrastructure`
> * Modul-Lifecycle weiter vereinheitlichen
> * Service-Kommunikation zwischen Engine und Game abstrahieren

---

### TKingEngine.Abstraction

Die `Abstraction`-Ebene definiert zentrale Verträge, Datenstrukturen und gemeinsame Typdefinitionen der Engine.
Sie bildet die technische Verbindung zwischen Public API, Runtime-Systemen und internen Engine-Komponenten.

#### Hinzugefügt:

* Gemeinsame Interfaces für modulübergreifende Kommunikation
* Zentrale Enums und Datenstrukturen für Engine-interne Verträge
* Öffentliche API-Grundlage zur Entkopplung von `Core` und `Infrastructure`

---

### TKingEngine.Core

`Core` dient als zentrale Runtime-Schicht der Engine und verwaltet Lifecycle, Timing, Eventverarbeitung und globale Kontexte.

#### Hinzugefügt:

* `EngineContext` — zentraler Laufzeitkontext der Engine
* `GameContext` — getrennte Spielkontext-Verwaltung
* `EngineLifecycle` — kontrollierter Engine-Start- und Shutdown-Prozess
* `EngineLoop` — zentrale Hauptschleife der Runtime
* `EventBus` — internes Event-Kommunikationssystem
* `TimeManager` — globale Zeit- und Tickverwaltung

---

### TKingEngine.Infrastructure

`Infrastructure` bildet die Kommunikationsschicht zwischen externen Wrappern und der eigentlichen Engine-Runtime.
Die Ebene übernimmt die Übersetzung mathematischer, grafischer und systemnaher Strukturen.

#### Verändert:

~ Einführung einer klaren Trennung zwischen Wrapper-Implementierungen und Engine-Datentypen
~ Mathematische Typen werden nun kontrolliert zwischen `Silk.NET` und Engine-Strukturen konvertiert
~ `Vector3D` (`Silk.NET`) → `Vec3D` (`TKingEngine`)

#### Verwendete Technologien:

* [Silk.NET](https://github.com/dotnet/Silk.NET?utm_source=chatgpt.com)

---

### TKingEngine.Module

Die `Module`-Ebene enthält unabhängige Engine-Systeme sowie gameplayrelevante Runtime-Komponenten.

#### Verändert:

~ Das komplette Input-System wurde neu strukturiert und modularisiert
~ Einführung eines kontextbasierten Action- und Binding-Systems
~ Interne Zustandsverwaltung des Inputs vollständig abstrahiert

#### Hinzugefügt:

* `InputAction`
* `InputAnalyzer`
* `InputBinding`
* `InputContext`
* `InputConstant`
* `InputHandle`
* `InputMap`
* `InputRegistry`
* `InputState`
* `InputServiceQuery`

#### Entfernt:

* Cursor-Verarbeitung aus dem ursprünglichen `InputManager`
* Cursor-System in eigenständiges Modul ausgelagert

---

### TKingEngine.Root

`Root` fungiert als zentraler Einstiegspunkt der Engine und verwaltet die Registrierung aller Runtime-Module.

Die Root-Schicht kennt ausschließlich die Existenz der Module, jedoch nicht deren interne Implementierung.
Module verwalten ihren eigenen Lifecycle unabhängig innerhalb der Engine.

#### Hinzugefügt:

* `EngineOrchestrator` — zentrale Modul- und Runtime-Orchestrierung
* `EngineLogging` — globale Logging-Infrastruktur

---

### Game - CyA

`CyA` wurde vollständig von der eigentlichen Engine getrennt.
Die Spiellogik baut nun unabhängig auf der `TKingEngine` auf, wodurch Engine und Game separat entwickelt, getestet und erweitert werden können.

#### Verändert:

~ Trennung von Game-spezifischen Systemen aus der Engine-Runtime
~ Vorbereitung für eigenständige Projekt- und Build-Strukturen

---

## 0.10.1.0 EDev ✅ | 'Graphics Backend Abstraction & Vulkan Support Foundation' - 26.05.2026

Das Fenstersystem wurde vollständig von der festen OpenGL-Bindung entkoppelt, um eine hersteller- und API-agnostische Rendering-Infrastruktur zu etablieren.
Durch die Einführung einer abstrakten Backend-Konfiguration unterstützt die Engine nun den dynamischen Wechsel zwischen OpenGL und Vulkan bei der Initialisierung.
Der runtime-seitige API-Kontext wird flexibel über den globalen `EngineConfig` eingespeist und evaluiert.

> **Für nächste Schritte**
> * Vulkan-spezifische Vulkan Instance
> * Validierungsschichten für Vulkan-Kontexte

---

### TKingEngine.Abstraction

Die `Abstraction`-Ebene definiert zentrale Verträge, Datenstrukturen und gemeinsame Typdefinitionen der Engine.

#### Hinzugefügt:

* `GraphicsBackendSettings` — Basisklasse zur Abstraktion von Grafik-API-Konfigurationen für die Fenstererstellung
* `VulkanSettings` — Versiegelte Konfigurationsklasse für die spezifischen Anforderungen des Vulkan-Backends (Versionierung, Validierungsschichten)

#### Verändert:

~ `OpenGLSettings` — Namespace auf `TKingEngine.Abstractions.Engine.Infrastructure.Window.Settings.OpenGL` verschoben zur Erhöhung der Modularität
~ `WindowSettings` — Namespace auf `TKingEngine.Abstractions.Engine.Infrastructure.Window.Settings.Window` verschoben

---

### TKingEngine.Infrastructure

`Infrastructure` bildet die Kommunikationsschicht zwischen externen Wrappern und der eigentlichen Engine-Runtime.

#### Verändert:

~ `SilkNetWindow` — Konstruktor akzeptiert nun `GraphicsBackendSettings` statt einer harten `OpenGLSettings`-Kopplung
~ `SilkNetWindow` — Verwendet nun Pattern-Matching über einen `switch`-Ausdruck, um die `GraphicsAPI` von `Silk.NET` dynamisch für OpenGL oder Vulkan zu konfigurieren

---

### TKingEngine.Module

Die `Module`-Ebene enthält unabhängige Engine-Systeme sowie gameplayrelevante Runtime-Komponenten.

#### Verändert:

~ `WindowModule` — Instanziierung des `SilkNetWindow` angepasst, um die plattformübergreifenden Grafik-Einstellungen via `EngineConfig.Graphics` zu übergeben

---

## 0.10.2.0 EDev 🔄 | 'Vulkan Instance & Debug Infrastructure' - 27.05.2026

> Grundlegende Vulkan-Infrastruktur für Instanz-Erstellung und Validierungsausgabe implementiert.
> VulkanInstance kapselt den vollständigen Instanz-Lifecycle inklusive Extension- und Layer-Aktivierung.
> VulkanDebugMessenger bindet den nativen VK_EXT_debug_utils-Callback an das Engine-Logger-System.
> VulkanContext übernimmt die Orchestrierung der Subsysteme ohne eigene Lifecycle-Logik.
> 
> Für nächste Schritte
> 
> - VKSurface

### TKingEngine.Infrastructure

Die Infrastructure-Ebene enthält Vulkan-Wrapper, Plattformcode und die Verbindung zwischen nativer API und Engine-Systemen.

#### Hinzugefügt:

+ `VulkanInstance` — kapselt `vkCreateInstance` mit Extension- und Validation-Layer-Aktivierung; gibt bei Fehlschlag eine typisierte Exception aus
+ `VulkanDebugMessenger` — registriert einen nativen Vulkan-Callback via `VK_EXT_debug_utils`; leitet Severity-gefilterte Nachrichten an `ILogger` weiter
+ `VulkanExtensions` — statischer Helfer für Extension-Namen und `Pointer-Array-Allokation` via `SilkMarshal`
+ `ValidationLayers` — prüft zur Laufzeit ob `VK_LAYER_KHRONOS_validation` auf dem System verfügbar ist
+ `VulkanContext` — orchestriert `Vk`, `VulkanInstance` und `VulkanDebugMessenger` als konstruktorbasierter Einstiegspunkt

---

## 0.10.3.0 EDev 🔄 | 'Vulkan Surface Creation (Win32)' - 27.05.2026

Die `VulkanSurface`-Klasse implementiert die plattformabhängige Erstellung einer `VkSurfaceKHR`
über die Silk.NET KHR-Extensions. Die Architektur entkoppelt das Windowing vollständig vom
Vulkan-Layer durch `INativeWindowHandle`. Die Plattformerkennung erfolgt zur Laufzeit via
`RuntimeInformation` und ist für zukünftige Plattformen (X11, Wayland) strukturell vorbereitet.

> **Für nächste Schritte**
> - ⚠️ Swapchain-Implementierung (`VulkanSwapchain`) vorbereiten

### TKingEngine.Infrastructure

Plattformspezifische Vulkan-Surface-Erstellung über native Window-Handles ohne Abhängigkeit auf die Windowing-Implementierung.

#### Hinzugefügt:
+ `VulkanSurface` — erstellt und verwaltet `VkSurfaceKHR` über `KhrWin32Surface`; Plattformerkennung über `RuntimeInformation`; implementiert `IDisposable` zur geordneten Zerstörung des Surface-Handles
+ `INativeWindowHandle` — Abstraktion für plattformspezifische Window-Handles (`HWND`, `HINSTANCE`); entkoppelt Vulkan-Layer von Windowing-Implementierung

---

## 0.10.3.0 EDev 🔄 | 'Vulkan Swapchain Images & ImageViews' - 28.05.2026

Der VulkanSwapchain wurde um vollständige Image- und ImageView-Verwaltung erweitert
und schließt damit die Swapchain-Subsystem-Verantwortung ab.
RetrieveSwapchainImages übernimmt die zweistufige Treiberabfrage
via GetSwapchainImages, CreateImageViews erzeugt einen VkImageView
pro Image mit expliziter 2D-Konfiguration und Identity-Swizzle.
Die Dispose-Reihenfolge wurde korrekt definiert:
ImageViews werden vor dem Swapchain-Handle zerstört.

> **Für nächste Schritte**
> ⚠️ `VulkanRenderPass` implementieren — Farbattachment auf Basis von ImageFormat
> Swapchain-Rekreation bei Window-Resize vorbereiten

### TKingEngine.Infrastructure

Die Infrastructure-Ebene kapselt plattformnahe Vulkan-Wrapper und deren Lebenszyklusverwaltung.

#### Hinzugefügt:
+ `VulkanSwapchain.Images` — öffentliche Property; hält alle vom Treiber allokierten VkImage-Handles
+ `VulkanSwapchain.ImageViews` — öffentliche Property; hält einen VkImageView pro Swapchain-Image
+ `VulkanSwapchain.ImageFormat` — öffentliche Property; exponiert das selektierte Format für nachfolgende Systeme
+ `VulkanSwapchain.Extent` — öffentliche Property; exponiert den aufgelösten Extent2D
+ `VulkanSwapchain.RetrieveSwapchainImages()` — zweistufige Treiberabfrage via GetSwapchainImages (count → fill)
+ `VulkanSwapchain.CreateImageViews()` — erstellt VkImageView pro Image mit ColorBit-SubresourceRange und Identity-Swizzle

---

## 0.10.4.0 EDev 🔄 | 'Vulkan RenderPass & Framebuffer Infrastructure' - 28.05.2026

Grundlegende Vulkan-Render-Infrastruktur für den Swapchain-basierten Renderpfad implementiert.
`VulkanRenderPass` definiert die Attachment-Beschreibungen, Subpass-Layouts und externe Subpass-Dependencies für einen einzelnen Color-Output-Renderpass.
`VulkanFrameBuffer` bindet je einen `ImageView` des Swapchains an den zugehörigen `RenderPass` und verwaltet den Framebuffer-Lebenszyklus vollständig über `IDisposable`.

---

### TKingEngine.Infrastructure

Die `Infrastructure`-Ebene kapselt plattformnahe Vulkan-Wrapper und koordiniert die Kommunikation zwischen nativen API-Ressourcen und Engine-Systemen.

#### Hinzugefügt:

+ `VulkanRenderPass` — erstellt und verwaltet den nativen `VkRenderPass`-Handle; definiert einen einzelnen Color-Attachment mit `LoadOp.Clear` / `StoreOp.Store`, `ImageLayout.Undefined` als `InitialLayout` und `ImageLayout.PresentSrcKhr` als `FinalLayout`; konfiguriert eine externe Subpass-Dependency zur Synchronisation der Presentation-Engine mit dem `ColorAttachmentOutputBit`-Stage
+ `VulkanFrameBuffer` — erstellt einen `VkFramebuffer` pro Swapchain-`ImageView`; bindet jeden Framebuffer an den übergebenen `RenderPass` und die gegebene `Extent2D`; verwaltet Allokation und Freigabe aller Handles im `Dispose`-Pfad

---

## 0.10.5.0 EDev 🔄 | 'Vulkan Swapchain Lifecycle & Resize Resilience' - 29.05.2026

Die Vulkan-Swapchain-Architektur wurde grundlegend restrukturiert: Lifecycle, Recreation und Ressourcenverantwortung wurden vollständig in den neuen `VulkanSwapchainManager` ausgelagert.
`VulkanSwapchain` agiert fortan als reines GPU-Ressourcenobjekt ohne orchestrierende Verantwortung.
Resize- und Minimierungsereignisse werden über das Event-Bus-System entkoppelt verarbeitet — das Window-System referenziert die Vulkan-API niemals direkt.
XML-Dokumentation und Logger-Texte mehrerer bestehender Infrastrukturklassen wurden überarbeitet und präzisiert.

> **Für nächste Schritte**
> ⚠️ `VulkanCommandBuffer` mit `RenderPass` Integration
> ⚠️ Frames-in-Flight-Synchronisation im `VulkanSwapchainManager` noch nicht implementiert
> ⚠️ `Re-Cording` von `VulkanCommandBuffer` in `RecreateSwapchain`

### TKingEngine.Abstractions

Abstrakte Verträge zur plattformunabhängigen Kommunikation zwischen Window-Layer und Grafik-Backend.

#### Hinzugefügt:
+ `ISwapchainInvalidationHandler` — Interface zur Entkopplung von Swapchain-Invalidierung und Window-System; ermöglicht den Austausch des Grafik-Backends ohne Abhängigkeit auf Vulkan
+ `WindowResizedEvent` — GPU-agnostisches Event-DTO zur Übertragung neuer Framebuffer-Dimensionen über den Engine-Event-Bus


### TKingEngine.Infrastructure

Vulkan-Infrastrukturschicht für Swapchain-Lifecycle, Renderpass, Framebuffer, Surface, Instance und Debug-Messaging.

#### Hinzugefügt:
+ `VulkanSwapchainManager` — zentraler Orchestrator für den vollständigen Vulkan-Swapchain-Lifecycle; besitzt `VulkanSwapchain`, `VulkanRenderPass` und `VulkanFrameBuffer`; empfängt `WindowResizedEvent` über den Event-Bus und verarbeitet Resize- sowie Minimierungsereignisse über ein Dirty-Flag-System mit sicherer Recreation an der nächsten Frame-Grenze via `EnsureSwapchain`

#### Verändert:
~ `VulkanSwapchain` — Lifecycle-Verantwortung vollständig an `VulkanSwapchainManager` abgegeben; agiert als reines GPU-Ressourcenobjekt (`VkSwapchainKHR`, `VkImage`, `VkImageView`)
~ `VulkanDebugMessenger` — XML-Dokumentation und Logger-Nachrichten überarbeitet und technisch präzisiert
~ `VulkanFrameBuffer` — XML-Dokumentation und Logger-Nachrichten überarbeitet und technisch präzisiert
~ `VulkanInstance` — XML-Dokumentation und Logger-Nachrichten überarbeitet und technisch präzisiert
~ `VulkanRenderPass` — XML-Dokumentation und Logger-Nachrichten überarbeitet und technisch präzisiert
~ `VulkanSurface` — XML-Dokumentation und Logger-Nachrichten überarbeitet und technisch präzisiert

---

## 0.10.6.0 EDev 🔄 | 'Vulkan Command System Foundation' - 31.06.2026

Das Vulkan-Command-System wurde als dreischichtige Architektur implementiert, die Allokation, Besitz und Aufzeichnung von GPU-Befehlen strikt trennt.
`VulkanCommandPool` übernimmt ausschließlich die Verwaltung des `VkCommandPool`-Handles, `VulkanCommandBuffer` besitzt genau einen primären `VkCommandBuffer` und verwaltet dessen Aufzeichnungszustand, während `VulkanCommandRecorder` als zustandsloser Dienst Render-Kommandos in einen laufenden Buffer schreibt.
Die Architektur ist kompatibel mit Swapchain-Rekreation und vorbereitet für eine Frames-In-Flight-Implementierung mit einem Buffer pro Swapchain-Image.


### TKingEngine.Infrastructure

Die `Infrastructure`-Ebene enthält den gesamten Vulkan-Plattformcode der Engine.
Das `VKCommand`-Subsystem kapselt die vollständige Lebenszyklus-Verwaltung von Vulkan-Befehlsobjekten in drei klar verantwortlichen Klassen.

#### Hinzugefügt:
+ `VulkanCommandPool` — erstellt und besitzt einen `VkCommandPool`, gebunden an einen Graphics-Queue-Family-Index; `CommandPoolCreateFlags.ResetCommandBufferBit` erlaubt individuelles Buffer-Reset ohne Pool-Reset
+ `VulkanCommandBuffer` — alloziert genau einen primären `VkCommandBuffer` aus einem `VulkanCommandPool`; verwaltet den Aufzeichnungszustand über `isRecording` und wirft `InvalidOperationException` bei ungültigen Zustandsübergängen in `Begin()`, `End()` und `Reset()`
+ `VulkanCommandRecorder` — zustandsloser Aufzeichnungsdienst ohne Ressourcenbesitz; implementiert `BeginRenderPass()` via `vkCmdBeginRenderPass` mit vollständiger `RenderPassBeginInfo`-Konfiguration und `EndRenderPass()` via `vkCmdEndRenderPass`

---

## 0.10.7.0 EDev 🔄 | 'Vulkan Frame Synchronization Primitives' - 31.06.2026

Die `VulkanSynchronization`-Klasse kapselt sämtliche nativen Vulkan-Synchronisationsobjekte,
die für einen Single-Frame-in-Flight-Rendering-Loop erforderlich sind.
Die Architektur folgt dem Single-Responsibility-Prinzip: Rendering-Logik, Queue-Submission,
Präsentation und Swapchain-Verwaltung verbleiben vollständig außerhalb dieser Klasse.
Der `inFlightFence` wird mit `FenceCreateFlags.SignaledBit` initialisiert, um einen CPU-Stall beim ersten Frame zu verhindern.


### TKingEngine.Infrastructure

Die `Infrastructure`-Ebene enthält plattformnahe Vulkan-Wrapper mit klar definierten Ressourcenverantwortlichkeiten.

#### Hinzugefügt:
+ `VulkanSynchronization` — kapselt und verwaltet die drei nativen Vulkan-Synchronisationsprimitive (`VkSemaphore imageAvailableSemaphore`, `VkSemaphore renderFinishedSemaphore`, `VkFence inFlightFence`) für den Single-Frame-Rendering-Loop; implementiert `IDisposable` mit expliziter Zerstörungsreihenfolge in umgekehrter Erstellungsfolge
+ `ImageAvailableSemaphore` — `VkSemaphore`-Property; signalisiert der Rendering-Queue, dass ein Swapchain-Image zur Bearbeitung bereitsteht
+ `RenderFinishedSemaphore` — `VkSemaphore`-Property; signalisiert der Presentation-Engine, dass alle GPU-Rendering-Befehle abgeschlossen sind
+ `InFlightFence` — `VkFence`-Property; blockiert die CPU bis zur GPU-Fertigstellung des vorangegangenen Frames; wird mit `FenceCreateFlags.SignaledBit` erstellt
+ `WaitForFrameFence()` — ruft `vkWaitForFences` mit `timeout: ulong.MaxValue` auf; blockiert die CPU unbegrenzt bis zur GPU-Signalisierung
+ `ResetFrameFence()` — ruft `vkResetFences` auf und versetzt `inFlightFence` zurück in den unsignalisierten Zustand vor der nächsten Queue-Submission
+ `CreateImageAvailableSemaphore()` — private Hilfsmethode; erstellt den `imageAvailableSemaphore` via `vkCreateSemaphore`, validiert das Vulkan-Ergebnis und wirft `InvalidOperationException` bei Fehler
+ `CreateRenderFinishedSemaphore()` — private Hilfsmethode; erstellt den `renderFinishedSemaphore` via `vkCreateSemaphore`, validiert das Vulkan-Ergebnis und wirft `InvalidOperationException` bei Fehler
+ `CreateInFlightFence()` — private Hilfsmethode; erstellt den `inFlightFence` via `vkCreateFence` mit `FenceCreateFlags.SignaledBit`, validiert das Vulkan-Ergebnis und wirft `InvalidOperationException` bei Fehler

---

## 0.10.8.0 EDev 🔄 | 'Vulkan Frame Orchestration — Acquire → Record → Submit → Present' - 31.06.2026

Der `VulkanRenderer` implementiert den vollständigen Vulkan-Frame-Loop als reines Orchestrierungssystem ohne eigene Ressourcenverantwortung.
Alle nativen Vulkan-Handles (Swapchain, RenderPass, Framebuffer, CommandBuffer, Synchronisierungsprimitive) werden per Constructor Injection eingebunden und verbleiben im Besitz ihrer jeweiligen dedizierten Klassen.
Der `VulkanSwapchainManager` wurde um die öffentlichen Properties `RenderPass` und `FrameBuffer` erweitert, um dem Renderer lesenden Zugriff auf die aktiven swapchain-abhängigen Ressourcen zu ermöglichen, ohne deren Ownership zu übertragen.
Die Fence-Reset-Reihenfolge (nach erfolgreicher Akquisition, vor Submission) ist architekturell erzwungen und verhindert Race Conditions beim ersten Frame.

> **⚠️ Für nächste Schritte**
> - `RendererManager` in `TKingEngine.Module` implementieren — API-agnostisch (Vulkan / OpenGL), kapselt den aktiven Renderer hinter einem gemeinsamen Interface
> - `IRenderer`-Interface in `TKingEngine.Abstractions` definieren, das `RenderFrame()` als Vertrag vorschreibt
> - `TKingEngine.Root` verkabelt den `RendererManager` mit dem Engine-Lifecycle und injiziert den konkreten Renderer (z. B. `VulkanRenderer`) zur Laufzeit


### TKingEngine.Infrastructure

Plattform- und API-spezifische Implementierungen. Diese Ebene kapselt alle Vulkan-nativen Operationen und stellt dem Rest der Engine ausschließlich typisierte Wrapper-Objekte zur Verfügung.

#### Hinzugefügt:
+ `VulkanRenderer` — Orchestriert den vollständigen Vulkan-Frame-Loop (`Acquire → Record → Submit → Present`) als `sealed` Klasse ohne eigene Ressourcenverantwortung. Besitzt keine Vulkan-Handles, koordiniert ausschließlich die Aufrufreihenfolge der injizierten Subsysteme.
+ `VulkanRenderer.RenderFrame()` — Öffentliche Frame-Methode mit zehn definierten Schritten: Swapchain-Guard via `EnsureSwapchain()`, CPU–GPU-Fence-Wait, Image-Akquisition via `vkAcquireNextImageKHR`, Fence-Reset, CommandBuffer-Reset, Recording-Begin, RenderPass-Aufzeichnung (nur Clear), Recording-End, `vkQueueSubmit` mit vollständiger Semaphore-Verkabelung, `vkQueuePresentKHR` mit Ergebnisbehandlung.
+ `VulkanRenderer.FenceTimeoutInfinite` / `ImageAcquireTimeoutInfinite` — Benannte Konstanten für `ulong.MaxValue`-Timeouts, eliminieren Magic Numbers in der Frame-Hot-Path.

#### Verändert:
~ `VulkanSwapchainManager` — Erhält zwei neue öffentliche read-only Properties `RenderPass` und `FrameBuffer`, die die bisher privaten Felder `renderPass` und `frameBuffer` nach außen exponieren. Ownership und Lebenszyklusverantwortung verbleiben vollständig beim Manager.