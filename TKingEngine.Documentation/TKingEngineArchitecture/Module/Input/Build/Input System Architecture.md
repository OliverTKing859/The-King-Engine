```mermaid
graph TB

%% ════════════════════════════════════════════════════════════
%% ENGINE LIFECYCLE / ORCHESTRATION
%% ════════════════════════════════════════════════════════════

subgraph ORCHESTRATION[Engine / Module Layer]

    ENGINE[Engine Core]
    INPUTMODULE[InputModule / EngineOrchestrator]

    ENGINE --> INPUTMODULE
end

%% ════════════════════════════════════════════════════════════
%% INPUT SYSTEM CORE
%% ════════════════════════════════════════════════════════════

subgraph CORE[Input Core Layer]

    INPUTMANAGER[InputManager<br/>Lifecycle + Frame Execution]
    INPUTREGISTRY[InputRegistry<br/>Action Graph + Evaluation Order]
    CONTEXTMANAGER[InputContextManager<br/>Context Activation]
    QUERY[InputQueryService<br/>IInput Facade]

end

INPUTMODULE --> INPUTMANAGER
INPUTMODULE --> INPUTREGISTRY
INPUTMODULE --> CONTEXTMANAGER
INPUTMODULE --> QUERY

%% Query facade uses registry + context
QUERY --> INPUTREGISTRY
QUERY --> CONTEXTMANAGER

%% Manager drives execution
INPUTMANAGER --> INPUTREGISTRY

%% ════════════════════════════════════════════════════════════
%% CONTEXT SYSTEM
%% ════════════════════════════════════════════════════════════

subgraph CONTEXT_LAYER[Context Layer]

    INPUT_CONTEXT[InputContext]
    CONTEXTHANDLE[InputContextHandle]

end

CONTEXTMANAGER --> INPUT_CONTEXT
CONTEXTMANAGER --> INPUTREGISTRY

%% ════════════════════════════════════════════════════════════
%% ACTION SYSTEM
%% ════════════════════════════════════════════════════════════

subgraph ACTIONSYSTEM[Action System]

    ACTIONMAP[InputActionMap]
    ACTION[InputAction]
    ACTIONHANDLE[InputActionHandle]

end

INPUTREGISTRY --> ACTIONMAP
ACTIONMAP --> ACTION
ACTIONHANDLE --> QUERY

%% ════════════════════════════════════════════════════════════
%% BINDING / ANALYSIS
%% ════════════════════════════════════════════════════════════

subgraph BINDING_LAYER[Binding + Analysis Layer]

    INPUT_BINDING[IInputBinding]
    ANALYZER[InputAnalyzer]
    STATE[InputState]

end

ACTION --> INPUT_BINDING
INPUTMANAGER --> ANALYZER
INPUTMANAGER --> STATE
INPUTMANAGER --> ACTIONMAP
```