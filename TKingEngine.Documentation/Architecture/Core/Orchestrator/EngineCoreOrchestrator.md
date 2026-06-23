# 📘 `Core Orchestrator` Documentation — Style & Structure Spec

---

## 🧩 Subsystem Class Overview

* EngineOrchestrator
* IModuleContext
* IModuleRegistry
* IModule
* IBuildableModule
* IConfigurableModule
* IWireableModule
* IValidatableModule
* IActivatableModule
* IRuntimeModule
* IDisposableModule
* IEngineLoopBuilder
* IRuntimeRegistry

---

## 🧠 Summary

The **Core Orchestrator subsystem** is the central lifecycle coordinator of the engine.

It defines and enforces a **deterministic module execution pipeline** from construction to disposal.

---

### 🎯 Purpose

* centralize module lifecycle execution
* enforce strict execution order
* unify module registration and runtime orchestration

---

### 🧠 Problem it solves

Without this subsystem:

* module initialization order becomes inconsistent
* dependencies are resolved unpredictably
* runtime behavior becomes non-deterministic

The orchestrator guarantees a **single controlled execution brain** for all modules.

---

## 🎯 Responsibilities

### ⚙️ Lifecycle Orchestration

* executes full module lifecycle pipeline
* ensures ordered phase execution
* coordinates module transitions across states

---

### 📦 Module Management

* registers modules into registry
* stores execution order deterministically
* exposes module context for dependency resolution

---

### 🔄 Phase Execution Control

* Build Phase
* Config Phase
* Wire Phase
* Validate Phase
* Activate Phase
* Runtime Phase
* Dispose Phase

---

### 🧠 Runtime Coordination

* delegates runtime execution to modules
* integrates runtime registry into execution loop
* maintains per-frame execution consistency

---

### 🚫 Non-Responsibilities

The orchestrator explicitly does NOT:

* manage rendering or graphics pipelines 🎨
* implement gameplay logic 🧠
* handle physics simulation ⚙️
* own memory management or GC strategy 📦
* implement low-level engine loop timing ⏱️

---

## 📦 Inputs / Outputs

---

### 📥 Inputs

* `IModule` instances via `Register<TModule>`
* engine logger (`ILogger`)
* module dependencies (`IModuleContext`)
* registry state (`IModuleRegistry`)
* runtime systems:

  * `IRuntimeRegistry`
  * `IEngineLoopBuilder`

---

### 📤 Outputs

* ordered module execution pipeline
* lifecycle state transitions
* runtime execution calls per module
* structured logging events
* disposed module cleanup sequence

---

## 🔄 Pipeline

The orchestration follows a strict deterministic sequence:

---

### 🧩 1. Registration Phase

* modules registered into registry
* execution order list is appended

---

### ⚙️ 2. Build Phase

* early initialization
* internal resource allocation
* independent setup logic

---

### 📦 3. Config Phase

* load configuration values
* initialize runtime parameters
* prepare module settings

---

### 🔗 4. Wire Phase

* inject shared module context
* resolve dependencies between modules
* establish inter-module communication

---

### 🧠 5. Validate Phase

* ensure consistency of module state
* detect invalid configurations
* verify dependency correctness

---

### 🚀 6. Activate Phase

* transition modules into runtime-ready state
* prepare execution integration points

---

### 🔄 7. Runtime Phase

* executed continuously per frame/tick
* delegates runtime logic to modules
* uses runtime registry coordination

---

### 🧨 8. Dispose Phase

* executed in reverse order
* safely tears down dependencies
* prevents invalid access during shutdown

---

## 🔗 Dependencies

### 🔗 External / Engine Core

* Silk.NET (indirect dependency via engine stack)
* logging system (`ILogger`)

---

### ⚙️ Composition Layer

* `IModuleContext`
* `IModuleRegistry`

---

### 🧠 Lifecycle Interfaces

* `IBuildableModule`
* `IConfigurableModule`
* `IWireableModule`
* `IValidatableModule`
* `IActivatableModule`
* `IRuntimeModule`
* `IDisposableModule`

---

### 🔄 Execution Systems

* `IRuntimeRegistry`
* `IEngineLoopBuilder`

---

## 🧠 Notes

### 🚀 Deterministic Execution

* execution order is fixed at registration time
* no runtime reordering occurs
* guarantees reproducibility across runs

---

### 🧵 Lifecycle Safety

* wire phase must complete before runtime activation
* dispose runs strictly in reverse order
* prevents dependency invalidation during shutdown

---

### 📦 Ownership Model

* orchestrator owns execution order only
* modules own their internal state
* registry owns module references

---

### ⚠️ Edge Cases

* missing lifecycle interface → silently skipped in phase
* partially implemented modules → only executed where supported
* runtime phase assumes valid activation state

---

## 💡 Design Philosophy Rule

> “The orchestrator is the engine’s execution brain — not its muscle.”

It defines:

* what runs
* when it runs
* in which order it runs

It does NOT define:

* how systems behave internally
* how features are implemented

---

## 🔥 Resulting Effect

This subsystem ensures:

* predictable engine startup 🧠
* safe dependency wiring 🔗
* stable runtime execution 🔄
* clean shutdown behavior 🧨
* clear architectural separation ⚙️
