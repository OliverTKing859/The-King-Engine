# TKingEngine

<p align="center">
  <img src="https://raw.githubusercontent.com/USERNAME/REPOSITORY/main/Assets/TKE-Banner.png" alt="TKingEngine" />
</p>

<p align="center">
  <strong>A modular, abstracted and performance-oriented game engine built with C# and .NET.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/C%23-.NET-blue" alt="C# / .NET" />
  <img src="https://img.shields.io/badge/Engine-Game%20Engine-purple" alt="Game Engine" />
  <img src="https://img.shields.io/badge/Status-In%20Development-orange" alt="Status: In Development" />
</p>

---

## What is TKingEngine?

**TKingEngine (TKE)** is a modular game engine written in **C# and .NET**.

TKE is built around its own engine architecture and philosophy rather than exposing the underlying technologies directly to the game.

The engine establishes a controlled layer between the game and the technologies used to implement it.

```text
Game
  ↓
TKingEngine
  ↓
Engine Abstractions
  ↓
Engine Modules
  ↓
Backend
  ↓
Platform / API / Technology
```

The underlying technology is therefore an implementation detail of the engine rather than the foundation of the game's architecture.

For example, a graphics backend may use Vulkan, DirectX 12 or another graphics technology without exposing its API-specific concepts directly to the game's public interface.

TKE defines the concepts that the game works with.

---

# Philosophy

TKE is built around a few fundamental principles.

## Clear responsibilities

Every system and module should have a clearly defined responsibility.

A system should not own functionality simply because it is technically capable of accessing it.

Dependencies should exist because they are architecturally justified.

---

## Modular architecture

Engine functionality is separated into independent modules.

Examples include:

* Window
* Input
* Cursor
* Graphics
* Renderer
* Assets
* Audio
* Physics
* World
* and future engine systems

Modules should be independently understandable and expandable without turning the engine into a monolithic system.

---

## Abstraction instead of technology dependency

TKE defines its own engine concepts.

External technologies implement those concepts through controlled backend and translation layers.

```text
Game
 ↓
TKE Concept
 ↓
TKE Implementation
 ↓
Backend
 ↓
External Technology
```

A technology therefore does not define the public architecture of the engine.

---

## Technologies do not dictate the engine

A backend should adapt an external technology to the architecture of TKE.

The opposite should not happen.

For example, Vulkan-specific concepts should not become the public graphics model simply because Vulkan is being used internally.

This allows the engine to maintain its own architecture while still taking advantage of modern technologies.

---

## Public API as a controlled boundary

The public API represents the boundary between the engine and its users.

Implementation details should remain internal whenever they are not required by the game.

The game should interact with the concepts provided by TKE rather than with the implementation details underneath them.

---

## Explicit dependencies

Dependencies between systems should be intentional and visible.

A module should not depend on another module merely because the dependency is technically possible.

This keeps the architecture understandable and prevents unnecessary coupling as the engine grows.

---

## Performance as an architectural goal

Performance is considered during architectural design rather than treated solely as a later optimization problem.

TKE is intended to make efficient use of modern hardware while maintaining a high-level development experience.

The goal is not simply to expose low-level APIs, but to build an engine architecture capable of using the available hardware efficiently without forcing every game to implement the underlying infrastructure itself.

---

# The purpose of the engine

A game should primarily have to implement **what makes that game unique**.

The engine is responsible for providing the underlying systems and infrastructure required to run the game.

Conceptually:

```text
Game
 │
 ├── Game-specific logic
 ├── Game-specific content
 ├── Game-specific systems
 │
 └──────────────┐
                ↓
           TKingEngine
                │
                ├── Windowing
                ├── Input
                ├── Graphics
                ├── Rendering
                ├── Assets
                ├── Audio
                ├── Physics
                ├── World
                ├── Threading
                └── ...
                         ↓
                Platform / Hardware
```

The long-term goal is to remove as much repetitive technical infrastructure from individual games as possible.

Instead of every game rebuilding the same underlying systems, TKE provides those systems as part of the engine.

This allows game development to focus more strongly on the individual experience, mechanics and systems that make a game unique.

---

# Architecture

TKE follows a layered architecture.

```text
┌───────────────────────────────┐
│             Game              │
└───────────────┬───────────────┘
                │
                ▼
┌───────────────────────────────┐
│       TKingEngine API         │
│       Public Concepts         │
└───────────────┬───────────────┘
                │
                ▼
┌───────────────────────────────┐
│        Engine Modules         │
│ Window · Input · Graphics ... │
└───────────────┬───────────────┘
                │
                ▼
┌───────────────────────────────┐
│      Engine Internal          │
│     Implementation Logic      │
└───────────────┬───────────────┘
                │
                ▼
┌───────────────────────────────┐
│           Backend             │
│ Translation / Platform Logic  │
└───────────────┬───────────────┘
                │
                ▼
┌───────────────────────────────┐
│ External APIs / Technologies  │
│ Vulkan · OpenGL · DirectX ... │
└───────────────────────────────┘
```

The direction of responsibility is intentional:

> **Higher layers define requirements. Lower layers implement those requirements.**

---

# Graphics Architecture

Graphics is an important example of the architectural philosophy of TKE.

The game should not have to work directly with Vulkan, OpenGL or DirectX concepts.

Instead:

```text
Game
 ↓
TKE Graphics
 ↓
Graphics Backend
 ↓
Graphics API
 ↓
Hardware
```

This allows TKE to define its own graphics concepts while individual backends translate those concepts into the appropriate graphics API.

The objective is not to create a collection of API wrappers.

The objective is to create an **engine-level graphics system**.

---

# Technology Independence

TKE is designed to be able to integrate different technologies without making those technologies the architectural foundation of the engine.

A backend may change.

A platform may change.

A graphics API may change.

An implementation may be replaced.

The public engine concepts should not have to change simply because an underlying implementation changes.

Compatibility with different technologies is therefore an architectural capability, but compatibility itself is not the primary goal.

TKE is allowed to make modern technology and platform choices when those choices support the engine's architecture.

---

# Extensibility

TKE is intended to evolve through modules and clearly defined boundaries.

A new system should ideally:

1. Have a clearly defined responsibility.
2. Define its required dependencies explicitly.
3. Communicate through defined interfaces.
4. Encapsulate its implementation details.
5. Avoid unnecessary changes to unrelated systems.

The addition of a new feature should therefore not automatically require existing systems to become aware of its internal implementation.

---

# Current State

TKE is an **actively developed engine project**.

The architecture is being developed incrementally, with individual engine systems being implemented, reviewed and refined as the project evolves.

Current development focuses on establishing a stable foundation before expanding into the larger systems required by a complete game engine.

The implementation may change as architectural decisions are validated through real development.

The goal is not to freeze the architecture prematurely, but to establish principles that allow the implementation to evolve without losing the identity of the engine.

---

# Development Philosophy

TKE is not intended to be designed once and then treated as finished.

The engine is developed through continuous implementation, testing and architectural refinement.

A system may be replaced when practical development demonstrates that a different design provides a clearer responsibility, better abstraction or stronger foundation for future systems.

The implementation can change.

The architecture can evolve.

The underlying principles remain the foundation.

> **The engine should be able to evolve without losing its identity.**

---

# Relationship to Create your Adventure

**Create your Adventure (CyA)** is a game project that is intended to use TKingEngine.

However, TKE is not exclusively part of CyA.

The relationship is:

```text
Create your Adventure
        │
        ▼
   TKingEngine
        │
        ├── Engine Systems
        ├── Engine Architecture
        ├── Backends
        └── Platform Integration
```

CyA provides a real project through which the engine can be developed and practically validated.

TKE itself is intended to remain an independent engine and may support future games and projects beyond CyA.

> **Create your Adventure is a project built on TKingEngine.
> TKingEngine is the foundation that can exist beyond it.**

---

# Long-Term Vision

The long-term goal of TKingEngine is to provide a modern, modular and performance-oriented foundation for game development.

The engine should combine:

* clear architectural boundaries,
* modular systems,
* controlled abstraction,
* modern technologies,
* efficient hardware utilization,
* explicit dependencies,
* and a high-level development experience.

The game developer should not have to repeatedly solve the same low-level infrastructure problems for every project.

Instead, TKE should provide the foundation so that development can focus on building the actual game.

---

# Technology

TKE is currently developed primarily with:

* **C#**
* **.NET**
* **Silk.NET**
* **OpenGL**
* **Vulkan**

Additional technologies and backends may be introduced as the engine evolves.

---

# Project Status

🚧 **TKingEngine is currently in active development.**

The engine is not presented as a finished commercial product.

Its architecture and implementation are evolving through practical development and continuous refinement.

---

# License

The licensing model of TKingEngine is currently being defined.

Until the final licensing decision is established, no definitive license is declared here.

---

# Author

**Oliver**

TKingEngine is developed independently as a long-term game-engine project.

---

<p align="center">
  <strong>TKingEngine — Build the foundation. Create the game.</strong>
</p>
