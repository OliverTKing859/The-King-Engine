Ja, genau. **Nicht ein riesiger Master-Prompt**, sondern eine kontrollierte Rekonstruktion in Phasen. Und die Phasen sollten so geschnitten sein, dass OpenCode nach jeder Phase einen **klaren, überprüfbaren Architekturzustand** hinterlässt.

Ich würde das Window-System ungefähr so aufteilen:

## 🪟 Window System Reconstruction

### Phase 1 — Architecture Audit & Inventory

**Ziel:** Bestehendes Window-System vollständig erfassen, ohne es umzubauen.

- alle Window-relevanten Projekte/Klassen analysieren
    
- Abhängigkeiten zwischen API, Modules, Internal und Infrastructure feststellen
    
- falsche Verantwortlichkeiten markieren
    
- versteckte Graphics-Abhängigkeiten identifizieren
    
- Resolver-/Registry-Verkopplungen dokumentieren
    
- bestehende Tests den jeweiligen Verantwortlichkeiten zuordnen
    
- Zielarchitektur gegen Ist-Architektur stellen
    

**Noch keine Implementierungsänderungen.**

---

### Phase 2 — Public Window API Reconstruction

**Ziel:** `TKE.API.Module.Window` auf die tatsächliche Game-API reduzieren.

- `IWindow` neu definieren
    
- `WindowMode` behalten
    
- `WindowState` aus Public API entfernen
    
- Lifecycle-/Render-/Resize-Events entfernen
    
- interne Runtime-Daten entfernen
    
- `WindowId` architektonisch sauber einordnen
    
- `WindowConfig` sauber definieren
    
- Public API von Infrastructure vollständig entkoppeln
    

Danach steht fest:

> **Was darf ein Game überhaupt vom Window-System sehen?**

---

### Phase 3 — Internal Window Boundary

**Ziel:** Die interne Brücke zwischen Public API, Window-Modul und Infrastructure sauber herstellen.

- `TKE.Internal.Window` bereinigen
    
- internes `WindowConfig` als Bridge sauber definieren
    
- interne Contracts bestimmen
    
- `IWindowBackend` / benötigte Backend-Interfaces prüfen
    
- `IWindowContext` entfernen oder sinnvoll rekonstruieren
    
- keine Graphics-Abhängigkeiten zulassen
    
- keine Resolver-Leaks in Window-Klassen
    

---

### Phase 4 — Window Module Reconstruction

**Ziel:** Die eigentliche Window-Engine in `TKE.Modules.Window` aufbauen.

- `WindowModule`
    
- `WindowFacade`
    
- `WindowManager`
    
- `WindowRegistry`
    
- interne Runtime-State-Strukturen
    
- `WindowState`
    
- `WindowBaseline`
    

Verantwortlichkeiten sauber trennen.

Insbesondere:

> **Window Module verarbeitet Engine-Daten. Es ist nicht für native Plattformdetails zuständig.**

---

### Phase 5 — Window Mode Architecture

**Ziel:** Window Modes vollständig aus dem Wrapper herauslösen.

- `WindowModeRegistry`
    
- `WindowModeSpecification`
    
- Mode-spezifische Specs
    
- Windowed
    
- Borderless Windowed
    
- Borderless Fullscreen
    
- Exclusive Fullscreen
    
- Erweiterbarkeit für zukünftige Modes
    

`SilkNetWindowDevice` soll danach **keine WindowMode-Semantik mehr besitzen**.

---

### Phase 6 — Window Transition System

**Ziel:** Das von uns definierte zentrale Transition-Modell implementieren.

```text
Current State
      ↓
Create Transition
      ↓
Reset Current Mode
      ↓
Baseline
      ↓
Apply Target Mode
      ↓
New Window State
      ↓
Notify Graphics
      ↓
Swapchain Recreate
```

Hier entstehen insbesondere:

- `WindowTransition`
    
- Transition-Orchestrierung
    
- Reset
    
- Baseline/Restore-State
    
- Apply Target Mode
    
- Commit New State
    

**Noch keine unnötige Optimierung. Erst korrekt und deterministisch.**

---

### Phase 7 — Infrastructure Window Reconstruction

**Ziel:** Infrastructure auf ihre tatsächliche Aufgabe reduzieren.

- Window-Plattformoperationen
    
- native Handles
    
- Bounds
    
- Styles
    
- Monitorinformationen
    
- Display-Mode-Operationen
    
- native Window-Funktionen
    

Dabei:

```text
TKE.Modules.Window
        ↓
TKE.Internal.Window
        ↓
TKE.Infrastructure.Window
```

und niemals umgekehrt.

---

### Phase 8 — OS Platform Separation

**Ziel:** Windows/Linux/macOS korrekt von Silk.NET trennen.

Strukturell sinngemäß:

```text
TKE.Infrastructure.Window
├── API
│   └── OS
│       ├── Windows
│       ├── Linux
│       └── macOS
│
└── SilkNet
```

Silk.NET ist Provider/Wrapper.

OS ist Plattform.

TKE Window Modes bleiben Engine-Code.

---

### Phase 9 — Silk.NET Window Backend Cleanup

**Ziel:** `SilkNetWindowDevice`, `SilkNetWindowContext`, Backend etc. auf ihre echte technische Rolle reduzieren.

Insbesondere entfernen:

- Graphics-Abhängigkeiten
    
- Graphics Settings
    
- WindowMode-Logik
    
- Settings-Logik
    
- Resolver-Logik
    
- Window-Transition-Logik
    

Nur tatsächlich benötigte technische Funktionen bleiben.

---

### Phase 10 — Window ↔ Graphics Boundary

**Ziel:** die Grenze zwischen Window und Graphics endgültig sauber ziehen.

Insbesondere:

```text
ClientExtent
    → Window

FramebufferExtent
    → Graphics

Window Mode
    → Window

Swapchain
    → Graphics
```

Der Modewechsel meldet lediglich:

> Window-Surface/Extent hat sich geändert.

Graphics entscheidet selbst über die Swapchain-Recreation.

---

### Phase 11 — Configuration & Settings Integration

**Ziel:** erst jetzt Configuration/Settings wieder anbinden.

- `WindowConfig`
    
- Runtime Settings
    
- Reload
    
- Live Saving
    
- Settings → Window Runtime Change
    
- keine `IWindowSettingsApplier`-Workarounds
    
- keine Configuration-Logik im Window Module
    

Damit wird dein derzeit kaputtes:

```text
ReloadSettings()
ApplyRuntimeSettings()
```

erst **nach der Architekturkorrektur** wieder aufgebaut.

---

### Phase 12 — Startup Window

**Ziel:** das optionale Engine-Startup-/Splash-Window sauber integrieren.

```text
Engine Start
    ↓
Startup Window
    ↓
Engine Initialization
    ↓
Game Window
    ↓
Startup Window Close
```

Dabei wird auch endgültig geklärt, wie:

```text
WindowId
WindowRegistry
Game Window
Startup Window
```

zusammenspielen.

---

### Phase 13 — Test Reconstruction

**Ziel:** die alten Tests nicht künstlich an die neue Architektur anpassen.

Stattdessen:

**Alte, architektonisch obsolete Tests entfernen.**

Danach gezielte Tests für die tatsächlichen Invarianten:

```text
Windowed → Fullscreen
Fullscreen → Windowed
Fullscreen → Borderless
Borderless → Windowed
Windowed → Borderless
```

und insbesondere:

```text
Reset
Baseline
Apply
Commit
```

sowie Boundary-/Abhängigkeitstests.

---

### Phase 14 — Real Runtime Validation

**Ziel:** echtes Verhalten testen.

Nicht nur Unit Tests, sondern tatsächlich:

```text
Windowed
→ Fullscreen
→ Windowed
→ Borderless
→ Windowed
→ Fullscreen
```

mit Beobachtung von:

- Desktop bleibt unverändert, wenn er soll
    
- Window Bounds
    
- Monitor
    
- Refresh Rate
    
- Display Mode
    
- Resize
    
- Focus
    
- Minimize
    
- Swapchain Recreation
    
- Engine läuft währenddessen weiter
    

---

### Phase 15 — Final Architecture Cleanup

**Ziel:** nach funktionierendem System den letzten Slop entfernen.

- tote Klassen
    
- tote Interfaces
    
- alte Compatibility-Schichten
    
- unnötige Wrapper
    
- nicht mehr benötigte Tests
    
- Legacy-Namen
    
- doppelte State-Repräsentationen
    
- Dokumentation/XML-Dokumentation aktualisieren
    

**Erst hier gilt das Window-System als fertig.**

---

### Die Reihenfolge ist absichtlich so

Wir reparieren **nicht zuerst Fullscreen**.

Wir gehen:

```text
Architektur
   ↓
Public API
   ↓
Internal Boundary
   ↓
Window Module
   ↓
Modes
   ↓
Transitions
   ↓
Infrastructure
   ↓
OS
   ↓
Silk.NET
   ↓
Graphics Boundary
   ↓
Settings
   ↓
Startup Window
   ↓
Tests
   ↓
Runtime Validation
   ↓
Cleanup
```

Damit kann OpenCode nicht mehr bei Phase 3 anfangen, irgendeinen `IWindowSettingsApplier` zu erfinden, weil es „den aktuellen Code irgendwie zum Laufen bringen muss“. 😄

**Das wäre für mich der richtige Fahrplan.** Du kannst mir jetzt einfach z. B. **„Phase 1“** geben, und ich schreibe dir dafür den konkreten OpenCode-Prompt — jeweils nur für diese eine Phase.

# Kontext

Also ich erkläre dir das mal wie mein Windows jetzt funktioniert und es ist scheiße. Erstens SilkNetWindowConfig. Kein Wrapper hat Configs. Es gibt zwar Settings aber keine Config. Config war ursprünglich alles auf EngineConfig, Und das ist jetzt aber die reine Toml Datei. WindowBackendConfig ist auch komplett falsch, dass kann weg, das ist reines slop. SilkNetWindowDevice hat direkte abhängigkeiten zu TKE.Graphics.API.SilkNet.OpenGL/D3D12/Vulkan.Settings. Es hat direkte abhängigkeiten zur TKE.Grahpics das ist versteckte abhänigkeit, dass ist Katastrophe. Der WindowState: "namespace TKingEngine.API.Module.Window { /// <summary>Lifecycle state of one window instance.</summary> public enum WindowState { Created, Configured, Ready, Active, Suspended, Closing, Closed, Disposed } } ". Das ist kein Public CODE, den ich in einem Game brauche, da ist aber deine Meinung gefragt. Was ist das? "using TKingEngine.API.Module.Window; using TKingEngine.Internal.Window.Context.Handle; using TKingEngine.Mathematics.Albredo.Vector2; namespace TKingEngine.Internal.Window.Platform { /// <summary>Backend-neutral operations required to apply a window presentation mode.</summary> internal interface IWindowPlatform { /// <summary>Captures the state that must be restored when leaving a windowed mode.</summary> WindowedWindowState CaptureWindowedState(); /// <summary>Gets the existing platform-neutral native handle for this window.</summary> INativeWindowHandle GetNativeHandle(); /// <summary>Applies a presentation mode without exposing native APIs to the window device.</summary> void ApplyMode( WindowMode mode, WindowedWindowState windowedState, bool resizable); /// <summary>Reapplies current monitor bounds when this window's borderless monitor or geometry changed.</summary> /// <returns><see langword="true"/> when a native bounds update was requested.</returns> bool RefreshBorderlessBounds(); /// <summary>Centers this window on its currently associated monitor.</summary> bool TryCenter(); } /// <summary>Runtime windowed geometry retained across non-windowed mode transitions.</summary> internal sealed record WindowedWindowState( Vec2I<int> Position, Vec2I<int> Size); /// <summary>Per-window identity data for the monitor currently used by BorderlessFullscreen.</summary> internal sealed record WindowPlatformMonitor( Vec2I<int> BoundsOrigin, Vec2I<int> BoundsSize); } ". Das hat für mich wenig mit IWindowPlattform zu tun. WindowedWindowState ist eine absolute Katastrophe. WindowState ist SourceCode in den TKE.Modules.Window, dass hat nix in einem Wrapper Code zu tun. WIE GESAGT, die regel der TKE.Infrastructure holt sich die Daten, TKE.Modules.Window verarbeitet die ENGINE daten und nicht im Wrapper oder ist abhängig davon. WindowID ist gut da es wegen mehrere Fenster erstellung aber was hat es unter TKE.API zu tun? Auch hier deine Meinung gefragt. Warum habe ich ClientExtend und FrameBufferExtend zusammen? Der FBE ist für den Swapchain aber macht der Client? Warum ist der SILKNETWINDOWDEVICE. warum hat es den gesamten CODE für den WindowMode? WindowModeRegistry gehört in TKE.Modules. Und der Enum WindowMode, passt unter TKE.API, das ist richtig, man braucht es quasi im GameCode. Was ist window.Focuschanged? Ich habe zu viele unnötige TESTS, dass muss definitiv auch reduziert werden, weil es nicht das ist was auch die Architektur unterstützt. Die würde ich sogar alle raus löschen, aber nicht die Schicht ansich imk SilkNetWindowBackend gibt es zwei mal IWindowContext, das macht keinen sinn. SIlkNetWindowContext hat garkeine Funktion. Sie braucht Funktionen, siehe InputBackend als referenz. SilkNEtWindowPlattform hat den Source Code für die WindowModes, warum? Denn WindowPlattform muss es unter TKE.Modules.Window geben und TKE.Infrastruktur soll nur die Daten von SilkNet entziehen, die ich brauche für mein Engine Source Code und damit man am ende im Game Code Kontrollieren kann welchen modus man an hat im Game oder in den Settings. Der ExclusiveFullscreen muss unter TKE.Modules.Window aufgebaut werden von der Engine selbst, hauptsache die Daten von Wrapper und dem jeweiligen OS selbst kommt aus TKE.Wrapper. Linux, Window, MacOS gehören nicht unter SilkNet sondern sind eine eigene API. Das heißt sie sind gleich unter SilkNEt auf einer ebene, und nicht in SilkNet SourceCode mit drinne, Das ist reine versteckte abhängigkeit. WindowPlattform soll nur die Funktionen der einzelnen WindowModes beinhalten und zwischen dem wechseln der Modes soll es eine Standard, dass was wir besprochen hatten "Current State │ ▼ Create Transition │ ▼ Reset Current Mode │ ▼ Baseline │ ▼ Apply Target Mode │ ▼ New Window State │ ▼ Notify Graphics │ ▼ Swapchain Recreate ". Denn dauert es zwar den Window Mode umzustellen ist aber eine professionelle Lösung als es direkt umzustellen. WindowMode sollte erweiterbar sein, falls man noch andere Specs einfügen möchte oder es neuen stuff gibt. Und wie gesagt, Linux, MacOS und Window sollen zwar die Daten geben von TKE.Infrastructure, rüber zu TKE.Modules in deren Klassen vermitteln aber als Interface brücke mit TKE.Internal. Und Window/Linux/MacOS sind quasi auch Wrapper die unter TKE.Infrastrukture.Window.API.OS.Plattform liegen, nicht unter TKE.Infrastrukture.Window.Backend.Plattform. Das ist inkonsistent und hat nix mit dem Backend oder dem Resolver und sowas zu tun. Das war jetzt nur TKE.Infrastrukture. TKE.Internal hat wie gesagt Configs Und das ist falsch WindowConfig bleibt JA, ABER WINDOWBACKENDCONFIG RAUS, dass ist komplett FALSCH. WIndowConfig beinhaltet für das jeweilige Game diese Specs Width, Height, WindowMode. Der Title sollte Hardcoded im Game stehen, weil keiner sollte ja den Name des Programmes ändern. Und Resizable ist etwas anderes noch. Es ist so Würde ich das Game starten sollte ja die Engine starten und während die Engine startet, lädt es plopt ein kleines Window auf was keine Border hat und nicht resizable ist, wie so ein kleines Werbeplakat, während das Game lädt, ähnlich wie bei Fortnite oder Sea of thieves, kann man machen aber sollte meine Engine wenigstens implementiert haben. Und dann startet das eigentliche Window mit dem Game. Und da ist es jetzt schwer wo gehört Resizable hin als einstellung? Hardcoded im Game oder als Public API im game? Config oder Settings hat es nichts zu tun wie WindowID. Da auch wieder deine Meinung. IWindowSettingsApplier. Ist falsch und inkonsistent. Jetzt TKE.API: Was sollte IWIndow haben? eigentlich alles was das Game braucht. In dem fall ist IWindow alles was es zusammenfügt also sollte IWindow : WindowMode aussehen. WindowID weiß ich nicht normalerweise war der Plan das jedes Game ein Window erhält, falls man mehrere Fenster die Engine kann, aber jedes Game pro Window erhält. Aber diese sache mit dem Start up Idee ich hatte kippt dieser Plan ein wenig. WindowState, raus. Das hier: "using TKingEngine.Mathematics.Albredo.Vector2; namespace TKingEngine.API.Module.Window { /// <summary> /// 🤝 Defines the fundamental window contract for window metrics, lifecycle control, /// and runtime lifecycle events. /// </summary> /// <remarks> /// <para> /// <see cref="IWindow"/> provides access to the current window state and exposes /// operations for controlling the window lifecycle. /// </para> /// <para> /// It also defines events for window initialization, update and render ticks, /// close requests, and window size changes. /// </para> /// </remarks> public interface IWindow { /// <summary>Gets the engine-owned identity of this window instance.</summary> WindowId Id { get; } /// <summary>Gets the client-area extent in pixels.</summary> Vec2I<int> ClientExtent { get; } /// <summary>Gets the framebuffer extent in pixels.</summary> Vec2I<int> FramebufferExtent { get; } // ════════════════════════════════════════════════════════════════════════════════ // PROPERTIES // ════════════════════════════════════════════════════════════════════════════════ /// <summary> /// 📦 Gets the current width and height of the window in pixels. /// </summary> Vec2I<int> Size { get; } /// <summary> /// 🚩 Gets a value indicating whether the window is currently open. /// </summary> bool IsOpen { get; } /// <summary>Gets whether the window currently owns input focus.</summary> bool IsFocused { get; } /// <summary>Gets whether the window currently has a zero-sized/minimized surface.</summary> bool IsMinimized { get; } /// <summary>Gets whether a resize has not yet been consumed by downstream systems.</summary> bool HasPendingResize { get; } WindowMode Mode { get; } /// <summary>Gets the explicit lifecycle state of this window.</summary> WindowState State { get; } // ════════════════════════════════════════════════════════════════════════════════ // LIFECYCLE // ════════════════════════════════════════════════════════════════════════════════ /// <summary> /// 🚀 Starts the window execution loop. /// </summary> /// <remarks> /// The execution loop typically blocks until the window is closed and is /// responsible for processing window events and dispatching update and render ticks. /// </remarks> void Run(); /// <summary> /// 🧹 Requests the window to initiate its shutdown sequence. /// </summary> void Close(); /// <summary> /// 🧭 Positions the window at the center of the primary display monitor. /// </summary> void Center(); void SetMode(WindowMode mode); // ════════════════════════════════════════════════════════════════════════════════ // EVENTS // ════════════════════════════════════════════════════════════════════════════════ /// <summary> /// 🟢 Raised once when the window has been created and its underlying context /// initialization is complete. /// </summary> event Action? Loaded; /// <summary> /// 🔄 Raised during each update tick with the elapsed delta time in seconds. /// </summary> event Action<double>? Updated; /// <summary> /// 🖥️ Raised during each render tick with the elapsed delta time in seconds. /// </summary> event Action<double>? Rendered; /// <summary> /// ⚠️ Raised when the native window receives a request to close. /// </summary> event Action? OnClose; /// <summary> /// 🪟 Raised when the window dimensions change, providing the updated pixel dimensions. /// </summary> event Action<Vec2I<int>>? OnResize; } } " Die Events brauche ich unter der Public API nicht. Lifecycle brauche ich auch nicht unter der Public API. die Window Mode Get: ist richtig, braucht ich eigentlich nicht die vererbung- WindowState raus. " /// <summary> /// 🚩 Gets a value indicating whether the window is currently open. /// </summary> bool IsOpen { get; } /// <summary>Gets whether the window currently owns input focus.</summary> bool IsFocused { get; } /// <summary>Gets whether the window currently has a zero-sized/minimized surface.</summary> bool IsMinimized { get; } /// <summary>Gets whether a resize has not yet been consumed by downstream systems.</summary> bool HasPendingResize { get; }"? Eigentlich brauche ich es auch nur Engine Intern, gerade falls man Dynamic FPS machen möchte, wenn mein Window minimiert ist, sollte die Engine es merken und die FPS runterstellen, dass game sollte diese Codes nicht haben. Das hier: " /// <summary>Gets the engine-owned identity of this window instance.</summary> WindowId Id { get; } /// <summary>Gets the client-area extent in pixels.</summary> Vec2I<int> ClientExtent { get; } /// <summary>Gets the framebuffer extent in pixels.</summary> Vec2I<int> FramebufferExtent { get; } ". Brauche ich quasi auch nicht, WindowID bin ich mir nur architektonisch nicht sicher. aber Extend ist Engine Code. die Size bin ich mir später bei Guis und UIs und Scenen und GuiScale nicht sicher ob es das Game braucht. Wahrscheinlich schon. IWindow ist mit TKE.Infrastructure abhängig, Architekturbruch. IWindow ist nur die Public API und gehört vererbt mit WIndowFacade, da WindowFacade die Schnittstelle für die Publich API ist. Nei TKE.Modules habe ich WindowContext, brauche ich nicht, versteh nicht warum es den gibt, kann weg. in TKE.Root WindowModule ihat WindowBackendConfig RAUS. Ist abhängig von GraphicsSettings und GraphicsConfig. Das Module soll nur zugriff auf IWindowbackendServices haben, es ist aber abhängig von IWindowBackendResolver, Architekturbruch. Nimmt direkt WindowRegistry. aber eigentlich soll es IWindowRegistry beinhalten und IWindowRegistry ist internal. Es fehlt InputFacade, IWIndow Window => Facade fehlt. KOMPLETT RAUS FALSCH ARCHITEKTURBRUCH: " /// <summary> /// ID used only by the current legacy bootstrap path until GameInstance composition exists. /// </summary> public WindowId WindowId { get; private set; } internal ConfigurationData ExportSettings() { if (windowSettings.Width <= 0 || windowSettings.Height <= 0) throw new InvalidOperationException( "Window settings must have positive width and height before saving."); return new ConfigurationData( new Dictionary<string, object?>(StringComparer.Ordinal) { ["Window"] = new Dictionary<string, object?>(StringComparer.Ordinal) { ["Title"] = windowSettings.Title, ["Width"] = windowSettings.Width, ["Height"] = windowSettings.Height, ["Resizable"] = windowSettings.Resizable, ["Mode"] = Registry is null ? windowSettings.Mode.ToString() : Registry.Get(WindowId).Window.Mode.ToString() } }); } internal bool ReloadSettings(ConfigurationData data) { ArgumentNullException.ThrowIfNull(data); var candidate = new WindowSettings(); data.TryGet("Window", "Title", out string title); data.TryGet("Window", "Width", out int width); data.TryGet("Window", "Height", out int height); data.TryGet("Window", "Resizable", out bool resizable); data.TryGet("Window", "Mode", out string modeName); if (!string.IsNullOrWhiteSpace(title)) candidate.Title = title; if (width > 0) candidate.Width = width; if (height > 0) candidate.Height = height; candidate.Resizable = resizable; if (!string.IsNullOrWhiteSpace(modeName)) { if (!Enum.TryParse(modeName, true, out WindowMode mode)) throw new InvalidOperationException($"Unsupported window mode '{modeName}'."); candidate.Mode = mode; } if (candidate.Width <= 0 || candidate.Height <= 0) throw new InvalidOperationException( "Window settings require positive dimensions."); if (candidate.Title == windowSettings.Title && candidate.Width == windowSettings.Width && candidate.Height == windowSettings.Height && candidate.Resizable == windowSettings.Resizable && candidate.Mode == windowSettings.Mode) return false; var currentWindow = Registry.Get(WindowId).Window; if (currentWindow is IWindowSettingsApplier applier) applier.Apply(candidate); windowSettings.Title = candidate.Title; windowSettings.Width = candidate.Width; windowSettings.Height = candidate.Height; windowSettings.Resizable = candidate.Resizable; windowSettings.Mode = candidate.Mode; windowConfig = windowConfig with { Title = candidate.Title, Width = candidate.Width, Height = candidate.Height, Resizable = candidate.Resizable, Mode = candidate.Mode }; return true; } internal bool ApplyRuntimeSettings( WindowConfig candidate, SettingsDiff diff) { ArgumentNullException.ThrowIfNull(candidate); ArgumentNullException.ThrowIfNull(diff); if (!diff.Changes.Any(change => change.Path.StartsWith("Window.", StringComparison.Ordinal))) return false; var settings = new WindowSettings { Title = candidate.Title, Width = candidate.Width, Height = candidate.Height, Resizable = candidate.Resizable, Mode = candidate.Mode }; var currentWindow = Registry.Get(WindowId).Window; bool modeChanged = currentWindow.Mode != settings.Mode; bool otherSettingsChanged = diff.Changes.Any(change => change.Path is "Window.Title" or "Window.Width" or "Window.Height" or "Window.Resizable"); if (modeChanged) { currentWindow.SetMode(settings.Mode); if (settings.Mode == WindowMode.BorderlessWindowed) currentWindow.Center(); } if (otherSettingsChanged && currentWindow is IWindowSettingsApplier applier) applier.Apply(settings); windowSettings.Title = settings.Title; windowSettings.Width = settings.Width; windowSettings.Height = settings.Height; windowSettings.Resizable = settings.Resizable; windowSettings.Mode = settings.Mode; windowConfig = candidate; return true; } ". Config() Lifecycle wird nicht verwendet. Wird direkt unter dem Konstruktor erstellt: " this.windowSettings = new WindowSettings { Title = windowConfig.Title, Width = windowConfig.Width, Height = windowConfig.Height, Resizable = windowConfig.Resizable, Mode = windowConfig.Mode };" Das ist falsch. Der Build kann vorher Klassen erstellen, aber hier ist direkte Abhängigkeit zu Registry wegen dem Resolver, dass heit WindowRegistry hat direkte abhängigkeiten zum Resolver das ist ein ArchitekturBruch: " Registry = new WindowRegistry(id => resolver.Resolve(id, backendSettings, windowConfig)); WindowId = Registry.Create().Id;" Viele Tests stimmen nicht mehr mit unserer Architektur überein. würde ich raus machen. Das war alles was ich unter Window als unstimmig sehe.