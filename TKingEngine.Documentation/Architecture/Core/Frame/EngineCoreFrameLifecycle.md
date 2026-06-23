# 📘 `Frame Lifecycle Subsystem Documentation — Style & Structure Spec`

---

## 🧩 Subsystem Class Overview

Classes belonging to this subsystem:

* `EngineFrameLifecycle`
* `IFrameLifecycle`
* `FrameContext`

---

## 🧠 Summary

The Frame Lifecycle subsystem is responsible for defining and controlling the **engine’s frame timing flow**.

It exists to provide a consistent, platform-independent way to:

* measure frame duration (delta time)
* track frame progression
* provide per-frame context data to the engine

👉 It is intentionally lightweight and avoids any rendering or GPU-related responsibilities.

---

## 🎯 Responsibilities

* 🧠 Maintain a monotonically increasing frame counter
* ⏱️ Measure wall-clock delta time between frames
* 📦 Produce a `FrameContext` per frame
* 🔄 Define frame lifecycle boundaries (`BeginFrame`, `EndFrame`)
* 🎯 Provide timing data for engine systems (simulation, animation, logic)

---

### 🚫 Non-Responsibilities

* 🚫 No rendering or graphics API interaction
* 🚫 No ownership of swapchain / GPU resources
* 🚫 No physics simulation or gameplay logic
* 🚫 No memory management or resource lifetime control
* 🚫 No input handling or event dispatching

---

## 📦 Inputs / Outputs

### 📥 Inputs

* ⏱️ Wall-clock time (`DateTime.UtcNow`)
* 🎚️ External interpolation factor (`alpha`)
* 🔗 Frame invocation from engine loop

---

### 📤 Outputs

* 📦 `FrameContext`

  * FrameId (monotonic counter)
  * DeltaTime (seconds)
  * Alpha (interpolation factor)
  * Width / Height (currently unmanaged here, reserved)

---

## 🔄 Pipeline

Frame execution follows a minimal timing pipeline:

* Capture current timestamp
* Compute delta time from last frame
* Update internal frame state
* Increment frame counter
* Create and return `FrameContext`
* Optionally execute end-frame hook (`EndFrame` reserved)

---

## 🔗 Dependencies

* 🔗 `System.DateTime` (wall-clock timing)
* 🔗 `TKingEngine.Abstractions.Core.Frame`

  * `IFrameLifecycle`
  * `FrameContext`

---

## 🧠 Notes

* 🚀 Designed to be allocation-light and deterministic in behavior
* ⏱️ Uses UTC time to avoid timezone inconsistencies
* 🧵 Thread assumption: expected to run on main engine loop thread
* 📦 Width/Height are intentionally excluded from responsibility (owned by swapchain system)
* 🧨 `EndFrame()` exists as a future extension hook for profiling or synchronization barriers

---

## 💡 Design Philosophy Rule

> “Explain what it does, what it does NOT do, and how it fits into the engine brain.”

This subsystem represents the **temporal heartbeat of the engine**:

* It does not simulate the world
* It does not render frames
* It only defines *when a frame exists and how long it lived*

---

## 🔥 Resulting Effect

When used correctly, this subsystem enables:

* ⚡ stable delta-time across engine systems
* 🧠 clean separation between timing and simulation
* 🔄 predictable frame-based architecture
* 🎯 foundation for deterministic update loops
