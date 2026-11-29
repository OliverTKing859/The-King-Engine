# TKingEngine

<p align="center">
  <strong>A modular, abstracted and performance-oriented game engine built with C# and .NET.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Language-C%23-purple" alt="Language / C#" />
  <img src="https://img.shields.io/badge/Status-In%20Development-orange" alt="Status: In Development" />
</p>

---

## What is TKingEngine?

TKingEngine (TKE) is a modular game engine written in C# and .NET.

TKE is built around its own architecture and philosophy rather than exposing the underlying technologies directly to the game. The engine establishes a controlled layer between the game and the technologies used to implement it. The underlying technology is an implementation detail, not the foundation of the game's architecture.

For example, a graphics backend may use Vulkan, DirectX 12 or another graphics technology without exposing API-specific concepts to the game's public interface.

**TKE defines the concepts the game works with.**

## Architecture

TKE follows a layered architecture:

```
┌───────────────────────────────┐
│             Game              │
└───────────────┬───────────────┘
                ▼
┌───────────────────────────────┐
│       TKingEngine API         │
│       Public Concepts         │
└───────────────┬───────────────┘
                ▼
┌───────────────────────────────┐
│        Engine Modules         │
│ Window · Input · Graphics ... │
└───────────────┬───────────────┘
                ▼
┌───────────────────────────────┐
│       Engine Internal         │
│     Implementation Logic      │
└───────────────┬───────────────┘
                ▼
┌───────────────────────────────┐
│           Backend             │
│ Translation / Platform Logic  │
└───────────────┬───────────────┘
                ▼
┌───────────────────────────────┐
│ External APIs / Technologies  │
│ Vulkan · OpenGL · DirectX ... │
└───────────────────────────────┘
```

The direction of responsibility is intentional: **higher layers define requirements, lower layers implement them.**

## Philosophy

**Clear responsibilities.** Every system and module has a clearly defined responsibility. A system does not own functionality simply because it is technically able to access it.

**Modular architecture.** Engine functionality is separated into independent modules such as Window, Input, Cursor, Graphics, Renderer, Assets, Audio, Physics, World and future systems. Modules stay independently understandable and expandable without turning the engine into a monolith.

**Abstraction instead of technology dependency.** TKE defines its own engine concepts. External technologies implement those concepts through controlled backend and translation layers. A technology never defines the public architecture of the engine. For example, Vulkan-specific concepts must not become the public graphics model just because Vulkan is used internally.

**Public API as a controlled boundary.** The public API is the boundary between the engine and its users. Implementation details stay internal unless the game requires them.

**Explicit dependencies.** Dependencies between systems are intentional and visible. A module does not depend on another merely because it is technically possible. This prevents unnecessary coupling as the engine grows.

**Performance as an architectural goal.** Performance is considered during architectural design rather than treated only as a later optimization. TKE aims to use modern hardware efficiently while keeping a high-level development experience.

## The Purpose of the Engine

A game should primarily implement what makes it unique. The engine provides the underlying systems and infrastructure required to run it:

```
Game
 │
 ├── Game-specific logic, content and systems
 │
 └──────────────┐
                ▼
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
                        ▼
               Platform / Hardware
```

The long-term goal is to remove as much repetitive technical infrastructure from individual games as possible, so development can focus on the experience and mechanics that make a game unique.

## Graphics Architecture

Graphics is an important example of this philosophy. The game should not work directly with Vulkan, OpenGL or DirectX concepts. TKE defines its own graphics concepts, and individual backends translate them into the appropriate graphics API.

The objective is not a collection of API wrappers, but an **engine-level graphics system**.

## Technology Independence

A backend, a platform, a graphics API or an implementation may change. The public engine concepts should not have to change because of it.

Compatibility with different technologies is an architectural capability, but not the primary goal. TKE is free to make modern technology and platform choices when they support the engine's architecture.

## Extensibility

TKE evolves through modules and clearly defined boundaries. A new system should ideally:

- have a clearly defined responsibility,
- declare its dependencies explicitly,
- communicate through defined interfaces,
- encapsulate its implementation details,
- avoid unnecessary changes to unrelated systems.

Adding a feature should not force existing systems to know about its internal implementation.

## Relationship to Create your Adventure

*Create your Adventure* (CyA) is a game project intended to use TKingEngine. It provides a real project through which the engine can be developed and validated in practice.

TKE itself remains an independent engine and may support future games and projects beyond CyA. CyA is built on TKingEngine; TKingEngine is the foundation that can exist beyond it.

## Long-Term Vision

TKingEngine aims to be a modern, modular and performance-oriented foundation for game development, combining clear architectural boundaries, modular systems, controlled abstraction, modern technologies, efficient hardware utilization, explicit dependencies and a high-level development experience.

Game developers should not have to solve the same low-level infrastructure problems for every project.

## Technology

- C#
- .NET
- Silk.NET
- OpenGL
- Vulkan

Additional technologies and backends may be introduced as the engine evolves.

## Project Status

🚧 **TKingEngine is in active development.** Individual systems are implemented, reviewed and refined step by step, with the focus on building a stable foundation before expanding into larger engine systems. Implementations may change as architectural decisions are validated through real development.

The engine is not presented as a finished commercial product. The implementation can change and the architecture can evolve, but the underlying principles remain the foundation.

## License

This project is licensed under the [MIT License](LICENSE).

## Author

**Oliver**: [LinkedIn](https://www.linkedin.com/in/DEIN-PROFIL)

TKingEngine is developed independently as a long-term game engine project.

<p align="center">
  <strong>*Build the foundation. Create the game.*</strong>
</p>
---

