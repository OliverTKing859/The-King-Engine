# TKingEngine – Execute Model Specification (v1.0)

## Overview

The Execute Model defines the exact order and rules in which the TKingEngine processes all engine and game systems.

It is the deterministic execution contract of the engine.

---

# 1. Engine Bootstrap Execute Flow

```mermaid
graph TD
    A[Engine Start] --> B[EngineOrchestrator.Build]
    B --> C[Build Phase]
    C --> D[Wire Phase]
    D --> E[Validate Phase]
    E --> F[Window Creation]
    F --> G[Window.Manager.Loaded]
    G --> H[Activate Phase]
    H --> I[Game.Initialize]
    I --> J[EngineLoop Start]
```

---

# 2. Runtime Frame Execute Flow

```mermaid
graph TD
    A[Frame Start] --> B[Time.BeginFrame]
    B --> C[Pre Tick Lifecycle]
    C --> D[Fixed Tick Loop]
    D --> E{More Fixed Ticks?}
    E -->|Yes| D
    E -->|No| F[Game.Update]
    F --> G[Post Tick Lifecycle]
    G --> H[Frame End]
```

---

# 3. Fixed Update Execution Model

```mermaid
graph TD
    A[Fixed Time Accumulator] --> B[Consume Fixed Ticks]
    B --> C[Game.FixedUpdate]
    C --> D[Lifecycle Tick Update]
    D --> B
```

---

# 4. Execution Rules

## 4.1 Lifecycle Rules

* Build Phase: Object creation only
* Wire Phase: Dependency injection only
* Validate Phase: No state mutation allowed
* Activate Phase: Runtime systems are initialized once
* Running Phase: Game simulation begins

---

## 4.2 Game Execution Rules

* `Initialize()` is called exactly once
* `Update()` runs once per frame
* `FixedUpdate()` runs 0..n times per frame
* `FixedUpdate()` is the only deterministic simulation layer

---

## 4.3 Threading Model

* All execution phases run on the main engine thread
* No concurrent execution is allowed in core systems
* Future worker threads are allowed only for isolated subsystems (e.g. rendering, terrain, IO)

---

## 4.4 Window Activation Rule

* Engine activation is deferred until `Window.Manager.Loaded`
* No GPU or runtime systems may initialize before this event

---

# 5. Design Intent

The Execute Model ensures:

* Deterministic simulation structure
* Predictable lifecycle ordering
* Safe engine initialization sequencing
* Clear separation between bootstrap and runtime

---

# 6. Extension Points (Future)

Planned extensions:

* Render Execution Phase
* GPU Command Submission Stage
* Multithreaded Task System
* Network Simulation Layer (Server Tick Authority)
* Frame Graph Integration

---

# 7. Mental Model

```
Engine = Execution Scheduler
Game = Simulation Layer
Loop = Time Driver
Execute Model = Law of Execution Order
```
