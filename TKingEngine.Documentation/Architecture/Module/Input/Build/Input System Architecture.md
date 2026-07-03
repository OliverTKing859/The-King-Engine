```mermaid
graph TB

%% ═══════════════════════════════════════════════
%% 🧠 ENGINE ORCHESTRATION
%% ═══════════════════════════════════════════════

subgraph L0["🧠 Engine / Orchestration Layer"]

    ENGINE["Engine Core"]
    MODULE["InputModule / EngineBootstrap"]

end

ENGINE --> MODULE

%% ═══════════════════════════════════════════════
%% ⚙️ INPUT CORE SYSTEM
%% ═══════════════════════════════════════════════

subgraph L1["⚙️ Input Core Layer"]

    MANAGER["InputManager<br/>Frame Lifecycle + Execution"]
    REGISTRY["InputRegistry<br/>Action Graph + Evaluation Order"]
    CONTEXT["InputContextManager<br/>Context Switching"]
    QUERY["InputQueryService<br/>IInput Facade"]

end

MODULE --> MANAGER
MODULE --> REGISTRY
MODULE --> CONTEXT
MODULE --> QUERY

%% Core execution flow
MANAGER --> REGISTRY
MANAGER --> CONTEXT

%% Query layer access
QUERY --> REGISTRY
QUERY --> CONTEXT

%% ═══════════════════════════════════════════════
%% 🎮 CONTEXT LAYER
%% ═══════════════════════════════════════════════

subgraph L2["🎮 Context Layer"]

    CTX["InputContext"]
    CTX_HANDLE["InputContextHandle"]

end

CONTEXT --> CTX
CONTEXT --> REGISTRY

%% ═══════════════════════════════════════════════
%% 🎯 ACTION SYSTEM
%% ═══════════════════════════════════════════════

subgraph L3["🎯 Action System"]

    MAP["InputActionMap"]
    ACTION["InputAction"]
    HANDLE["InputActionHandle"]

end

REGISTRY --> MAP
MAP --> ACTION
HANDLE --> QUERY

%% ═══════════════════════════════════════════════
%% 🎛️ BINDING + ANALYSIS LAYER
%% ═══════════════════════════════════════════════

subgraph L4["🎛️ Binding + Analysis Layer"]

    BINDING["IInputBinding"]
    ANALYZER["InputAnalyzer"]
    STATE["InputState"]

end

MANAGER --> ANALYZER
MANAGER --> STATE
MANAGER --> MAP
ACTION --> BINDING
```