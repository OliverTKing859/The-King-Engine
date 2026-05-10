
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