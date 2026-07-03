```mermaid
graph LR

%% ═══════════════════════════════════════════════
%% 🎮 DEVICE LAYER
%% ═══════════════════════════════════════════════

subgraph L1["🎮 Device Layer"]

    DEVICE["InputDevice (Base)"]

    KEYBOARD["⌨️ Keyboard"]
    MOUSE["🖱️ Mouse"]
    GAMEPAD["🎮 Gamepad"]

end

DEVICE --> KEYBOARD
DEVICE --> MOUSE
DEVICE --> GAMEPAD

%% ═══════════════════════════════════════════════
%% 🧾 RAW STATE LAYER
%% ═══════════════════════════════════════════════

subgraph L2["🧾 Raw Input State"]

    STATE["InputState"]

end

KEYBOARD --> STATE
MOUSE --> STATE
GAMEPAD --> STATE

%% ═══════════════════════════════════════════════
%% 🧠 ANALYSIS LAYER
%% ═══════════════════════════════════════════════

subgraph L3["🧠 Analysis Layer"]

    ANALYZER["InputAnalyzer"]
    TOKENS["Tokens · Chords · Constants"]

end

STATE --> ANALYZER
TOKENS --> ANALYZER

%% ═══════════════════════════════════════════════
%% 🎯 ACTION SYSTEM
%% ═══════════════════════════════════════════════

subgraph L4["🎯 Action Layer"]

    REGISTRY["InputRegistry"]
    MAP["InputActionMap"]
    ACTION["InputAction"]

end

ANALYZER --> REGISTRY
REGISTRY --> MAP
MAP --> ACTION

%% ═══════════════════════════════════════════════
%% 🎮 GAMEPLAY QUERY LAYER
%% ═══════════════════════════════════════════════

subgraph L5["🎮 Gameplay Query Layer"]

    API["IInput API"]
    HANDLE["InputActionHandle"]

end

ACTION --> API
HANDLE --> API
```