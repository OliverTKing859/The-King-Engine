# Kings Engine — Master Task List

> Prioritäten: 🔴 Sofort (Bugs/Crashes/Leaks) · 🟡 Bald (Stabilität/Korrektheit) · 🟢 Später (Features/Erweiterungen)

---

## 🔴 SOFORT — Blocking Bugs & Leaks

### Block
- [ ] `BlockVisualRegistry.Register()` — `Override` statt Skip implementieren (`Interface-Bruch`)
- [ ] `BlockVisual` — `Private` Felder auf `readonly` setzen
- [ ] `BlockRegistry` — Doppelte `Air-Registrierung` absichern (`ID-0-Guard`)
- [ ] `BlockRenderType.Liquid` und `TransparentCutout` in `CullFace-Logik` berücksichtigen

### Camera
- [X] **VP-Matrix Reihenfolge prüfen** — `proj * view` vs. `view * proj` (Fundament für Chunks)
- [X] **`newChunk`-Berechnung**: `(float)` Cast entfernen, `Math.Floor(double)` nutzen
- [X] `Logger.Info` in `ApplyRotation()` entfernen / hinter `#if DEBUG`
- [X] `SetRotation()` — `Transform.UpdateRotation()` am Ende ergänzen
- [X] **`ApplyLookInput` Smoothing-Bug** — Rückgabe auf `SmoothedLookDelta` umstellen
- [X] Hardcodiertes `0.016f` durch echtes `dt` ersetzen
- [ ] Singleton-Konstruktor auf `private` setzen (Planänderung, aufbau eines DI und Systems mit Mini Service Locator)

### Chunk
- [ ] Neighbor-Chunk-Unterstützung in BuildFace – Seam-Bug beheben
- [ ] Thread-Safety klären – entweder lokale Buffer oder explizites Lock
- [ ] bool _ Parameter aus BuildFace entfernen
- [ ] Debug-Bounds-Check in Chunk.GetBlock / SetBlock hinzufügen

### GameLoop
- [X] Shader-Referenz in `OnLoad()` cachen — String-Lookup aus `OnRender()` entfernen
- [X] Early-Return in `OnRender()` bei `null`-Shader oder `null`-Mesh

### KingsEngine
- [X] `try/finally` um `windowManager.Run()` — Dispose-Garantie bei Crashes
- [X] Top-Level `catch` mit `Logger.Error` für Fatal-Crashes

### Input
- [X] **`skipNextDelta` in `OnMouseMove` auswerten** (Delta-Spike nach Cursor-Moduswechsel)
- [X] **Tippfehler `NumpadSubstract` → `NumpadSubtract`**
- [X] `DoublePress` implementieren oder mit `NotSupportedException` kennzeichnen
- [X] `LongPressThreshold` aus `KeyBinding` + `InputAnalyzer` in `InputConstants` zusammenführen
- [X] `LINQ-Allokation` in `EndFrame()` durch reusable `List<KeyCode>` ersetzen

### Mesh
- [X] `SetData()` in `OpenGLVertexBuffer`: Guard gegen doppelten Aufruf (GPU-Leak)
- [X] `UpdateData()`: Null-Handle-Guard
- [X] `Dispose()` in `MeshManager`: `instance = null` + `meshFactory = null`
- [X] `isDisposed`-Check in `CreateMesh()`, `GetMesh()` etc.

### Renderer
- [X] `DebugOutput` hinter `#if DEBUG` Guard
- [X] `BeginFrame()`/`EndFrame()` mit `IsInitialized`-Check absichern
- [X] `Dispose()` setzt `instance = null`
- [X] `OnWindowResize` auf `private` setzen

### Shader
- [X] Falsche Exception-Message beim Fragment-Shader-Fehler korrigieren
- [X] `instance = null` in `Dispose()` setzen

### Texture
- [X] **State-Bug in `BindTexture()` fixen** — `boundAtlas`/`boundTexture` sind vertauscht
- [X] **Atlas Row-Wrap-Bug** — `currentY *= textureSize` → `currentY += textureSize`
- [X] `ThrowIfDisposed()` in alle Public-Methoden
- [X] `Directory.Exists`-Guard in `BuildAtlasFromFolder()`

### Time
- [X] `SimulationTimeScale` und `WorldTimeScale` mit `Math.Clamp(0, 10)` absichern
- [X] `maxTicksPerFrame` als `private const int` herausziehen

### Window
- [X] `GlContext?.Dispose()` in `Dispose()` ergänzen (GPU-Leak)
- [X] `instance = null` nach `Dispose()` im Lock setzen
- [X] `ObjectDisposedException`-Guard in `Run()`, `Close()`, `CenterWindow()`

### World
- [X] **Tippfehler `UpdatePrivority` → `UpdatePriority`**
- [X] ~~`long` → `int` in `ChunkCoord.X/Y/Z`~~

---

---

## 🟡 BALD — Stabilität & Korrektheit

### Assets
- [X] Mod-Priorität umkehren — Modded zuerst suchen, Base als Fallback
- [X] `PathCache` auf `ConcurrentDictionary` umstellen
- [X] Ungenutzte `using`-Direktiven entfernen

### Block
- [ ] `Custom CollisionShape` — Datenstruktur planen (`AABB`, `ConvexHull`?)
- [ ] Verbindung zwischen `BlockPalette` und `BlockRegistry` klären (wer ist Source of Truth für Air@ID0?)
- [ ] `LocalizationKey` als `computed property` refactorn (optional, cleaner)
- [ ] `Initialization-Guard` für `Registries` (verhindert Late-Registrations)

### Camera
- [ ] `LengthSquared` statt `Length` für Threshold-Check (Origin-Shift)
- [ ] `DragCoefficient` implementieren: `Velocity *= (1f - DragCoefficient * dt)`
- [ ] `FieldOfView` in `CameraProjection` entfernen / mit `BaseFov` konsolidieren
- [ ] Velocity bei `SetMotionMode()` erhalten (Übergang ohne Sprung)
- [ ] `TeleportTo` vs. `Initialize` in `WorldBinding` trennen (`Reset()`/`MoveTo()`)
- [ ] Toten Code in `UpdateRotation()` entfernen (`cosPitch`, `sinYaw` etc.)
- [ ] Alle Motion-Presets auf vollständige Initialisierung prüfen
- [ ] `chunkWorldSize` nutzen oder entfernen
- [ ] `Velocity` bei Mode-Switch erhalten

### Chunk
- [ ] `IsEmpty()-Methode` in `Chunk` für Early-Exit beim Meshing
- [ ] `Dirty-Flag` oder Event in `Chunk.SetBlock` für `Re-Mesh-Trigger`
- [ ] `Pre-allozierte` `Buffer` statt `List<float>` für weniger `GC-Druck`
- [ ] `Magic Numbers` (0, 1, -1, 2) durch Konstanten ersetzen

### Engine
- [ ] `WindowSettings` aus einer `Config-Datei` laden
- [ ] `Engine-Version` / `Build-Timestamp` im `Startup-Log` ergänzen

### GameLoop
- [ ] Magic-Strings `"basic"`, `"dirt"`, `"blocks"` in `AssetKeys`-Klasse auslagern

### Input
- [ ] `OnButtonDown/Up` auf explizites if (state is null) return umstellen
- [ ] `isDisposed`-Check in `BeginFrame()`/`EndFrame()` ergänzen
- [ ] `AddMouseBinding()` Shortcut auf `InputAction` hinzufügen (Fluent API unvollständig)
- [X] `LongPress` für `MouseButtonBinding` + `GamepadButtonBinding` nachziehen
- [ ] `CursorMode.Confined` korrekt implementieren oder mit `NotSupportedException` kennzeichnen
- [ ] `IsEnabled`-Property ins `IInputDevice`-Interface aufnehmen

### Mesh
- [ ] `Draw()` vs. manuelles `Bind()`: Inkonsistenz klären und dokumentieren
- [ ] Logger-Calls in `SetupVertexAttributes()` auf Debug-Level
- [X] `CreateQuad()`/`CreateCube()`: Guard für bereits initialisierte Meshes

### Renderer
- [ ] Factory Pattern für `IRenderContext`-Erzeugung einbauen
- [ ] OpenGL Debug Callback (`DebugMessageCallback`) registrieren
- [ ] `EndFrame`/`SwapBuffers`-Verantwortung klar dokumentieren

### Shader
- [X] `shaderCache` → `ConcurrentDictionary` für Thread-Safety
- [X] `File.Exists()`-Guard in `LoadFromFiles()`

### Texture
- [X] Bind-Guard um `(name, unit)`-Tupel erweitern
- [X] `BuildBlockAtlas()` auf `AssetLoader` umstellen
- [X] `singleton` nach `Dispose()` auf `null` zurücksetzen
- [ ] `static` `readonly` statt `static` für `Presets`
- [ ] `Division-by-Zero` `Guard` in `AtlasRegion.Create`
- [ ] `GetRegion()` Fehlerverhalten im `Interface` dokumentieren
- [ ] `Enum-Duplizierung` auflösen
- [ ] `FlipVertically` aus `Settings` herauslösen
- [ ] `IsValid` auf `AtlasRegion`
- [ ] `Build()` Rückgabewert oder `Exception-Strategie` festlegen
- [ ] `Thread-Safety` dokumentieren oder `ConcurrentDictionary` einführen

### Time
- [ ] Singleton `Reset()`-Methode für Tests/Reloads
- [ ] `IsWorldPaused` vs. Simulation-Pause explizit dokumentieren oder trennen

### Window
- [ ] `WindowSettings.Validate()` implementieren und in `Initialize()` aufrufen
- [X] Events in `Dispose()` auf `null` setzen

### World
- [ ] Distanz-Schwellen in `UpdatePriority()` dynamisch / konfigurierbar machen
- [ ] `TickRate` im `WorldScheduler` tatsächlich auswerten
- [ ] `WorldRelevanceFilter.GetChunkAABB()` — `localPos` vs. absolute Koordinaten prüfen
- [ ] `RequestChunkMesh()` auf `public`/`internal` setzen und Load→Mesh-Übergang anschließen

---

---

## 🟢 SPÄTER — Features & Erweiterungen

### Assets
- [ ] Async Preloading (`PreloadAllAsync()`) einführen
- [ ] Rückgabe auf `TryGet`-Pattern umstellen
- [ ] Asset-Validierung (Existenz, Dateiformat)

### Block
- [ ] `Save/Load-System` an `BlockPalette.Serialize()` anschließen
- [ ] `BlockRenderType.Custom` — `Mod-Hook-Interface` definieren
- [ ] `Thread-Safety` für `Registry-Reads` im Gameplay (`ReadOnlyDictionary` nach Init?)

### Chunk
- [ ] RLE-Kompression für Chunk-Speicherung (Speicher sparen)
- [ ] LOD-System vorbereiten (separate Architektur)
- [ ] Chunk-Serialisierung / -Deserialisierung

### Camera
- [ ] **Frustum Culling in `IsChunkVisible()` aktivieren** (nach Chunk-Implementierung)
- [ ] `OriginShifted` / `ChunkChanged` Events an Chunk-System anbinden
- [ ] `Projektionsmatrix` cachen (`Dirty-Flag`)
- [ ] `Roll`-Rückführungslogik implementieren
- [ ] `FOV`-Interpolation für `Sprint` / `Zoom`
- [ ] `Spectator-Mode` Collision-Bypass
- [ ] `UpdateFromInput()` von `InputManager.Instance` entkoppeln
- [ ] `Chunk-Koordinaten-System` an `LocalPosition` anbinden
- [ ] `UpdateFromInput` von `InputManager.Instance` entkoppeln
- [ ] `Spectator-Mode` eigene Logik
- [ ] `Cinematic` `Keyframe-System`
- [ ] `OriginShifted` / `ChunkChanged` Events an `Chunk-System` anbinden
- [ ] `Auto-Invalidierung` Rotation-Cache (Property-Setter)

### GameLoop
- [ ] `rawDeltaTime` in `OnRender()` für Interpolations-Alpha vorbereiten
- [ ] UI-Einhängepunkt in `OnUpdate()`/`OnRender()` als Stub anlegen
- [ ] `Thread-Safety-Konzept` dokumentieren, bevor `Background-Loading` kommt

### Input
- [ ] `Hotplug-Erkennung` für `Gamepad` (connect/disconnect events)
- [ ] `Singleton-Reset` für Tests
- [ ] `GetScrollDelta()`, `IsKeyReleased()`, `IsMouseButtonPressed/Released` direkt auf `InputManager` exponieren
- [ ] `GetLookVector()` `Dead-Zone-Check` für `Mouse-Delta` ergänzen
- [ ] `BeginFrame-Kopie` auf `UnionWith` umstellen (Lesbarkeit)
- [ ] `DoublePress-Timer-System` designen (braucht State pro Binding)
- [ ] `Keybinding-Rebinding` `UI` auf Basis der vorhandenen Serialisierung aufbauen
- [ ] `Multi-Gamepad-Support` überdenken (jetzt [0] hardcoded)
- [ ] `Thread-Safety` vorbereiten wenn `Input-Thread` geplant ist
- [ ] `Haptic/Rumble-API` für `GamepadDevice`

### KingsEngine
- [ ] `WindowSettings` aus Config-Datei laden (JSON/YAML)
- [ ] Engine-Version / Build-Timestamp im Startup-Log

### Mesh
- [X] `RemoveMesh(string name)` implementieren
- [X] Vertex-Structs statt roher `float[]` einführen
- [ ] Face-spezifische UV-Unterstützung im Cube vorbereiten
- [ ] `BufferUsageARB` als Parameter in `SetData()` exponieren
- [ ] `InvalidOperationException` statt bloßer `Warnung` bei doppeltem `Create()`
- [ ] `Thread-Safety-Konzept` dokumentieren (auch wenn nicht implementiert)
- [ ] `VertexLayout` auf `Immutabilität` prüfen / als sealed class markieren
- [ ] `Thread-Safety` dokumentieren oder mit `ConcurrentDictionary` absichern

### Renderer
- [ ] `Multi-Viewport` Support (`SetViewport` ist bereits parametrisiert)
- [ ] `Render-Stats` / `Profiling-Hooks`
- [ ] `IRenderState` für `Render-Konfiguration` (ClearColor, DepthTest, etc.) auslagern

### Shader
- [ ] `Reload(name)` / Hot-Reload Mechanismus
- [ ] `bool`-Uniform-Overload im Interface ergänzen
- [ ] `Vulkan/DirectX` `Factory` implementieren wenn nötig

### Texture
- [ ] `UnloadTexture(string name)` implementieren
- [ ] `Dateiname-Kollisions-Handling` im `Atlas-Builder`
- [ ] `Async-Loading` für `Texturen` (`Hintergrund-Thread` für Decode)

### Time
- [ ] Thread-safe Setter für `TimeScale` + `Pause` wenn Multithreading eingeführt wird
- [ ] Time-Events / Callbacks bei WorldTime-Schwellen (Sonnenaufgang, Mitternacht)
- [ ] Slow-Motion-Verhalten bei maxTicksPerFrame-Grenze dokumentieren

### Window
- [X] `DebugContext` mit `#if DEBUG` automatisieren
- [ ] Fullscreen-Toggle zur Laufzeit vorbereiten
- [ ] Frame-Cap-Option in WindowSettings ergänzen

### World
- [ ] WorldGen + Disk-Load in `ProcessChunkLoad()` implementieren
- [ ] Mesh-Generierung in `ProcessChunkMesh()` implementieren
- [ ] `WorldRelevanceFilter` in GameLoop integrieren
- [ ] Asynchrone Chunk-Verarbeitung (Worker-Threads)
- [ ] `IsGenerated`-Flag in `ChunkMetadata`
- [ ] `NeedsRemesh`-State im `ChunkState`-Enum
- [ ] `LastTaskTimings` Bug fixen — speichert Budget statt tatsächlich verbrauchter Zeit
- [ ] `ChunkJob-Pooling` gegen `GC-Druck`
- [ ] `IsGenerated-Flag` in `ChunkMetadata`
- [ ] Expliziter `NeedsRemesh-State` im `ChunkState-Enum`

---

## Schnellübersicht — Kritische Bugs auf einen Blick

| Bug | System | Impact |
|-----|--------|--------|
| `newChunk` float-Cast | CameraWorldBinding | Präzisionsfehler bei Origin-Shift |
| `RequestChunkMesh()` private | WorldScheduler | Load→Mesh nie getriggert |