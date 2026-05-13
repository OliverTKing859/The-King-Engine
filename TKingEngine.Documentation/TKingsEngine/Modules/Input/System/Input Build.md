
```mermaid
graph TB

    %% ════════════════════════════════════════════════════════════
    %% PLATFORM / OS LAYER
    %% ════════════════════════════════════════════════════════════

    OS{Operating System}

    OS --> SILK[Silk.NET]

    subgraph PLATFORM[Platform / Device Layer]

        SILK --> FACTORY[SilkNetInputFactory]

        FACTORY --> IDEVICE[InputDevice]

        IDEVICE --> KEYBOARD[Keyboard]
        IDEVICE --> MOUSE[Mouse]
        IDEVICE --> GAMEPAD[Gamepad]

        IDEVICE --> DEVICECONFIG[InputDeviceConfig]
        IDEVICE --> DEVICETYPE[InputDeviceType]

    end

    %% ════════════════════════════════════════════════════════════
    %% CONVERSION LAYER
    %% ════════════════════════════════════════════════════════════

    subgraph CONVERSION[Input Conversion Layer]

        KEYBOARD --> KEYCONVERTER[KeyConverter]
        MOUSE --> MOUSECONVERTER[MouseConverter]
        GAMEPAD --> GAMEPADCONVERTER[GamepadConverter]

    end

    %% ════════════════════════════════════════════════════════════
    %% RAW INPUT STATE
    %% ════════════════════════════════════════════════════════════

    subgraph STATE[Raw Input State Layer]

        IINPUTSINK[IInputSink]

        INPUTSTATE[InputState]

    end

    KEYCONVERTER --> INPUTSTATE
    MOUSECONVERTER --> INPUTSTATE
    GAMEPADCONVERTER --> INPUTSTATE

    IINPUTSINK --> INPUTSTATE

    %% ════════════════════════════════════════════════════════════
    %% ANALYZER
    %% ════════════════════════════════════════════════════════════

    subgraph ANALYZER[Input Analysis Layer]

        INPUTANALYZER[InputAnalyzer]

        INPUTTOKEN[InputToken]
        INPUTCHORD[InputChord]
        INPUTCONSTANT[InputConstant]

    end

    INPUTSTATE --> INPUTANALYZER

    INPUTTOKEN --> INPUTANALYZER
    INPUTCHORD --> INPUTANALYZER
    INPUTCONSTANT --> INPUTANALYZER

    %% ════════════════════════════════════════════════════════════
    %% BINDINGS
    %% ════════════════════════════════════════════════════════════

    subgraph BINDINGS[Binding Layer]

        KEYBINDING[KeyBinding]
        MOUSEBINDING[MouseBinding]
        GAMEPADBINDING[GamepadBinding]
        AXISBINDING[AxisBinding]

        IINPUTBINDING[IInputBinding]

    end

    KEYBINDING --> IINPUTBINDING
    MOUSEBINDING --> IINPUTBINDING
    GAMEPADBINDING --> IINPUTBINDING
    AXISBINDING --> IINPUTBINDING

    INPUTANALYZER --> IINPUTBINDING

    %% ════════════════════════════════════════════════════════════
    %% ACTION SYSTEM
    %% ════════════════════════════════════════════════════════════

    subgraph ACTIONS[Action Layer]

        IINPUTACTION[IInputAction]
        INPUTACTION[InputAction]

        IINPUTACTIONMAP[IInputActionMap]
        INPUTACTIONMAP[InputActionMap]

        IINPUTREGISTRY[IInputRegistry]
        INPUTREGISTRY[InputRegistry]

    end

    IINPUTBINDING --> INPUTACTION

    IINPUTACTION --> INPUTACTION
    INPUTACTION --> INPUTACTIONMAP

    IINPUTACTIONMAP --> INPUTACTIONMAP
    INPUTACTIONMAP --> INPUTREGISTRY

    IINPUTREGISTRY --> INPUTREGISTRY

    %% ════════════════════════════════════════════════════════════
    %% CONTEXT SYSTEM
    %% ════════════════════════════════════════════════════════════

    subgraph CONTEXTS[Context Layer]

        IINPUTCONTEXT[IInputContext]

        INPUTCONTEXT[InputContext]
        INPUTCONTEXTHANDLE[InputContextHandle]

    end

    IINPUTCONTEXT --> INPUTCONTEXT

    INPUTCONTEXTHANDLE --> INPUTCONTEXT
    INPUTCONTEXT --> INPUTREGISTRY

    %% ════════════════════════════════════════════════════════════
    %% INPUT MANAGER / FACADE
    %% ════════════════════════════════════════════════════════════

    subgraph MANAGER[Input Management Layer]

        IINPUT[IInput]

        INPUTMANAGER[InputManager]

        INPUTACTIONHANDLE[InputActionHandle]

    end

    INPUTREGISTRY --> INPUTMANAGER

    INPUTACTIONHANDLE --> INPUTMANAGER

    IINPUT --> INPUTMANAGER

    %% ════════════════════════════════════════════════════════════
    %% GAMEPLAY API
    %% ════════════════════════════════════════════════════════════

    subgraph GAMEPLAY[Gameplay Layer]

        BOOTSTRAPPER[Bootstrapper]

        GAMEINPUT[Gameplay Input]
        GAMEHANDLES[Gameplay Handles]
        GAMECONTEXTS[Gameplay Contexts]

    end

    INPUTMANAGER --> BOOTSTRAPPER

    BOOTSTRAPPER --> GAMEINPUT

    GAMEHANDLES --> GAMEINPUT
    GAMECONTEXTS --> GAMEINPUT
```

Phase 2

Extrahiere:

InputQueryService

Testen.

Commit.

Phase 3

Dokumentation neu schreiben.

Denn jetzt stimmt die Architektur.

---
---
---

Neuer Plan
Neue Klasse
InputContextManager

Diese Klasse bekommt:

private readonly InputRegistry registry;
private readonly ILogger logger;

und enthält:

RegisterContext
EnableContext
DisableContext
contexts Dictionary

Dann wird im Manager:

private readonly InputContextManager contextManager;

und nur noch delegiert:

public void EnableContext(InputContextHandle handle)
    => contextManager.EnableContext(handle);
Ergebnis

Sofort verschwinden aus dem Manager:

100+ Zeilen
Context Dictionary
Context Logik

UND:

Gameplay Context Layer wird unabhängig vom Input Pipeline Layer.

Das ist riesig.

2. Action Query API extrahieren

Das hier:

IsActionPressed
IsActionHeld
ResolveAction
Caches

ist eigentlich keine „Manager“-Logik.

Das ist:

Input Query Layer
Neue Klasse
InputActionResolver

oder

InputQueryService

enthält:

handleCache
stringCache
ResolveAction
Query Funktionen

Dann wird der Manager:

public bool IsActionPressed(InputActionHandle handle)
    => queryService.IsPressed(handle);
Danach bleibt im Manager nur noch:
- Devices
- Analyzer
- Registry Processing
- Lifecycle

UND DAS ist perfekt.

Dann ist der Manager wirklich nur noch:

INPUT PIPELINE COORDINATOR

Das willst du.

So sieht eine saubere Architektur aus
InputManager
 ├── DeviceSystem
 ├── InputAnalyzer
 ├── InputRegistry
 ├── InputContextManager
 └── InputQueryService

Und später eventuell:

InputRebindingService
InputSerializationService
InputReplayService
InputRecordingService

Jetzt bist du plötzlich auf Unreal/Unity Architektur-Level unterwegs.

Das WICHTIGSTE:

Du darfst jetzt NICHT anfangen:

20 Interfaces zu bauen
alles generisch zu machen
40 Abstractions zu erzeugen

Das ist der Anfängerfehler.

Du bist gerade an einem Punkt, wo du lernen musst:

„Was ist eine echte Verantwortungsgrenze?“

Und die erkennst du mittlerweile ziemlich gut.

---

---

---
