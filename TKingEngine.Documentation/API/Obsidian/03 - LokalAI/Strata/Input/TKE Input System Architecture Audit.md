# 🔍 TKE – Vollständiger Input System Architecture Audit

**Projekt:** TKingEngine (TKE) — Input-System
**Consumer:** CreateYourAdventure (CyA)
**Repo:** `C:\Users\OliverTKing\source\repos\The-King-Engine` / `C:\Users\OliverTKing\source\repos\CreateYourAdventure`
**Datum:** 2026-12-16
**Methodik:** Vollständige Codebase-Discovery (alle Input-Dateien der Solution), direkte Analyse der Kernschichten, sechs parallele Tiefenanalysen (API, Modules-Runtime, Modules-Semantik, Internal/Infrastructure/SilkNet, Cross-Module-Wiring/Threading, Keeper/CyA). Alle Aussagen sind an konkreten Dateien mit Zeilennummern verifiziert; keine Vermutungen. Detailbefunde: siehe Anhang (gleicher Ordner).

---

## 0. Executive Summary

Das Input-System ist **architektonisch grundlegend sound**: Schichtenmodell (API → Modules → Internal → Infrastructure), Platform→Game-Hand-off über immutable `PlatformInputEvent` mit Thread-Rollen, Modul-Lifecycle über definierte Phasen, Service-Verträge statt direkter Modulreferenzen, und CyA konsumiert ausschließlich die öffentliche API.

Die Probleme liegen **nicht im Modell, sondern in Verhalten, Verträgen und Enforcement**:

1. **Korrektheit:** Frame-Commit kollabiert Roh-Edges vor dem Game-Tick; die Consumption-Mechanismik ist tot und würde bei Aktivierung Action-State einfrieren; zwei inkonsistente Zeitbasen machen LongPress unter ~20 FPS unerreichbar; Indexräume sind unvalidiert; Facade-Cache wird nie invalidiert; Lookup-Verträge (dokumentiert `null`, real `KeyNotFoundException`) machen alle Guards zu totem Code.
2. **Threading:** Rollen-Checks sind überall optional (`_threading?.RequireRole`); `InputManager.Initialize` fällt auf einen unmarshalled Sink zurück (Data-Race-Pfad); der native Mouse-Delta-Reset ist nie verdrahtet und wäre, wenn verdrahtet, eine Cross-Thread-Mutation.
3. **Lifecycle:** Registry kann keine einzelnen Maps retiren; Map-Sets sind replace-only ohne Teardown; das Backend besitzt seine Devices nicht (`GetDevices()` erzeugt pro Aufruf neue); Dispose ist nicht idempotent.
4. **API:** Chord-Rollen sind rein positional; Deadzone ist nicht konfigurierbar; Registration ist create-only; `IInput` kopplet das Input-API an das Window-Modul (`WindowId`); KeyCode/Gamepad-Abdeckung ist unvollständig; UI hat gar keinen Input-Pfad.
5. **Keeper:** Die Regeln laufen nur auf API/Modules/Root/CyA — die Assemblys, die das Input-System tatsächlich besitzen (`Internal.Input`, `Infrastructure.Input`), sind ungeprüft; Ownership wird aus Namespace-Strings inferiert (spoofbar, und genau dort liegt die reale Drift); es gibt **keine Input-spezifische Regel** für den Platform→Game-Hand-off oder das Threading-Contract.

**Ergebnis zu TKE.Keeper:** Regeln müssen **angepasst** (Scope auf alle Engine-Assemblys, Provider-Identität aus Assembly), **erweitert** (Assembly/Namespace-Concordance, Backend-Service-Nutzung) und **neu definiert** (Input-Event-Containment, Role-Check-Pflicht für state-mutating Entry-Points) werden.

---

## 1. Architekturmodell

### 1.1 Schichten und Abhängigkeitsrichtung

```
TKingEngine.API          Öffentliche Verträge: IInput, Handles, Enums, Mapping-Vokabular
        ▲
TKingEngine.Modules      Implementierung: InputModule, Manager, State, Analyzer,
        ▲                Registry, ActionMap, Bindings, Chords, Facade, Config
TKingEngine.Internal     Plattformneutrale Verträge: IInputSink, PlatformInputEvent,
        ▲                IInputDeviceCycle, IMouseDeltaReset, InputConfig/Settings,
        ▲                IWindowInputContext, IEngineThreadingContext
TKingEngine.Infrastructure Backend-Abstraktion + SilkNet-Integration:
                         IInputBackend, Resolver, Services, Devices, Converter
TKingEngine.Root / Core  Composition & Runtime: ModuleRegistration, EngineBootstrap,
                         EngineLoop, GameThreadRuntime, ThreadingContext
TKingEngine.Keeper       Roslyn-Boundary-Analyser (TKE001–018)
```

- **Zirkuläre Abhängigkeiten:** keine gefunden. ✅
- **Modulgrenzen:** Input konsumiert Window über `IWindowInputServices`, Backend über `IInputBackendServices`, Threading über `IEngineThreadingContext` — alles Service-Verträge, keine Sibling-Lifecycle-Implementierungen (`ModuleRegistration.cs:83-117`). ✅
- **Aber:** `Modules.Input` referenziert `Infrastructure.Input.Backend`-Typen direkt (`InputModule.cs:13,156,382,474`), was die Backend-Isolation (TKE015) nur wegen `.Integration.`-Namensmuster nicht meldet → siehe §7.

### 1.2 Verantwortlichkeiten pro Schicht

| Schicht | Verantwortung |
|---|---|
| API | Backend-neutrales Vokabular (KeyCode/MouseButton/GamepadButton/GamepadAxis), Konsum- und Registrierungsverträge, value-typed Handles |
| Modules | Frame-Pipeline, State-Tracking, Edge/Temporal-Analyse, Action-Registry/Maps/Contexts, Binding/Chord-Semantik, Facade, Config-Merge |
| Internal | Plattformneutrale Sink-/Event-/Device-Verträge; Platform→Game-Transporttyp |
| Infrastructure | Backend-Resolver (Provider-Selection), SilkNet-Devices, Converter Silk→API-Enums, Native Lifecycle |
| Root/Core | Composition, Provider-Selection aus `boot/*.toml`, Thread-Rollen, Queue-Transport, Lifecycle-Phasen-Orchestrierung |
| Keeper | Statistische Boundary-Enforcement (teilweise, siehe §7) |

---

## 2. Vollständige Bestandsaufnahme (Codebase Discovery)

### 2.1 TKingEngine.API — `Module/Input` (16 Dateien) + Camera-Kopplung

| Typ | Pfad | Art | Verantwortung |
|---|---|---|---|
| `IInput` | `API/Module/Input/IInput.cs:40` | public interface | Komposition aus Query/Context/MouseState/DeltaControl/ScrollState; `WindowId` (48); `Register`-Property (53) |
| `IInputQuery` | `IInputQuery.cs:14` | public interface | Handle-Queries: `IsActionPressed/Held/Released/DoublePressed/LongPressed`, `GetActionValue` ([-1,1]) |
| `IInputContext` | `IInputContext.cs:14` | public interface | `RegisterMapSet`, `SetActionMapSet` |
| `IInputRegisterMap` | `IInputRegisterMap.cs:15` | public interface | `CreateMap(name, priority)`, `Action(map, action, type)` |
| `IInputBindingBuilder` | `IInputBindingBuilder.cs:12` | public interface | Fluent: `AddKey/AddMouse/AddGamepad/AddAxis` |
| `IInputMouseState` | `IInputMouseState.cs` | public interface | `Position`, `MouseDelta` (Vec2F\<double>) |
| `IInputScrollState` | `IInputScrollState.cs` | public interface | Per-Frame `ScrollDelta` |
| `IMouseDeltaControl` | `IMouseDeltaControl.cs:6` | public interface | `MouseDeltaControl()` — faktisch ein Reset |
| `InputActionHandle` | `Action/Handle/InputActionHandle.cs:41` | readonly record struct | `(Map, Action)`-Identität; **unvalidiert** (59-63) |
| `InputMapSetHandle` | `Context/Handle/InputMapSetHandle.cs:26` | readonly record struct | Map-Set-Identität; Namespace `...Map.Handle` ≠ Ordner `Context\Handle` (1) |
| `InputActionType` | `Action/Type/InputActionType.cs` | enum | Pressed/Held/Released/LongPress/DoublePress/Axis („Retained for compatibility“, dead-but-public) |
| `KeyCode` | `Mapping/Keyboard/KeyCode.cs` | enum (85) | A-Z, 0-9, F1-F12, Shift/Ctrl/Alt (L/R), Arrows/Navigation, Space…Pause, Numpad, Symbole; Stabilitätsnote (12) |
| `MouseButton` | `Mapping/Mouse/MouseButton.cs` | enum (12) | Left/Right/Middle + Button4-12; Werte sind Bitmask-Positionen |
| `GamepadButton` | `Mapping/Gamepad/GamepadButton.cs` | enum (16) | Xbox-Layout |
| `GamepadAxis` | `Mapping/Axis/GamepadAxis.cs` | enum (6) | Sticks X/Y, Trigger |
| `CameraInputConfiguration` | `Module/Camera/CameraInputConfiguration.cs` | record | `InvertX/InvertY` — **nur in `GameConfig.cs:22` referenziert, kein Konsument** |

### 2.2 TKingEngine.Modules — `Input` (50 Dateien)

| Bereich | Typen | Verantwortung |
|---|---|---|
| Modul | `InputModule.cs:125` | `IModule` + `IInputPlatformServices`; Phasen Build/Configure/Wire/Validate/Activate/Runtime/Shutdown/Disposed; `Input => Facade` (233); inneres `WindowModeDeltaControl` (528-549) |
| Manager | `InputManager.cs:59`, `IInputManager.cs` | Frame-Koordinator: Initialize (142), PollPlatformDevices (171, Platform-Rolle), ApplyPlatformInputEvent (177, Game-Rolle), PreTick (253-266), PostTick (275-278), Dispose (292-305) |
| Device | `InputDeviceManager.cs`, `PlatformInputEventSink.cs:12`, `InputDeviceType.cs` | Device-Attach/Poll/Dispose; Native-Callbacks → `PlatformInputEvent` (RequireRole Platform, 43); `InputDeviceType` im Namespace `TKingEngine.Modules.Device.Type` (Ordner-Mismatch) |
| State | `InputState.cs`, `KeyboardState`, `MouseState`, `GamepadState`, `AxisState` + Interfaces | Current/Previous-Masken (Keyboard 2×64-bit, Mouse/Gamepad ulong-Bitmask), Position/Delta/Scroll-Akkumulation, `CommitFrame`/`EndFrame` |
| Analyzer | `InputAnalyzer.cs`, Keyboard/Mouse/Gamepad/Axis-Analyzer | Edge-Erkennung aus Masken; Hold/Double/Long-Timing (Arrays); Deadzone/Response-Curve für Sticks |
| Registry | `InputRegistry.cs`, `InputActionMap.cs`, `InputAction.cs` | Maps (Priority-Sort 481-503, Whitelist 342-368, Process 388-405), Actions (Evaluate 219-249, EvaluateButtons 257-281), Bindings-Forwarding |
| MapSet | `InputMapSet.cs`, `InputMapSetManager.cs` | Kontext-Registrierung/Aktivierung → Whitelist-Replacement (139-161) |
| Bindings | `IInputBinding`, `InputBinding`, `KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding`, `IAxisBinding`, `AxisBinding`, `BindingKind` | Enums → `InputToken`; Chord-Bildung; AxisBinding mit Deadzone (via API unerreichbar); `BindingKind`/`Serialize` tot |
| Composition | `InputChord.cs:40`, `InputToken.cs:25` | Letzter Token = Primary, vorige = Modifiers (sortiert); keine Deduplizierung |
| Facade | `InputFacade.cs:80`, `IInputFacade.cs` | `IInput`/`IInputRegisterMap`-Impl; Handle-Cache (100, 329-344); `RequireGameThread` (135-136); `MouseDeltaControl` (278-283); nested `BindingBuilder` (360-463) |
| Config | `InputConfigurationService.cs`, `InputConfigurationPolicy.cs`, `InputConfigState.cs`, `Options/InputConfig.cs` | Merge `Input/EnableKeyboard|Mouse|Gamepad` aus `IConfig`; Policy (`StartupOnly`) **vom Runtime nie konsultiert**; Options-`InputConfig` nur von Tests genutzt |
| Constant | `InputConstants.cs` | LongPress 0.5 s, DoublePress 0.25 s, MaxDeltaTime 0.05, DefaultDeadzone 0.15 |

### 2.3 TKingEngine.Internal — `Input` + `Window/InputContext` (11 Dateien)

| Typ | Pfad | Verantwortung |
|---|---|---|
| `PlatformInputEvent` / `Kind` | `Input/Sink/PlatformInputEvent.cs:10,20` | Neutraler Platform→Game-Event (9 Kinds; kein Char/Touch/Repeat) |
| `IInputSink` + 4 Device-Sinks | `Input/Sink/*.cs` | Native Callback-Oberfläche |
| `IInputDeviceCycle` | `Input/Device/IInputDeviceCycle.cs` | Poll-Cycle; Namespace `...Input.Backend.Device` ≠ Ordner |
| `IMouseDeltaReset` | `Input/IMouseDeltaReset.cs` | Native Delta-Unterdrückung |
| `InputConfig` | `Input/Config/InputConfig.cs` | Device-Enable-Flags; Namespace `...Input.Backend.Config` ≠ Ordner |
| `InputSettings` | `Input/Settings/InputSettings.cs:11` | `InputSettings(string Provider)` — **keine Validierung** |
| `IWindowInputContext` | `Window/InputContext/IWindowInputContext.cs:19` | **Leerer Marker**; Namespace `...Window.Context.InputContext` ≠ Ordner |

### 2.4 TKingEngine.Infrastructure — `Input` (18 Dateien)

| Typ | Pfad | Verantwortung |
|---|---|---|
| `IInputBackend` | `Input/Backend/IInputBackend.cs:6` | Initialize/GetDevices/GetMouseResetDelta; **Namespace `TKingEngine.Internal .Input.Backend` (stray space) in Infrastructure-Assembly** |
| `IInputBackendServices` / `InputBackendServices` | `Backend/Services/*.cs` | Resolver-Factory; `[ModuleServiceContract("Engine","Input")]` |
| `IInputBackendResolver` / `InputBackendResolver` | `Backend/Resolver/*.cs` | Provider-Switch auf exakten String `"SilkNet"` (100) |
| `InputBackendContext`, `ConverterBuilder` | `Backend/{Context,Converter/Helper}` | Composition-Helfer; ConverterBuilder überschweigt stille Duplikate |
| `SilkNetInputBackend` | `Integration/SilkNet/SilkNetInputBackend.cs` | Deferred Context (98-104), Devices pro `GetDevices()` neu (108-119), `GetMouseResetDelta() => null` (125-126) |
| `SilkNetInputContext` | `Integration/SilkNet/SilkNetInputContext.cs:36` | **Hard Downcast** auf `SilkNetWindowInputContext` (63) |
| `SilkNetInputDevice` (abstract) | `Devices/SilkNetInputDevice.cs` | Sink-Registration-Guards, Dispose → UnregisterEvents |
| `SilkNetKeyboardDevice` | `Devices/Keyboard/...cs` | Event-driven KeyDown/KeyUp; `Poll()` no-op (168); unmapped Keys still verworfen (180-181,197-198) |
| `SilkNetMouseDevice` | `Devices/Mouse/...cs` | Position + computed Delta, `_skipNextDelta` (82,276-287), `MouseResetDelta` (323-330), `Poll()` no-op (203), `RawMouse` leakt native Handle |
| `SilkNetGamepadDevice` | `Devices/Gamepad/...cs` | Hybrid: Button-Events + Poll sticks/triggers (0.001 epsilon, 212-298), digital triggers aus Threshold 0.5f synthetisiert; `ConnectionChanged` ungenutzt; nur `Gamepads[0]` |
| Converter (Key/Mouse/Gamepad) | `Converter/*.cs` | Frozen Lookup-Tables; Key verliert Super/Menu/F13-F25/KeypadEqual/World1/2/Unknown; Mouse/Gamepad vollständig außer Unknown |
| `SilkNetWindowInputContext` | `Window/Integration/SilkNet/Input/...cs` | Wrapper über native `IInputContext`; Duplikat zu `SilkNetInputContext` über demselben Handle |

### 2.5 Root/Core-Wiring (Input-relevant)

| Typ | Pfad | Verantwortung |
|---|---|---|
| `ModuleRegistration` | `Root/Composition/Module/ModuleRegistration.cs` | InputModule mit `EngineInputConfig`-Alias (30,65-68); Service-Registrierung `IWindowInputServices`, `IInputPlatformServices` (90,95) |
| `EngineBootstrap` | `Root/EngineBootstrap.cs` | Dispatcher-Bindings: `BindPlatformInputDispatcher(loop.PostPlatformInputEvent)` (216), Game-Applier (250), Platform-Poller (264); `GameContext.Input` (229) |
| `EngineGameThreadServices` | `Root/Composition/Services/...cs` | Late-bound `PostInputEvent(PlatformInputEvent)` |
| `EngineLoop` | `Core/Loop/EngineLoop.cs` | Platform-Callbacks; `PollPlatformInput` (524); `PostPlatformInputEvent` (164) |
| `GameThreadRuntime` | `Core/Loop/GameThreadRuntime.cs` | `_inputMessages` **unbounded** Channel (41-47), `PostInputEvent` (211-227), `DrainInputMessages` (431-439), Frame-Dispatch (461-512) |
| `EngineThreadingContext` | `Core/Threading/EngineThreadingContext.cs` | ThreadStatic-Rollen-Frames, `RequireRole` (131); Interface in `Internal.Core.Threading` |
| `BootstrapConfigResolver` | `Root/Bootstrap/...cs:103-150` | `[Input] Provider` aus `boot/*.toml` → `InputSettings`; Kompatibilitätscheck OrdinalIgnoreCase (164-166) |
| `IModule`/Phasen | `Composition/Modules/...` | Build/Configure/Wire/Validate/Activate/Runtime/Shutdown/Disposed + `DisposalAffinity` (Input: Platform) |

### 2.6 Consumer CyA

| Typ | Pfad | Nutzung |
|---|---|---|
| `CyAGame` | `CyA/Source/CyAGame.cs:187-257,559-778` | 1 Map „Gameplay“ (priority 50), 18 Actions, 1 MapSet; Queries `IsActionPressed/Held/DoublePressed/LongPressed` + `MouseDelta` für Camera-Look; Delta-Resets um Window-Mode-Transitions (577,677,685,699,708) |
| `GameplayHandles` / `InputContexts` | `CyA/Source/Module/Input/...` | Statische Handles/Kontexte |
| `EngineHandles`/`UIHandles` | dito | **Tot** — referenzieren nicht-existente API (`InputRegistry.RegisterEngineDefault()`) |
| `CyA.csproj` | Referenzen nur Root/API/Mathematics + Keeper als Analyzer | TKE014 erfüllt: alle Input-Referenzen bleiben in `TKingEngine.API.Module.Input.*` ✅ |

---

## 3. Datenfluss und Runtime-Pipeline

### 3.1 Event-Pfad (Platform → Game)

```
Silk.NET native Callbacks (Platform-Thread, innerhalb _window.Run(), EngineLoop.cs:301-312)
  → Converter (frozen Tables) → IInputSink
  → PlatformInputEventSink.Post: RequireRole(Platform) → immutable PlatformInputEvent
  → EngineLoop.PostPlatformInputEvent → GameThreadRuntime.PostInputEvent
  → unbounded Channel _inputMessages (sequence + timestamp)
  → Game-Thread: DrainInputMessages → InputManager.ApplyPlatformInputEvent (RequireRole(Game))
  → InputState (Keyboard/Mouse/Gamepad/Axis-States) — Mutation ausschließlich Game-thread
```

- Keyboard/Mouse: rein event-driven (`Poll()` no-ops). Gamepad: hybrid — Button-Events + Achsen-Poll über `EngineLoop.OnUpdate → PollPlatformInput` (524).
- **Kein Backpressure:** Queue unbounded; `postEvent`-Rückgabe wird ignoriert (`PlatformInputEventSink.cs:41-49`); Verwurf nur als Warning (`GameThreadRuntime.cs:222-224`). Die Kommentar-Begründung („saturated Game boundary“, „next poll supplies state again“) ist faktisch falsch.

### 3.2 Frame-Pipeline (Game-Thread)

```
DrainInputMessages (alle Events der Periode)
→ PreTick-Systeme, Registrierungsreihenfolge (InputModule.cs:520-525, CursorModule.cs:398):
   1. InputManager.PreTick: elapsedTime += delta → Analyzer.Update → Registry.Process → State.CommitFrame
   2. WindowModeDeltaControl: Mode-Change → MouseDeltaControl()
   3. CursorManager.PreTick (Confinement — faktisch no-op)
→ Game Tick (Update/FixedUpdate liest Facade-Queries + MouseDelta)
→ PostTick: InputManager.PostTick → State.EndFrame → MouseDelta/ScrollDelta = 0
```

**Semantik:** `CommitFrame` kopiert current→previous **vor** dem Tick → Roh-Edges (`IsPressed/IsReleased` auf Tokens) sind während des Ticks bereits kollabiert; Edges überleben nur in Registry-evaluierten Action-Flags. `Registry.Process` bricht nach der ersten „consumed“-Map; `InputActionMap.Evaluate` bricht nach der ersten consumed Action — der Mechanismus ist jedoch tot (`Consume()` hat keine Caller).

### 3.3 Registrierungs-/Kontext-Pfad

```
CreateMap → InputRegistry.CreateMap (CreationIndex, dirty)
Action(map, action, type) → InputActionMap.Register → InputAction + BindingBuilder
AddKey/AddMouse/AddGamepad/AddAxis → Registry → Binding → InputTokens → InputChord (letzter Token = Primary)
RegisterMapSet → InputMapSetManager (validiert Maps) → SetActiveMapSet → Registry.SetMapWhitelist (Replacement)
```

Ohne aktives Map-Set ist die Whitelist leer → registrierte Actions werden nie evaluiert (still).

### 3.4 Lifecycle und DI

- Provider-Selection **vor** Modul-Instantiierung: `boot/*.toml` → `BootstrapConfigResolver` → `InputSettings.Provider` → `InputBackendResolver.Resolve` (exakter String-Match „SilkNet“).
- Phasen: Build (Stack-Konstruktion) → Configure (Config-Merge) → Wire (Window-/Threading-/Backend-Services, WindowId-Assoziation) → Validate (Null-Checks) → Activate (Backend resolve+init, Devices attach, Native-Reset-Bind) → Runtime (Initializable/PreUpdate/PostUpdate-Registrierung) → Shutdown (leer) → Disposed (Manager + Backend).
- Start-Reihenfolge: Activate läuft im Platform-`Loaded`-Callback vor `Lifecycle.InitializeAll()` → Device-Attach vor Sink-Registration; Threads starten danach.
- Disposal: Reverse-Order (Input vor Window), Platform-Affinity; Render-affine Module (UI) auf Render-Thread.

---

## 4. Interaktionen mit anderen Modulen

| Modul | Kopplung | Bewertung |
|---|---|---|
| **Window** | `IWindowInputServices.GetInputContext()` (Window→Input); `WindowModeDeltaControl` (Input beobachtet `IWindow.Mode`); Window-Mode-Transition → Queue → Platform-Drain → Snapshot | Pfad korrekt, aber Delta-Reset zu spät (§5.9) und `IInput.WindowId` kopplet API an Window (§5.14) |
| **Cursor** | `ICursorWindowServices`, Mode-Requests über Platform-Queue; Cursor-State setzt Delta bei Mode-Change | Confinement ist toter Code (`SupportsNativeConfinement=false`, Capability nie attached); Fallback-Pfad könnte Game→Native direkt mutieren |
| **UI** | `GameContext.UI` existiert, aber **kein Input-Pfad**: `ImGuiContext.BeginFrame` setzt nur DisplaySize/DeltaTime; Panels `NoFocusOnAppearing|NoNav` | UI kann nicht auf Input reagieren — Architekturimplikation existiert nicht |
| **Graphics/Render** | Input nicht direkt gekoppelt; UI rendert auf Render-Thread aus Frame-Snapshot | sauber |
| **Camera** | `CameraInputConfiguration` (InvertX/Y) — kein Konsument | tote Konfiguration |
| **Configuration** | `Input/Enable*`-Keys via `InputConfigurationService`; Policy-Typen existieren, werden nie konsultiert | Merge ok, Mutability-Policy unenforced |
| **Core/Threading** | `IEngineThreadingContext` (Interface in Internal, Impl in Core) | Rollenmodell gut, aber Enforcement optional (§5.10) |

---

## 5. Kritische Bewertung (konsolidiert, dedupliziert)

### Korrektheit

| # | Schwere | Befund | Belege |
|---|---|---|---|
| K1 | **Hoch** | Commit vor Tick kollabiert Roh-Edges: während `TickUpdate` sind Token-`IsPressed/IsReleased` immer false; nur Registry-Actions tragen Edges in den Tick | `InputManager.cs:253-266`; `KeyboardAnalyzer.cs:196-205`; `GameThreadRuntime.cs:461-479` |
| K2 | **Hoch** | Consumption-Mechanismik tot (`Consume()` ohne Caller); Early-Break in `Process`/`Evaluate` heute unerreichbar, würde bei Aktivierung unevaluierte Actions einfrieren (`_isActive/_wasActive/Value` stale); kein public Consumption-API | `InputAction.cs:179-181,223`; `InputActionMap.cs:199-207`; `InputRegistry.cs:395-404` |
| K3 | **Kritisch** | Lookup-Vertragsbruch: `IInputRegistry.GetMap/GetAction` dokumentieren `null`, Impl wirft `KeyNotFoundException` → alle Null-Guards sind tot (`InputFacade.cs:169-174`, `InputMapSetManager.cs:108-121`, `Registry.cs:454-470`); alle 6 public Queries werfen auf unregistrierten Handles statt false/0 | `InputRegistry.cs:179-189,222-232`; `InputActionMap.cs:173-183`; `InputFacade.cs:217-243,329-344` |
| K4 | **Hoch** | Facade-Handle-Cache wird nie invalidiert (nur Dispose); nach `Registry.Clear()`/Re-Registration liefern Queries frozen State | `InputFacade.cs:100,311-312,329-344`; `InputRegistry.cs:422-438` |
| K5 | **Hoch** | Zwei Zeitbasen: Hold-Akkumulation mit geklammertem delta (max 0.05), Press-Timestamps mit ungeklammertem `_elapsedTime` → LongPress (0.5 s) unter ~20 FPS nie erreichbar; DoublePress-Fenster gegen andere Clock gemessen | `InputConstants.cs:22-31`; `InputManager.cs:256`; `KeyboardAnalyzer.cs:138-169` (Mouse/Gamepad analog) |
| K6 | **Hoch** | Indexraum aus Enum-Wert, Arraygröße aus Enum-Count; `InputToken.Code` (plain int) unvalidiert; Bitmask-Shifts ohne Guard (`index>=64`-Check alias ≥128); nur `AxisState` validiert | `KeyboardAnalyzer.cs:91,111-115`; `MouseState.cs:120-126`; `KeyboardState.cs:177-185`; `InputToken.cs:34` |
| K7 | **Hoch** | Stick-Processing: Default-Deadzone (0.15) + Caller-Deadzone gestapelt; `ApplyRadialDeadzone` dividiert durch `(1-deadzone)` → NaN/Infinity bei 1; Output kann >1 trotz [-1,1]-Contract | `AxisAnalyzer.cs:148-213,257-280` |
| K8 | **Hoch** | `EvaluateButtons` bricht nach erster getrigerter Binding → DoublePress/LongPress anderer Bindings gehen verloren, Flags von Registration-Reihenfolge abhängig | `InputAction.cs:257-281` |
| K9 | **Hoch** | Chord-Rollen rein positional: `AddKey(LCtrl, A)` = Ctrl+A, `AddKey(A, LCtrl)` = „A held, Ctrl pressed“; Duplikate werden akzeptiert (`AddKey(A,A)` = meaningless Combo) | `InputChord.cs:95-141`; `KeyCodeBinding.cs:73-87` |
| K10 | **Mittel** | `IsHeld` ist typabhängig: für Pressed/Released/DoublePress/LongPress false, während physisch gehalten; Interface dokumentiert „currently active“ ohne diese Einschränkung | `InputAction.cs:88,243-248` |
| K11 | **Mittel** | Axis-Akkumulation summiert mehrere Achsen (LeftStickX+Y → diagonale Sums), Aktivierungs-Epsilon 0.001 unabhängig von Binding-Deadzone, [0,1]-Trigger in [-1,1]-Accumulator gemischt | `InputAction.cs:59,228-241` |
| K12 | **Info** | `PlatformInputEvent`-Defaults mappen unset-Felder still auf `KeyCode.A`/`MouseButton.Left` | `PlatformInputEvent.cs:12-14` |

### Threading

| # | Schwere | Befund | Belege |
|---|---|---|---|
| T1 | **Hoch** | `Initialize`-Fallback auf rohen `InputState`-Sink wenn Threading/Dispatcher unbound → Native-Callbacks mutieren Game-owned State auf Platform-Thread (Data Race, kein Error); aktuell nur durch Call-Ordering vermieden | `InputManager.cs:144-148`; `MouseState.cs:49-58` |
| T2 | **Hoch** | Rollen-Enforcement überall optional (`_threading?.RequireRole`): InputManager, Facade, UIManager, EngineLifecycle, WindowConfigurationService, Orchestrator-Disposal | `InputManager.cs:173,179`; `InputFacade.cs:135-136`; `EngineLifecycle.cs:212,242,...` |
| T3 | **Hoch** | Threading-Contract nirgends public dokumentiert; vor Wire ist `RequireGameThread` no-op, danach wirft er — inkonsistenter Contract | `IInput.cs:40-53`; `InputFacade.cs:135-136` |
| T4 | **Hoch** | Registry/MapSetManager haben gar keine Thread-Checks; Registration von Nicht-Game-Thread race't gegen `Process` | `InputRegistry.cs:136-172,342-368`; `InputMapSetManager.cs:84-161` |
| T5 | **Hoch** | Native Mouse-Delta-Reset nie verdrahtet (`GetMouseResetDelta() => null`); auto-detektierte Device-`DeltaControl` wird nie konsumiert; wenn verdrahtet, wäre `MouseDeltaControl()` (Game-Thread) eine Cross-Thread-Mutation des Platform-thread-Gerätestaats; `_skipNextDelta` verwirft echten Movement | `SilkNetInputBackend.cs:125-126`; `InputModule.cs:487`; `InputDeviceManager.cs:244`; `SilkNetMouseDevice.cs:323-330` |
| T6 | **Mittel** | Input-Transport ohne Backpressure (unbounded), Write-Ergebnis ignoriert; `_messages` (bounded 16384) dropst Window-Config/Action-Messages still; `PostWindowConfiguration` wake't nicht | `GameThreadRuntime.cs:41-47,230-251`; `PlatformInputEventSink.cs:41-49` |

### Lifecycle / Ownership

| # | Schwere | Befund | Belege |
|---|---|---|---|
| L1 | **Hoch** | Backend besitzt Devices nicht: `GetDevices()` erzeugt pro Aufruf einen neuen Satz; Backend disposed keine Devices; Manager swallows Dispose-Exceptions | `SilkNetInputBackend.cs:108-119,144-154` |
| L2 | **Hoch** | Registry kann keine einzelne Map retiren (`Destroy` setzt `IsDestroyed`, aber Map bleibt in `_maps/_sortedMaps/Whitelist`); nur nukleares `Clear()` | `InputRegistry.cs:136-172,388-405,422-438`; `InputActionMap.cs:219-233` |
| L3 | **Hoch** | Map-Set-Aktivierung replace-only: kein Remove/Deactivate/Stacking; unbekannte Handles werden nur gewarnt; Manager wird bei Dispose nicht geleert (CurrentMapSet zeigt auf zerstörte Maps → späterer SetActive wirft) | `InputMapSetManager.cs:39-161`; `InputManager.cs:292-305` |
| L4 | **Mittel** | Dispose nicht idempotent; Threading/Dispatcher bleiben gebunden; Current/Previous-Masken werden nie zurückgesetzt (Neustart erbt stale State) | `InputManager.cs:292-305` |
| L5 | **Mittel** | Device-Dispose nicht idempotent; `Poll()` nach Dispose unguarded; Trigger/Axis-Caches bei `UnregisterEvents` nicht zurückgesetzt | `SilkNetInputDevice.cs:187-197`; `SilkNetGamepadDevice.cs` |
| L6 | **Mittel** | `InputModule.Shutdown` leer; Dispatcher bleibt bis Disposed aufrufbar; Queued Platform-Commands können beim Shutdown nie drained werden (Cursor unbind vor Window stop-accepting) | `InputModule.cs:560-563`; `CursorModule.cs:409-410`; `WindowModule.cs:473-474` |
| L7 | **Info** | Degenerater No-Window-Pfad skippt Activate/Runtime → Devices nie attached | `EngineLoop.cs:280-285` |

### API-Design

| # | Schwere | Befund | Belege |
|---|---|---|---|
| A1 | **Hoch** | Registration create-only: kein DestroyMap/UnregisterAction/UnregisterMapSet/ActiveMapSet-Getter; Duplicate CreateMap/Action still-returnen bestehende Objekte | `IInputRegisterMap.cs:22-38`; `IInputContext.cs:21-26` |
| A2 | **Hoch** | Deadzone existiert auf `AxisBinding`, aber keine API-Kette supplyt sie (AddAxis ohne Parameter überall) → immer 0.15; Stick-APIs (`GetLeftStick/GetRightStick`) nicht exponiert | `InputAction.cs:165-173`; `IInputBindingBuilder.cs:37`; `InputAnalyzer.cs:442-457` |
| A3 | **Hoch** | `IInput.WindowId` kopplet Input-API an Window-Modul (verletzt Modul-Unabhängigkeit); Handles tragen raw strings als public Contract | `IInput.cs:48-49` |
| A4 | **Mittel** | `IInput` dokumentiert Register-Komposition, erbt sie aber nicht; Facade verdoppelt Consumer- und Registration-Contract via self-returning `Register` | `IInput.cs:8,35,40-53`; `InputFacade.cs:189` |
| A5 | **Mittel** | Scroll/Position/Delta sind außerhalb der Analyzer-/Binding-Semantik → Scroll kann keine Actions treiben | `IInputAnalyzer.cs:53-241`; `InputFacade.cs:253-299` |
| A6 | **Mittel** | `IAxisBinding` dupliziert Binding-Contract statt ihn zu erweitern; Bindings mutable + retainen Caller-Arrays; `InputChord`-Equality ist referenzbasiert (record struct mit Array-Feld) → latent trap | `IAxisBinding.cs:27-45`; `InputBinding.cs:43`; `InputChord.cs:40-46` |
| A7 | **Mittel** | `MouseDeltaControl()` ist ein Reset, nicht eine Control; „context“ vs „map set“ Naming gemischt; `InputActionType.Axis` dead-but-public | `IMouseDeltaControl.cs:9`; `InputActionType.cs:25` |
| A8 | **Mittel** | `CameraInputConfiguration` tote Konfiguration | `CameraInputConfiguration.cs`; `GameConfig.cs:22` |
| A9 | **Info** | Public-Docs referenzieren nicht-existente Typen (`InputContextHandle`, `IInputMaps`, `IInputMouseReset`); malformed XML (`KeyCode.cs:234`); Enum-Stabilitätsnote fehlt für MouseButton/GamepadButton (Bit-Positionen) | `InputMapSetHandle.cs:18-23`; `IInputBackend.cs:67-69` |

### Plattform-Abdeckung (SilkNet)

| # | Schwere | Befund | Belege |
|---|---|---|---|
| P1 | **Hoch** | KeyCode unvollständig (kein Super/Menu/F13-F25/KeypadEqual/World1/2/Unknown); unmapped Events werden still verworfen, ohne Diagnostic | `KeyCode.cs`; `SilkNetKeyConverter.cs:59-177`; `SilkNetKeyboardDevice.cs:180-181` |
| P2 | **Hoch** | Gamepad: kein Converter für Trigger-ButtonNames; Achsen index-basiert (`Thumbsticks[0/1]`, `Triggers[0/1]`); nur erstes Device per Typ; kein Hotplug (`ConnectionChanged` ungenutzt, `IsConnected` frozen); Threshold/Deadzone nicht public | `SilkNetGamepadConverter.cs:61-87`; `SilkNetGamepadDevice.cs:212-298` |
| P3 | **Hoch** | Provider-Abstraktion durch Hard-Downcast ausgehebelt (`SilkNetInputContext.cs:63`); Mismatch → `InvalidCastException`; `IWindowInputContext` ist leerer Marker | `SilkNetInputContext.cs:63`; `IWindowInputContext.cs:19` |
| P4 | **Mittel** | Provider-Matching inkonsistent: Resolver case-sensitive, Bootstrap OrdinalIgnoreCase; `InputSettings` unvalidiert; unterschiedliche Exception-Typen | `InputBackendResolver.cs:100`; `BootstrapConfigResolver.cs:107-166` |
| P5 | **Mittel** | Fehlende Capabilities: kein Char/Text-Input, kein Touch, kein Key-Repeat, keine Cursor-Position-Setzung | `PlatformInputEvent.cs:20-31` |
| P6 | **Info** | `SilkNetInputContext` dupliziert `SilkNetWindowInputContext` über demselben native Handle; Ownership window-owned nur per Kommentar dokumentiert | beide Dateien |

### Hygiene / Konfiguration

| # | Schwere | Befund | Belege |
|---|---|---|---|
| H1 | **Hoch** | Namespace-Drift im gesamten Input-Stack: `Internal .Input.Backend` (stray space, Infrastructure-Assembly); `Modules.Input.Map` vs `ActionMap` vs `Map.Set` vs `ActionMap.Set.Manager`; `Modules.Device.Type` innerhalb Input; `Internal.Input.Backend.*` ohne Backend-Ordner; API `Map.Handle` in `Context\Handle`; zusätzlich `Curspr`-Ordner, `TKingEngine.UI` in UserInterface | §2 Tabellen; `IInputBackend.cs:6`; `InputActionMap.cs:9`; `InputDeviceType.cs:1` |
| H2 | **Mittel** | Zwei `InputConfig`-Typen (Internal.Backend.Config vs Modules.Options; Options nur Tests), Alias-Workaround in Root; `InputConfigurationPolicy` nie konsultiert | `Options/InputConfig.cs`; `ModuleRegistration.cs:30`; `InputConfigurationPolicy.cs:20-29` |
| H3 | **Mittel** | Totale Dead-Code-Flächen: `AttachDeltaControl`/`DeltaControl`, `BindingKind`, `Serialize`, Binding-Digital-Queries, `WindowConfigurationService.ApplyMode`, `RenderThreadRuntime.PostFrame`, `CursorBackendContext.DeltaControl`, CyA `EngineHandles/UIHandles`, `ToggleCursorLock` (registriert, nie queried) | diverse |
| H4 | **Mittel** | Docs widersprechen Verhalten: PreTick „Device polling“ (Polling läuft auf Platform-Thread), CommitFrame-Remarks, `ResolveAction` nullability, Lifecycle-Kommentare von Window/Cursor/Input | `InputManager.cs:223-246`; `MouseState.cs:83-93` |
| H5 | **Info** | Copy-paste-Docs, falsche Log-Messages (`AxisAnalyzer` loggt „GamepadAnalyzer“), Wrong-Validation-Messages (Mouse/Gamepad: „keyboard key required“), nondeterministische Whitelist-Diagnose | `AxisAnalyzer.cs:76-80`; `MouseButtonBinding.cs:66-70` |

---

## 6. Bewertung gegen STRATA-Grundprinzipien

| Prinzip | Status |
|---|---|
| Modul mit klarer Verantwortung | ✅ InputModule |
| Modul verwaltet eigene Ressourcen | ⚠️ L1: Backend besitzt Devices nicht; L3: MapSet-Manager leert sich nie |
| Modul eigener Lifecycle | ✅ Phasen korrekt; ⚠️ Shutdown leer, Dispose nicht idempotent |
| Root übernimmt keine modulinternen Ressourcen | ✅ |
| Kommunikation über klar definierte Schnittstellen | ⚠️ A3 (WindowId im API), P3 (Downcast), Composition-Contracts exponieren Internal-Typen (§7.2) |
| Keine zirkulären Abhängigkeiten | ✅ |
| Unabhängig austauschbare Module | ⚠️ Provider-Abstraktion durch Downcast ausgehebelt (P3) |
| Keine zentrale God-Class | ✅ Facade/Manager/Registry getrennt |
| Bestandsanalyse vor Implementierung | ✅ (dieser Audit) |
| Technische Schulden offen dokumentiert | → §8 |

---

## 7. TKE.Keeper — Anpassungsbedarf der Architekturregeln

### 7.1 Bestehende Regeln

| Regel | Analyzer | Inhalt |
|---|---|---|
| TKE001 | ModuleBoundaryAnalyzer | Cross-module concrete references verboten |
| TKE002 | dito | Root darf Module nur in `ModuleRegistration` anfassen |
| TKE003 | dito | Root darf keine Modul-Ressourcen disposen |
| TKE004 | dito | `*Module` muss `IModule` implementieren |
| TKE005 | ArchitectureBoundaryAnalyzer | Facade-Ownership |
| TKE006 | dito | Public-API-Leak (nur Assembly `TKingEngine.API`) |
| TKE007 | dito | Service-Contract-Policy (`[ModuleServiceContract]`) |
| TKE010 | dito | Worker-Scheduling |
| TKE013 | dito | Facade-only-API-Implementation |
| TKE014 | dito | Game-Boundary (CyA nur API/Root/Math) |
| TKE015 | dito | Backend-Isolation — blockt nur `.Integration.`/Silk/Vulkan/Win32-Namensmuster |
| TKE018 | dito | Foreign-Disposal |

### 7.2 Enforcement-Lücken (alle verifiziert)

1. **Scope-Lücke:** Keeper hängt nur als Analyzer an `API`, `Modules`, `Root`, `CyA`. `Infrastructure`, `Internal`, `Composition`, `Core`, `Graphics`, `Test`, `CyA.Test` sind ungeprüft → TKE015 läuft nie auf der Assembly, die SilkNet-Input besitzt; TKE006 läuft nie auf `Internal.Input`. (`ArchitectureBoundaryAnalyzer.cs:147-191`; csprojs)
2. **Ownership aus Namespace-Strings:** Analyser vergleichen nie Namespace-Präfix mit Assembly → `IInputBackend` im Namespace `TKingEngine.Internal .Input.Backend` *innerhalb* Infrastructure ist unsichtbar; Ownership ist spoofbar. (`ModuleBoundaryAnalyzer.cs:282-295`; `ArchitectureBoundaryAnalyzer.cs:602-628`)
3. **Backend-Isolation zu schwach:** `Infrastructure.Input.Backend.{Services,Resolver}` ist überall referenzierbar; `InputModule` referenziert sie direkt — legal per Regel, architektonisch aber genau die Kopplung, die TKE015 eigentlich schützen will. (`ArchitectureBoundaryAnalyzer.cs:614-620`; `InputModule.cs:13,382,474`)
4. **Provider-Identität per Namespace-Prefix:** `InputBackendServices` (Infrastructure) wird als Provider „Engine“ geführt und passt immer gegen deklariertes „Engine“ → Backend-Impl unter Engine-Contract wird nicht erkannt. (`ArchitectureBoundaryAnalyzer.cs:449-468`)
5. **Keine Input-spezifische Regel:** Platform→Game-Hand-off (`PlatformInputEvent`/`IInputSink`-Containment), Backend-Service-Nutzung und das Threading-Rollen-Contract (runtime-only: `PlatformInputEventSink.cs:43`, `InputManager.cs:173,179`, `InputFacade.cs:136`) sind statistisch nicht erzwungen.
6. **Composition-Contracts exponieren Internal-Typen:** `ModuleServiceContracts.cs:32,79,108` importieren `Internal.Input.Sink` / `Internal.Window...`; `IEngineThreadingContext` liegt in Internal, ist aber der Service-Contract, den Module resolve. TKE006 läuft nur auf API → kein Regelbruch meldbar.
7. **Tests:** `InputPlatformBoundaryTests` assertet nie Ablehnung außerhalb Platform-Rolle (und liegt im Window-Test-Namespace); Analyzer-Selbsttests existieren, aber für Input-Regeln fehlt jede Abdeckung.

### 7.3 Empfohlene Regel-Anpassungen

| Maßnahme | Typ |
|---|---|
| Keeper als Analyzer auf alle Engine-Assemblys (Internal, Infrastructure, Composition, Core, Graphics, Test, CyA.Test) + Analyzer-Dispatch erweitern | Anpassung |
| **Neue Regel — Assembly/Namespace-Concordance:** Namespace muss Assembly-Namen starten; meldet `IInputBackend.cs:6`, `ConfigurationRoots.cs:1` und verhindert Namespace-Spoofing der Ownership-Inferenz | Neu |
| **Neue Regel — Input-Event-Containment:** `PlatformInputEvent`, `PlatformInputEventKind`, `IInputSink` nur in `Internal.Input`/`Modules.Input`/`Infrastructure.Input`/`Root` | Neu |
| **Neue Regel — Backend-Service-Nutzung:** `TKingEngine.Modules.*` darf `TKingEngine.Infrastructure.Input.*` nur über die deklarierten Contracts `IInputBackendServices`/`IInputBackendResolver` | Neu |
| **Neue Regel — Role-Check-Pflicht:** public state-mutating Input-Entry-Points müssen einen Threading-Context-Call ausführen | Neu |
| Provider-Identität aus Assembly statt Namespace-Prefix ableiten | Anpassung |
| Service-Contract-Layer assembly-neutral machen (`IEngineThreadingContext`, `PlatformInputEvent`, `IWindowInputContext` hinter Composition/API-Contracts) | Anpassung (Architektur + Regel) |
| `InputPlatformBoundaryTests` nach `Test.Modules.Input` mit negativen Assertions (Platform/Game/Facade-Rolle) | Anpassung |

---

## 8. Offene technische Schulden (dokumentiert)

- Consumption-Mechanismik (Early-Break) ist tot; Entscheidung nötig: entfernen oder mit echtem API + State-Reset für übersprungene Actions aktivieren.
- Native Mouse-Delta-Reset nie verdrahtet; Cross-Thread-Safety ungeklärt.
- Cursor-Confinement ist deklariert, aber nie implementiert/attached.
- UI-Input-Pfad existiert nicht (ImGui bekommt keine IO-Events).
- `CameraInputConfiguration` ohne Konsumenten.
- `InputConfigurationPolicy` ohne Runtime-Wirkung.
- Gamepad: nur Device 0, kein Hotplug, index-basierte Achsen, synthetisierte Trigger.
- Two `InputConfig` types; Alias in Root.
- CyA: `EngineHandles`/`UIHandles` tot; `ToggleCursorLock` registriert aber ungenutzt.
- Keine Tests für Semantik-/Runtime-Schicht des Input-Systems.

---

## 9. Architecture Refinement — priorisierte Roadmap

Priorisierung folgt STRATA (Korrektheit → Architektonische Integrität → Wartbarkeit → Performance → Entwicklungsgeschwindigkeit).

### Phase 1 — Korrektheit (Blocker für jede weitere Arbeit)

1. **Commit-Timing definieren:** previous-Snapshot zu PreTick-Beginn (oder Commit in PostTick), damit Edges während des Tick lesbar bleiben; Semantik in `IInputManager` dokumentieren. (K1)
2. **Lookup-Policy vereinheitlichen:** `GetMap/GetAction` liefern `null` (Guards werden real) *oder* Interfaces als throwing deklarieren und Guards löschen; Facade-Queries auf unbekannte Handles liefern `false/0`, nicht Exceptions. (K3)
3. **Facade-Cache-Invalidierung:** Registry-Generation-Counter, den `ResolveAction` prüft; oder Actions im Registry keyed by Handle und Cache löschen. (K4)
4. **Eine Zeitbasis:** delta einmal klampfen, geklammertes delta für Hold *und* Timestamps. (K5)
5. **Validierter Indexraum:** Enum→dense-Index einmal gemappt; `InputToken.Code` und Bitmask-Shifts über gemeinsamen Guard. (K6)
6. **`EvaluateButtons`:** alle Bindings durchlaufen, Flags akkumulieren. (K8)
7. **Stick-Deadzone:** nur Caller-Threshold, `deadzone>=1`/negativ ablehnen, Output auf Unit-Magnitude klampfen. (K7)
8. **Mouse-Delta-Reset:** native Reset real verdrahten (platform-thread-safe, z. B. via Device-Queue) und `WindowModeDeltaControl` **vor** `InputManager` registrieren bzw. Mode-Check an den PreTick-Kopf legen. (T5, §5.9)
9. **Sink-Fallback entfernen:** `Initialize` wirft, wenn Threading/Dispatcher unbound; Threading-Context mandatory machen (T1, T2).
10. **Transport-Policy:** bounded Channel mit explizitem Drop/Coalesce-Policy, Write-Ergebnis propagieren, Wake für Window-Config-Messages. (T6)
11. **Dispose idempotent** + State-Reset + Bindings-Clear. (L4, L5)

### Phase 2 — Architektonische Integrität

12. **Namespace-Konkordanz überall** (H1) inkl. Fix `Internal .Input.Backend` und Move von `IInputBackend` nach `TKingEngine.Infrastructure.Input.Backend`; `InputDeviceType` → `Modules.Input.Device.Type`; `Map`→`ActionMap` vereinheitlichen; API-Handle-Ordner/Namespace und Terminologie „map set“ konsistentieren.
13. **Backend-Ownership:** Backend erzeugt Devices einmal, besitzt und disposed sie; `GetDevices()` cached; Factory gibt echtes `IReadOnlyList`. (L1)
14. **Downcast entfernen:** `IWindowInputContext` mit typisiertem provider-neutralen Accessor erweitern oder Context über Provider-Factory resolve; zwei SilkNet-Context-Wrapper zu einem zusammenführen. (P3, P6)
15. **Registration-Lifecycle:** `DestroyMap`/`UnregisterAction`, `RemoveMapSet`/`ClearActiveMapSet` (optional Stack), Whitelist-/SortedMaps-Removal, Manager-Teardown bei Dispose. (L2, L3, A1)
16. **Chord-API explizit:** `AddKey(primary, params modifiers)` + `AddChord`, Duplikat-Rejektion, OR-Semantik dokumentieren; Deadzone-Parameter durch die ganze AddAxis-Kette; Stick-APIs public machen. (K9, A2)
17. **API entkoppeln:** `WindowId` aus `IInput` entfernen; Registration als separater Contract (kein self-returning `Register`); Threading-Contract public dokumentieren. (A3, A4, T3)
18. **Composition-Contracts assembly-neutral** (siehe §7.3) — erfordert Regel-Änderung + Typ-Moves.
19. **UI-Input-Contract entscheiden:** entweder Engine-Input → ImGui-IO via dediziertem Contract (Game→Render-Snapshot), oder `IUI` als read-only Diagnostic dokumentieren und Kopplung aus `GameContext` nehmen. (§4)
20. **Cursor-Confinement:** real implementieren oder Capability/State-Branch entfernen. (§4)
21. **Eine `InputConfig`** (Module-owned), Policy im `Configure` konsultieren; Options-Typ löschen oder zum einzigen machen. (H2)

### Phase 3 — Wartbarkeit / Erweiterbarkeit

22. **Plattform-Abdeckung:** KeyCode erweitern (append-only: Super, Menu, F13-F25, KeypadEqual, World1/2, Unknown), Converter ergänzen, unmapped Conversions einmal pro Value loggen; Modifier-State-Query (`ModifierKeys`-Flags). (P1)
23. **Gamepad-Modell:** Device-Identity/Index, Hotplug via `ConnectionChanged`, ein Device pro natives Gerät, analoge Events statt Poll-Index, public Trigger-Threshold/Deadzone, Trigger-ButtonName-Mapping, float/double sauber trennen. (P2)
24. **Capabilities:** Char/Text-Input (`PlatformInputEventKind.Char` + segregated Interface), Key-Repeat, Touch/Pointer, `SetCursorPosition`. (P5)
25. **Analyzer-Konsolidierung:** Keyboard/Mouse/Gamepad-Temporal-Logik in einen gemeinsamen Tracker. (H4-H5 Kontext)
26. **Dead-Code-Cleanup** (H3) inkl. CyA-Scaffolding und `CameraInputConfiguration` (wire or remove).
27. **Doc-Fixes:** PreTick-Pipeline, Nullability, Lifecycle-Kommentare, malformed XML, Log-Messages, Validation-Messages. (H4, H5)

### Phase 4 — Keeper (parallel zu Phase 2)

28. Keeper-Scope auf alle Assemblys; Concordance-, Containment-, Backend-Service- und Role-Check-Regeln implementieren; Provider aus Assembly; Analyzer-Selbsttests für die neuen Regeln. (§7.3)

### Phase 5 — Tests

29. Semantik-Layer: Chord-Rollen, Duplikate, Action-Type-Transitions, Whitelist-Switching, Lookup-Contracts, Cache-Invalidation, Deadzone-Propagation.
30. Pipeline: Poll-before-Drain-Ordering, Commit-vs-Tick, Low-FPS-LongPress, Index-Validierung, Dispose-Idempotenz.
31. Threading: negative Assertions für Platform/Game/Facade-Rollen.

---

## 10. Fazit

- **Modell:** tragfähig und im Kern korrekt implementiert (event-driven Platform→Game-Hand-off, rollenbasierte Threading-Affinity, saubere Modul-Lifecycle, CyA-konforme API-Nutzung).
- **Verhalten:** Die zehn Korrektheitsdefekte (K1-K9, T5) sind real und mehrheitlich durch kleine, gezielte Änderungen behebbar; sie sind die Voraussetzung für jede Refinement-Stufe.
- **Verträge:** Null-vs-Throw-Inkonsistenz, unvalidierte Handles/Indexräume, create-only-Registration und positional Chords sind die größten API-Risiken.
- **Keeper:** Muss angepasst (Scope + Provider-Identität), erweitert (Concordance + Backend-Service) und neu definiert (Input-Containment + Role-Check) werden — die bestehende Regelmenge beschreibt das Input-System derzeit nicht und kann die reale Drift nicht sehen.
- **Keine unbeabsichtigte Funktionsverlust-Risk:** Alle Empfehlungen sind additive oder korrigierende Umbauten; die Consumption-Mechanismik (K2) ist als Entscheidungspunkt dokumentiert, nicht als stiller Removal.

---

## Anhang — Detailbefunde (gleicher Ordner)

| Datei | Scope |
|---|---|
| [[Audit API Layer]] | Öffentliche API, Handles, Enums, Docs |
| [[Audit Input Runtime]] | Manager/Device/State/Analyzer/Config, Frame-Pipeline |
| [[Audit Input Semantic]] | Registry/ActionMap/Action/Bindings/Chords/Facade |
| [[Audit Internal und SilkNet]] | Internal-Sinks, Backend-Abstraktion, SilkNet-Integration |
| [[Audit Cross-Module Wiring]] | Cross-Module (Window/Cursor/UI), Threading, Bootstrap, Disposal |
| [[Audit Keeper und CyA]] | Keeper-Regeln, Enforcement, CyA-Consumption |
