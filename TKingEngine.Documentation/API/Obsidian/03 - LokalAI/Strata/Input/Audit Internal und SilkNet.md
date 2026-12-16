# TKE Input System Audit — Platform Abstraction & SilkNet Integration

Repo root: `C:\Users\OliverTKing\source\repos\The-King-Engine`
Scope: `TKingEngine.Internal/Input/**`, `TKingEngine.Internal/Window/InputContext/**`, `TKingEngine.Infrastructure/Input/**`, `TKingEngine.Infrastructure/Window/Integration/SilkNet/Input/**`.
All claims below are based on the files read in full; supporting call sites outside the scope are cited where needed.

## Inventory

| Name | Path | Kind | Responsibility |
|---|---|---|---|
| `InputConfig` | `TKingEngine.Internal/Input/Config/InputConfig.cs` (lines 12–23) | `internal sealed class` | Startup flags for device creation: `EnableKeyboard` (true), `EnableMouse` (true), `EnableGamepad` (false). Namespace `TKingEngine.Internal.Input.Backend.Config` (line 1) does not match the folder. |
| `InputSettings` | `TKingEngine.Internal/Input/Settings/InputSettings.cs` (line 11) | `internal sealed record(string Provider)` | Technology-neutral provider identifier used for backend selection. |
| `IInputDeviceCycle` | `TKingEngine.Internal/Input/Device/IInputDeviceCycle.cs` (lines 44–72) | `internal interface : IDisposable` | Device contract: `Name`, `IsConnected`, `Initialize`, `RegisterEvents(IInputSink)`, `UnregisterEvents`, `Poll`. Namespace `…Input.Backend.Device` (line 3) ≠ folder `Input/Device`. |
| `IInputSink` | `TKingEngine.Internal/Input/Sink/IInputSink.cs` (lines 48–53) | `internal interface` | Composite sink: `IKeyboardSink`, `IMouseSink`, `IGamepadSink`, `IAxisSink`. |
| `PlatformInputEvent` / `PlatformInputEventKind` | `TKingEngine.Internal/Input/Sink/PlatformInputEvent.cs` (lines 10–31) | `internal readonly record struct` + enum | Neutral Platform→Game event payload (Kind, KeyCode, MouseButton, GamepadButton, GamepadAxis, AxisValue, Position, Delta). |
| `IKeyboardSink` | `TKingEngine.Internal/Input/Sink/Keyboard/IKeyboardSink.cs` (lines 19–30) | `internal interface` | `OnKeyDown(KeyCode)`, `OnKeyUp(KeyCode)`. |
| `IMouseSink` | `TKingEngine.Internal/Input/Sink/Mouse/IMouseSink.cs` (lines 26–50) | `internal interface` | `OnMouseMove(position, delta)`, `OnMouseButtonDown/Up`, `OnScroll(delta)`. |
| `IGamepadSink` | `TKingEngine.Internal/Input/Sink/Gamepad/IGamepadSink.cs` (lines 20–31) | `internal interface` | `OnGamepadButtonDown/Up(GamepadButton)`. |
| `IAxisSink` | `TKingEngine.Internal/Input/Sink/Axis/IAxisSink.cs` (lines 12–18) | `internal interface` | `OnGamepadAxis(GamepadAxis, double)`. |
| `IMouseDeltaReset` | `TKingEngine.Internal/Input/IMouseDeltaReset.cs` (lines 7–11) | `internal interface` | `MouseResetDelta()` — reset accumulated mouse delta. |
| `IWindowInputContext` | `TKingEngine.Internal/Window/InputContext/IWindowInputContext.cs` (lines 19–21) | `internal interface` (empty marker) | Backend-agnostic window input context handle. Namespace `TKingEngine.Internal.Window.Context.InputContext` (line 1) ≠ folder `Window/InputContext`. |
| `IInputBackend` | `TKingEngine.Infrastructure/Input/Backend/IInputBackend.cs` (lines 41–70) | `internal interface : IDisposable` | `Initialize()`, `GetDevices()`, `GetMouseResetDelta()`. Declared in namespace `TKingEngine.Internal .Input.Backend` (line 6) although the file lives in the Infrastructure project. |
| `InputBackendContext` | `TKingEngine.Infrastructure/Input/Backend/Context/InputBackendContext.cs` (lines 30–61) | `internal sealed class` | Deferred construction bag: `WindowInputContext`, `DeviceConfig`; null-guards both (lines 55–56). |
| `IInputBackendResolver` | `TKingEngine.Infrastructure/Input/Backend/Resolver/IInputBackendResolver.cs` (lines 26–34) | `internal interface` | `Resolve(InputSettings)`. |
| `InputBackendResolver` | `TKingEngine.Infrastructure/Input/Backend/Resolver/InputBackendResolver.cs` (lines 46–146) | `internal sealed class` | Switch on `settings.Provider` string: `"SilkNet"` → `SilkNetInputBackend`; otherwise `NotSupportedException` (lines 100–109, 130–145). |
| `IInputBackendServices` | `TKingEngine.Infrastructure/Input/Backend/Services/IInputBackendServices.cs` (lines 27–42) | `internal interface` + `[ModuleServiceContract("Engine","Input")]` | `CreateResolver(IWindowInputContext, InputConfig, ILogger)`. |
| `InputBackendServices` | `TKingEngine.Infrastructure/Input/Backend/Services/InputBackendServices.cs` (lines 35–64) | `internal sealed class` | Builds `InputBackendContext` and returns a new `InputBackendResolver`. |
| `ConverterBuilder` | `TKingEngine.Infrastructure/Input/Backend/Converter/Helper/ConverterBuilder.cs` (lines 9–37) | `internal class` (static helper) | Builds `FrozenDictionary` from `(key,value)` mappings. |
| `SilkNetInputBackend` | `TKingEngine.Infrastructure/Input/Integration/SilkNet/SilkNetInputBackend.cs` (lines 48–155) | `internal sealed class : IInputBackend` | Deferred `SilkNetInputContext` creation in `Initialize` (98–104); device creation in `GetDevices` (108–119); `GetMouseResetDelta()` returns `null` (125–126); `Dispose` only clears the context reference (144–154). |
| `SilkNetInputContext` | `TKingEngine.Infrastructure/Input/Integration/SilkNet/SilkNetInputContext.cs` (lines 36–70) | `internal sealed class` | Downcasts `IWindowInputContext` to `SilkNetWindowInputContext` (line 63) and exposes `Native` (`Silk.NET.Input.IInputContext`) + `Config`. |
| `SilkNetInputDevice` | `TKingEngine.Infrastructure/Input/Integration/SilkNet/Devices/SilkNetInputDevice.cs` (lines 48–198) | `internal abstract class` | Shared sink binding with `TryRegister`/`TryUnregister` guards (109–159); `Dispose` calls `UnregisterEvents` (187–197). |
| `SilkNetInputDeviceFactory` | `TKingEngine.Infrastructure/Input/Integration/SilkNet/Devices/SilkNetInputDeviceFactory.cs` (lines 53–161) | `internal sealed class` | Creates keyboard, mouse, gamepad in that order according to `Config` flags (120–157); does not initialize/register/dispose. |
| `SilkNetKeyboardDevice` | `…/Devices/Keyboard/SilkNetKeyboardDevice.cs` (lines 48–206) | `internal sealed class` | Uses `Keyboards[0]` (85–87); event-driven `KeyDown/KeyUp` (134–135, 154–155); `Poll()` is a no-op (168). |
| `SilkNetMouseDevice` | `…/Devices/Mouse/SilkNetMouseDevice.cs` (lines 64–332) | `internal sealed class : SilkNetInputDevice, IMouseDeltaReset` | Uses `Mice[0]` (114–116); event-driven move/button/scroll (165–168); delta computation with `_lastPosition`, `_hasInitialPosition`, `_skipNextDelta` (243–299); `MouseResetDelta()` (323–330). |
| `SilkNetGamepadDevice` | `…/Devices/Gamepad/SilkNetGamepadDevice.cs` (lines 63–371) | `internal sealed class` | Uses `Gamepads[0]` (129–131); event-driven digital buttons (178–179); polled sticks/triggers with epsilon 0.001 (212–298); synthesized digital triggers via `TriggerThreshold` (311–335). |
| `SilkNetKeyConverter` | `…/Converter/Keyboard/SilkNetKeyConverter.cs` (lines 25–178) | `internal static class` | Frozen `Key → KeyCode` map (31–32), `TryConvert` (46–47), mapping list (59–177). |
| `SilkNetMouseConverter` | `…/Converter/Mouse/SilkNetMouseConverter.cs` (lines 24–78) | `internal static class` | Frozen `SilkMouseButton → MouseButton` map (30–31, 60–76). |
| `SilkNetGamepadConverter` | `…/Converter/Gamepad/SilkNetGamepadConverter.cs` (lines 24–89) | `internal static class` | Frozen `ButtonName → GamepadButton` map (30–31, 61–87); `Home → Guide` (86). |
| `SilkNetWindowInputContext` | `TKingEngine.Infrastructure/Window/Integration/SilkNet/Input/SilkNetWindowInputContext.cs` (lines 19–38) | `internal sealed class : IWindowInputContext` | Wraps native `Silk.NET.Input.IInputContext` (`Native`, line 25); created in `SilkNetWindowDevice.OnWindowLoad` (`SilkNetWindowDevice.cs:234`). |

Supporting types outside the audited scope, needed for the flow: `PlatformInputEventSink` (`TKingEngine.Modules/Input/Device/PlatformInputEventSink.cs`), `InputManager` (`…/Manager/InputManager.cs`), `InputDeviceManager` (`…/Device/InputDeviceManager.cs`), `InputModule` (`…/InputModule.cs`), `InputFacade` (`…/Facade/InputFacade.cs`), `EngineLoop`/`GameThreadRuntime` (`TKingEngine.Core/Loop/*`), `BootstrapConfigResolver` (`TKingEngine.Root/Bootstrap/BootstrapConfigResolver.cs`).

## Flow

1. **Native context creation.** `SilkNetWindowDevice` constructor subscribes window events (`SilkNetWindowDevice.cs:138–143`). During Silk.NET's `Load` callback, `OnWindowLoad` creates the native input context: `_inputContext = new SilkNetWindowInputContext(_window.CreateInput())` (line 234). `GetInput()` throws before load (lines 220–223).
2. **Backend activation.** `EngineBootstrap` runs `orchestrator.RunActivatePhase()` inside the platform `Loaded` callback (`EngineBootstrap.cs:396–401`), so the window input context already exists. `InputModule.Activate` (`InputModule.cs:463–494`) gets `IWindowInputContext` from window services, builds a resolver via `InputBackendServices.CreateResolver`, resolves by provider string (`InputBackendResolver.cs:100–109`), calls `Initialize()` (creates `SilkNetInputContext`, which downcasts to `SilkNetWindowInputContext` and reads `Native`), then `GetDevices()` (factory) and `Facade.BindNativeMouseDeltaReset(() => _inputBackend.GetMouseResetDelta()?.MouseResetDelta())` (line 487).
3. **Sink selection.** `InputManager.Initialize` (`InputManager.cs:142–149`) picks `PlatformInputEventSink` when both threading context and dispatcher are bound (bound earlier in `EngineBootstrap.cs:216`), otherwise falls back to `InputState` directly.
4. **Callback → event conversion (thread).** Silk.NET raises `IKeyboard.KeyDown/KeyUp`, `IMouse.MouseMove/MouseDown/MouseUp/Scroll`, `IGamepad.ButtonDown/ButtonUp` while pumping window events inside `_window.Run()` (`EngineLoop.cs:301–312`, thread named "TKE Platform Thread", role `Platform`; device side `SilkNetWindowDevice.cs:157–168`). Device handlers convert via the frozen converters and call the sink. `PlatformInputEventSink.Post` asserts `ThreadRole.Platform` (`PlatformInputEventSink.cs:41–49`) and writes into `GameThreadRuntime.PostInputEvent`, which requires the Platform role and uses a `Channel` writer (`GameThreadRuntime.cs:211–227`).
5. **Game-thread application.** `GameThreadRuntime.DrainInputMessages` (`GameThreadRuntime.cs:431–439`) reads the channel on the Game thread and calls `InputManager.ApplyPlatformInputEvent` (`InputManager.cs:177–213`), which asserts `ThreadRole.Game` and dispatches by `PlatformInputEventKind` into `InputState`.
6. **Polling (per device).** Keyboard and mouse are purely event-driven (`Poll()` no-ops: `SilkNetKeyboardDevice.cs:168`, `SilkNetMouseDevice.cs:203`). The gamepad is hybrid: digital buttons via events, analog sticks/triggers via `Poll()` (`SilkNetGamepadDevice.cs:212–298`). Polling is driven from the platform update callback: `EngineLoop.OnUpdate` calls `_window.PollPlatformInput()` (`EngineLoop.cs:524`) → `WindowLoopAdapter.PollPlatformInput` (`EngineBootstrap.cs:580–581`) → `InputModule.PollPlatformDevices` (568–569) → `InputManager.PollPlatformDevices` (171–175, asserts Platform role) → `InputDeviceManager.Poll` (199–208).
7. **Mouse delta reset.** `InputFacade.MouseDeltaControl` (`InputFacade.cs:278–283`) requires the Game thread, resets `MouseState` delta, then invokes the bound native reset callback — which is always a no-op because `SilkNetInputBackend.GetMouseResetDelta()` returns `null` (`SilkNetInputBackend.cs:125–126`). Triggered by `WindowModeDeltaControl.PreTick` on cursor-mode change (`InputModule.cs:522–548`). `InputDeviceManager` separately auto-detects `IMouseDeltaReset` among devices (`InputDeviceManager.cs:244`) but never uses `_deltaControl`.
8. **Teardown.** `EngineBootstrap` dispose path → `orchestrator.RunDisposedPhase()` (`EngineBootstrap.cs:426`) → `InputModule.Disposed` (574–592): `Manager.Dispose()` → `InputDeviceManager.Dispose` (335–371) disposes each device (each device's `Dispose` → `UnregisterEvents` → `-=` handlers, `SilkNetInputDevice.cs:187–197`), then `_inputBackend.Dispose()` clears the context reference only (144–154). The native `IInputContext` is disposed by `_window.Dispose()` (`SilkNetWindowDevice.cs:287–298`).

## Issues

### Major

**M1 — `IInputBackend` lives in the Infrastructure project but declares an `Internal` namespace, with a stray space**
`TKingEngine.Infrastructure/Input/Backend/IInputBackend.cs:6` declares `namespace TKingEngine.Internal .Input.Backend`. C# accepts the whitespace, so it compiles, but the assembly/namespace mismatch makes an Infrastructure contract look like an Internal contract (layering smell against the module-boundary rules), and the stray space is a typo. The same file's doc comment references `IInputMouseReset` (line 67), a type that does not exist anywhere in the repo.
Location: `TKingEngine.Infrastructure/Input/Backend/IInputBackend.cs:6,67`.

**M2 — Native mouse delta reset is never wired: `GetMouseResetDelta()` always returns `null`**
`SilkNetInputBackend.cs:125–126` returns `null` even though `SilkNetMouseDevice` implements `IMouseDeltaReset` (`SilkNetMouseDevice.cs:64–66,323–330`). `InputModule.cs:487` binds `() => _inputBackend.GetMouseResetDelta()?.MouseResetDelta()`, so `InputFacade.MouseDeltaControl` (`InputFacade.cs:278–283`) only resets module-side `MouseState` and never re-bases the device's `_lastPosition`/`_skipNextDelta`. The spike-suppression the device was designed for is therefore dead code in the real wiring path. `InputDeviceManager`'s auto-detected `_deltaControl` (`InputDeviceManager.cs:244,105`) is never consumed, and `AttachDeltaControl` (290–310) has no production caller.
Location: `SilkNetInputBackend.cs:125–126`, `TKingEngine.Modules/Input/InputModule.cs:487`, `TKingEngine.Modules/Input/Facade/InputFacade.cs:278–283`, `TKingEngine.Modules/Input/Device/InputDeviceManager.cs:244`.

**M3 — Provider abstraction is defeated by a hard downcast in `SilkNetInputContext`**
`SilkNetInputContext.cs:63` performs `(SilkNetWindowInputContext)windowInputContext`. The whole point of `IWindowInputContext` (`TKingEngine.Internal/Window/InputContext/IWindowInputContext.cs:19–21`, an empty marker) plus the string-keyed resolver (`InputBackendResolver.cs:100–109`) is to keep provider selection technology-neutral; any second provider would throw `InvalidCastException` here rather than a diagnostic error. There is no `TryGetNative`/generic accessor.
Location: `TKingEngine.Infrastructure/Input/Integration/SilkNet/SilkNetInputContext.cs:55–69`.

**M4 — `GetDevices()` creates a fresh device set on every call and the backend never owns/disposes devices**
`SilkNetInputBackend.cs:108–119` calls `_silkNetInputdeviceFactory.CreateDevices(...)` each time; the factory always instantiates new devices (`SilkNetInputDeviceFactory.cs:118–159`). There is no caching, so a second call yields a second set of Silk.NET device wrappers. `Dispose` (144–154) only nulls `_silkNetInputContext`; devices created but never attached to `InputDeviceManager` are never disposed, so their event subscriptions (`+=` in `RegisterEvents`) would leak against the native context. Ownership is split: backend creates, manager disposes, backend does not track.
Location: `SilkNetInputBackend.cs:108–119,144–154`, `SilkNetInputDeviceFactory.cs:114–160`.

**M5 — Mouse delta reset would be a cross-thread mutation if wired**
`InputFacade.MouseDeltaControl` requires the Game thread (`InputFacade.cs:280`), while `SilkNetMouseDevice.MouseResetDelta` mutates `_skipNextDelta`/`_lastPosition` (`SilkNetMouseDevice.cs:323–330`) which are read by `OnMouseMove` on the Platform thread (243–299). No lock, no volatile, no marshalling. Today the path is unreachable (M2), but the intended design is unsafe; the reset must be executed on the platform thread (e.g. queued as a platform-side command).
Location: `SilkNetMouseDevice.cs:323–330`, `TKingEngine.Modules/Input/Facade/InputFacade.cs:278–283`.

### Minor

**m1 — `_skipNextDelta` discards genuine movement**
`MouseResetDelta` sets both `_lastPosition` and `_skipNextDelta` (323–330). Because `_lastPosition` is already re-based, the delta of the next event is already correct; the extra flag additionally zeroes the next `OnMouseMove` delta (276–287). If no move event follows the reset, the flag stays set and the next *real* movement reports `(0,0)` — one event's movement is lost.
Location: `SilkNetMouseDevice.cs:276–287,323–330`.

**m2 — No gamepad hot-plug handling; `IsConnected` is frozen at construction**
`_gamepad` is captured once from `Gamepads[0]` (`SilkNetGamepadDevice.cs:129–131`) and `IsConnected` reflects only that (110). `IInputContext.ConnectionChanged` (Silk.NET 2.23, `Silk.NET.Input.Common.xml:1327`) is never subscribed, so a controller connected after `Activate` is never registered or polled. Same for keyboard/mouse (`SilkNetKeyboardDevice.cs:85–87`, `SilkNetMouseDevice.cs:114–116`).
Location: `SilkNetGamepadDevice.cs:129–131,110`.

**m3 — Only the first device of each type is used**
`Keyboards[0]`, `Mice[0]`, `Gamepads[0]` (`SilkNetKeyboardDevice.cs:85–87`, `SilkNetMouseDevice.cs:114–116`, `SilkNetGamepadDevice.cs:129–131`); the factory creates exactly one device per enabled type (`SilkNetInputDeviceFactory.cs:120–157`). Multiple controllers are silently ignored.

**m4 — Gamepad polling details: hardcoded epsilon, ignored deadzone, unused Silk events**
Change detection uses a hardcoded `0.001` per axis (`SilkNetGamepadDevice.cs:225,234,243,252,271,277`); Silk.NET exposes `IGamepad.Deadzone` (xml:1249) which is never used, and `ThumbstickMoved`/`TriggerMoved` events (xml:1270,1275) are never subscribed, so analog input depends entirely on poll cadence. Index assumptions `sticks[0]/sticks[1]` and `triggers[0]/triggers[1]` (223,265) assume left-then-right ordering without verifying `Thumbstick.Type`/`Trigger.Type`.
Location: `SilkNetGamepadDevice.cs:212–298`.

**m5 — Trigger/stick caches are not reset on unregister/re-register**
`_leftTriggerPressed`, `_rightTriggerPressed`, `_lastLX/_lastLY/_lastRX/_lastRY/_lastLeftTrigger/_lastRightTrigger` (77–95) survive `UnregisterEvents` (190–206). If a sink is detached while a trigger is held and a new sink is attached, the synthesized digital `ButtonUp` (311–335) and the first axis change can be suppressed because the cached state says "already reported".
Location: `SilkNetGamepadDevice.cs:77–95,190–206,311–335`.

**m6 — Keyboard converter coverage gap (unmapped keys)**
`SilkNetKeyConverter.GetMappings` (59–177) covers letters, number row, F1–F12, modifiers, navigation, specials, numpad and symbols. Silk.NET 2.23 `Key` additionally defines `Unknown`, `World1`, `World2`, `F13`–`F25`, `KeypadEqual`, `SuperLeft`, `SuperRight`, `Menu` (verified in `silk.net.input.common/2.23.0/lib/netstandard2.1/Silk.NET.Input.Common.xml:176,426,431,591–651,736,756,776,781`). Those events are silently dropped (`TryConvert` returns false → handler returns, `SilkNetKeyboardDevice.cs:180–181,197–198`). The engine enum `KeyCode` (`TKingEngine.API/Module/Input/Mapping/Keyboard/KeyCode.cs:15–278`) has no Windows/Super, Menu, F13+ or KeypadEqual members, so the gap cannot be closed in the converter alone.
Location: `SilkNetKeyConverter.cs:59–177`, `TKingEngine.API/Module/Input/Mapping/Keyboard/KeyCode.cs:15–278`.

**m7 — Mouse and gamepad converters are complete except `Unknown`**
`SilkMouseButton` values Left/Right/Middle/Button4–Button12 are all mapped (`SilkNetMouseConverter.cs:60–76`); only `MouseButton.Unknown` (xml:796) is unmapped. `ButtonName` in Silk.NET 2.23 is Unknown, A, B, X, Y, LeftBumper, RightBumper, Back, Start, Home, LeftStick, RightStick, DPadUp/Right/Down/Left (xml:7–87); all are mapped except `Unknown` (`SilkNetGamepadConverter.cs:61–87`). Analog triggers are intentionally not mapped as buttons because they are synthesized from polling (`SilkNetGamepadDevice.cs:283–296`).
Location: `SilkNetMouseConverter.cs:60–76`, `SilkNetGamepadConverter.cs:61–87`.

**m8 — `InputConfig` duplicated between Internal and Modules layers; the Modules copy is dead**
`TKingEngine.Internal/Input/Config/InputConfig.cs:12–23` (`sealed class`, `EnableGamepad = false`) is the type actually used by `InputModule` (`InputModule.cs:16,147,246`), `InputConfigurationService` (`…/Config/InputConfigurationService.cs:4,13,45–50`), `InputBackendContext`, the SilkNet context and factory. `TKingEngine.Modules/Input/Options/InputConfig.cs:4–11` is a second, semantically identical `sealed record` referenced only by tests (`TKingEngine.Test/Modules/Options/ModuleOptionsTests.cs:4,31`). Two config types for one concept violates the "no unnecessary abstractions" rule and invites drift.
Location: `TKingEngine.Modules/Input/Options/InputConfig.cs:4–11`, `TKingEngine.Internal/Input/Config/InputConfig.cs:12–23`.

**m9 — Resolver does not validate the logger; provider matching is case-sensitive**
`InputBackendResolver.cs:70–76` null-checks only `context`; a null `logger` produces `NullReferenceException` at the first `Debug` call (94–98). Provider selection is an ordinal string switch (100–102), while bootstrap's consistency check uses `StringComparison.OrdinalIgnoreCase` (`TKingEngine.Root/Bootstrap/BootstrapConfigResolver.cs:164–166`); a differently-cased provider that survives bootstrap would hit `ThrowUnsupportedSettings` (130–145).
Location: `InputBackendResolver.cs:70–76,100–109`.

**m10 — `ConverterBuilder` silently overwrites duplicate keys and is not sealed**
`ConverterBuilder.cs:26–36` assigns `dictionary[key] = value`, so a duplicated mapping is silently last-wins instead of failing fast; the class is `internal class` with only static members (line 9), so it is inheritable and instantiable for no reason.
Location: `ConverterBuilder.cs:9–36`.

**m11 — Device disposal is not idempotent and `Poll` is not disposal-guarded**
`SilkNetInputDevice.Dispose` (187–197) has no `_disposed` guard: repeated disposal logs repeatedly and leaves `Poll()`/`RegisterEvents()` callable after disposal (device-level guards exist only in `InputDeviceManager.Dispose`, `InputDeviceManager.cs:335–371`).
Location: `SilkNetInputDevice.cs:187–197`.

**m12 — Factory returns a mutable `List<T>` typed as `IReadOnlyList<T>`**
`SilkNetInputDeviceFactory.cs:118–159` returns the list itself; a consumer can cast it back to `List<IInputDeviceCycle>` and mutate the device set the manager owns (`InputDeviceManager.cs:241`).

**m13 — Native handle leaks upward through `RawMouse`**
`SilkNetMouseDevice.cs:89–90` exposes `Silk.NET.Input.IMouse` on an Infrastructure device type; nothing in the audited flow needs it, and it bypasses the abstraction boundary.

**m14 — Sink fallback mutates game state on the platform thread**
`InputManager.cs:144–146` uses `InputState` directly when threading/dispatcher are unbound. In that configuration Silk.NET callbacks write engine state on the platform thread while the game thread reads it — no synchronization. Acceptable for tests, unsafe if reached in production wiring.

**m15 — Gamepad numeric types: redundant casts and float/double mixing**
`TriggerThreshold` is `double` but initialized from `0.5f` (105); stick values are read as `float` and cast `(float)` before being passed to a `double` parameter (230,239,247,256), while trigger values are passed un-cast (274,280). Inconsistent and misleading about precision.
Location: `SilkNetGamepadDevice.cs:105,225–281`.

**m16 — Mouse initial-position logic is duplicated**
`Initialize` captures `_lastPosition` (136) but never sets `_hasInitialPosition`, and `OnMouseMove` re-captures the initial position and reports a zero delta anyway (251–268). Two mechanisms for one purpose; if `Initialize` is skipped the behaviour differs silently.
Location: `SilkNetMouseDevice.cs:136,251–268`.

### Info

**i1 — `PlatformInputEvent` defaults silently map unset fields**
`PlatformInputEvent.cs:10–18` gives `Key = default`, `MouseButton = default`, etc. `default(KeyCode)` is `A` and `default(MouseButton)` is `Left`, so a mis-populated event is applied as a real key/button rather than rejected. `InputManager.ApplyPlatformInputEvent` (177–213) does not validate field/Kind pairing.

**i2 — Stale or mismatched documentation**
- `InputBackendResolver.cs:23–31` claims selection "by matching the runtime type" and references `SilkNetInputSettings`, which does not exist (selection is a string switch, 100–102); commented-out SDL case at 105–106.
- `InputBackendContext.cs:13–21,44–49` documents a logger dependency that the class does not store (30–60).
- `IInputDeviceCycle.cs:67–71` documents a `sink` parameter for `Poll()` that has no parameter.
- `IWindowInputContext.cs:16` `<seealso cref="IWindowContext"/>` is not resolvable in that file (no using/namespace import).
- `SilkNetInputBackend.cs:80–81` lists constructor parameters in the opposite order from the signature (82–85); doc at 24–26/36–38 implies `GetDevices` creates the context.
- Namespace/folder mismatches: `Internal/Input/Config/InputConfig.cs:1`, `Internal/Input/Settings/InputSettings.cs:1`, `Internal/Input/Device/IInputDeviceCycle.cs:3`, `Internal/Window/InputContext/IWindowInputContext.cs:1`.

**i3 — Duplication between `SilkNetInputContext` and `SilkNetWindowInputContext`**
Both wrap the same native `Silk.NET.Input.IInputContext` (`SilkNetInputContext.cs:42,67`; `SilkNetWindowInputContext.cs:25`). The input-side wrapper adds only `InputConfig` plus a downcast; it holds no resources and is not disposable. The two-layer wrapper is redundant indirection over one native handle.
Location: `SilkNetInputContext.cs:36–70`, `SilkNetWindowInputContext.cs:19–38`.

**i4 — Native resource ownership is documented but implicit**
`SilkNetInputBackend.Dispose` deliberately does not dispose the native context (151–153); the window device relies on `_window.Dispose()` and explicitly avoids `Native.Dispose()` to dodge a native `ExecutionException` (documented at `SilkNetWindowDevice.cs:287–293`). Ownership is therefore "window owns input context", which is correct but nowhere enforced by a contract; the input backend keeps a reference to a handle whose lifetime it does not control.

**i5 — Disposal order is correct but asymmetric**
`InputModule.Disposed` (574–592) disposes devices first (unsubscribing handlers) and then the backend — the right order. However the backend's own device list is not tracked (M4), and `InputDeviceManager.Dispose` swallows per-device exceptions (346–361), so a failed `UnregisterEvents` leaves a live Silk.NET subscription while shutdown proceeds.

## Recommendations

**Fix the `IInputBackend` namespace.** Move the declaration to `namespace TKingEngine.Infrastructure.Input.Backend` (removing the stray space at `IInputBackend.cs:6`) and update the `using` sites (`InputBackendResolver.cs:7`, `SilkNetInputBackend.cs:8`, `InputModule.cs:15`, `IInputBackendResolver.cs:1`). Keep Internal contracts in Internal assemblies and Infrastructure contracts in Infrastructure assemblies.

**Make mouse delta reset real and thread-safe.** Either return the device's `IMouseDeltaReset` from `SilkNetInputBackend.GetMouseResetDelta()` and execute the reset on the platform thread (queued platform command, mirroring the window-command pump), or delete `IMouseDeltaReset`/`GetMouseResetDelta`/`AttachDeltaControl` as unused surface. Do not keep a Game-thread call path that mutates platform-thread device state.

**Remove the downcast.** Give `IWindowInputContext` a provider-neutral accessor (e.g. `bool TryGetNative(out object native)` or a generic `TNative` marker per provider) and let `SilkNetInputContext` fail with a clear diagnostic instead of `InvalidCastException`; alternatively let the resolver hand the backend a concrete SilkNet context so the abstraction boundary is not crossed inside the device layer.

**Give the backend device ownership.** Cache the created device list in `SilkNetInputBackend`, make `GetDevices()` idempotent, and dispose devices in `Dispose()` (or explicitly document that the consumer owns them and never call `GetDevices()` twice). Return `List.AsReadOnly()`.

**Collapse the two SilkNet context wrappers.** Keep `SilkNetWindowInputContext` as the single native handle holder and let the input backend read config from `InputBackendContext` directly, eliminating `SilkNetInputContext`.

**Support device hot-plug and multiple devices.** Subscribe `IInputContext.ConnectionChanged`, create one device per `Keyboards`/`Mice`/`Gamepads` entry, and make `IsConnected` reflect live state; keep device identity in `Name` (already Silk.NET-backed).

**Use Silk.NET's analog events and deadzone.** Prefer `ThumbstickMoved`/`TriggerMoved` (or read `IGamepad.Deadzone`) instead of a hardcoded `0.001` epsilon; validate stick/trigger identity rather than index order; reset cached axis/trigger state in `UnregisterEvents`.

**Extend `KeyCode` and the keyboard map.** Add Windows/Super, Menu, F13–F25, KeypadEqual (and an `Unknown` sentinel) so previously dropped keys become observable; enum-value stability must be preserved by appending new members only.

**Deduplicate `InputConfig`.** Delete `TKingEngine.Modules/Input/Options/InputConfig.cs` and point the test at the Internal type, or promote a single owned config type; keep one definition per concept.

**Harden the resolver and converter builder.** Null-check the logger, normalize provider casing before the switch, seal `ConverterBuilder`, and fail on duplicate mapping keys instead of last-wins.

**Add disposal guards.** `_disposed` flag in `SilkNetInputDevice`, `ObjectDisposedException.ThrowIf` in `Poll`/`RegisterEvents`, and log-and-rethrow (or aggregate) device disposal failures instead of swallowing them.

**Clean up documentation.** Correct resolver/context/device/interface doc comments, remove references to nonexistent types (`SilkNetInputSettings`, `IInputMouseReset`), and align namespaces with folders.

## Summary

The SilkNet integration is a clean event-driven pipeline: Silk.NET callbacks fire on the platform thread inside `_window.Run()`, are converted through frozen lookup tables into sink calls, wrapped as `PlatformInputEvent` by `PlatformInputEventSink`, queued through `GameThreadRuntime.PostInputEvent`, and applied on the game thread by `InputManager.ApplyPlatformInputEvent`. Keyboard and mouse are purely event-driven; the gamepad is hybrid (button events plus polled sticks/triggers with a synthesized digital threshold).

The main defects are wiring and ownership rather than the event model: `GetMouseResetDelta()` always returns `null`, so the mouse spike-suppression reset never reaches the device and the auto-detected device reset control is unused; `GetDevices()` creates a new device set per call and the backend never disposes devices; `SilkNetInputContext` hard-downcasts the abstract window context, defeating provider abstraction; `IInputBackend` sits in the Infrastructure assembly under an `Internal` namespace with a stray space; keyboard mapping drops Super/Menu/F13–F25/KeypadEqual because `KeyCode` lacks them; gamepad polling ignores Silk's deadzone and connection events and assumes index ordering; and `InputConfig` exists twice, with the Modules copy unused outside tests. Documentation is stale in several places (`SilkNetInputSettings`, `IInputMouseReset`, documented-but-absent logger/parameter).
