```mermaid
graph LR

%% ════════════════════════════════════════════════════════════
%% DEVICES
%% ════════════════════════════════════════════════════════════

subgraph DEVICES[Device Layer]

    DEVICE[InputDevice]
    KEYBOARD[Keyboard]
    MOUSE[Mouse]
    GAMEPAD[Gamepad]

end

DEVICE --> KEYBOARD
DEVICE --> MOUSE
DEVICE --> GAMEPAD

%% ════════════════════════════════════════════════════════════
%% RAW STATE
%% ════════════════════════════════════════════════════════════

subgraph STATE[Raw Input State]

    INPUTSTATE[InputState]

end

KEYBOARD --> INPUTSTATE
MOUSE --> INPUTSTATE
GAMEPAD --> INPUTSTATE

%% ════════════════════════════════════════════════════════════
%% ANALYSIS
%% ════════════════════════════════════════════════════════════

subgraph ANALYSIS[Analysis Layer]

    ANALYZER[InputAnalyzer]
    TOKENS[Input Tokens / Chords / Constants]

end

INPUTSTATE --> ANALYZER
TOKENS --> ANALYZER

%% ════════════════════════════════════════════════════════════
%% ACTION EVALUATION
%% ════════════════════════════════════════════════════════════

subgraph ACTIONS[Action Evaluation]

    REGISTRY[InputRegistry]
    MAP[InputActionMap]
    ACTION[InputAction]

end

ANALYZER --> REGISTRY
REGISTRY --> MAP
MAP --> ACTION

%% ════════════════════════════════════════════════════════════
%% OUTPUT QUERY LAYER
%% ════════════════════════════════════════════════════════════

subgraph QUERY[Gameplay Query Layer]

    INPUTAPI[IInput API]
    HANDLE[InputActionHandle]

end

ACTION --> INPUTAPI
HANDLE --> INPUTAPI
```