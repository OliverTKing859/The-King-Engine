# 🎮 Input State Subsystem Documentation

## 📦 Subsystem Overview

### Core Components

| Component          | Description                                                          |
| ------------------ | -------------------------------------------------------------------- |
| `InputState`       | Runtime state container for all input devices                        |
| `IInputSink`       | Event sink interface used by input devices                           |
| `KeyConverter`     | Converts Silk.NET keyboard keys into engine `KeyCode` values         |
| `MouseConverter`   | Converts Silk.NET mouse buttons into engine `MouseButton` values     |
| `GamepadConverter` | Converts Silk.NET gamepad buttons into engine `GamepadButton` values |

---

# 🎯 Summary

The **Input State Subsystem** stores and manages the complete runtime state of all supported input devices:

* ⌨️ Keyboard
* 🖱️ Mouse
* 🎮 Gamepad

Its primary purpose is to provide a **frame-accurate**, **allocation-free**, and **backend-independent** input representation for the engine.

By separating raw Silk.NET events from engine-level input queries, gameplay and engine systems never depend directly on platform-specific APIs.

---

# ✅ Responsibilities

The subsystem is responsible for:

* 📥 Receiving raw input events through `IInputSink`
* 💾 Storing current-frame device states
* 📸 Capturing previous-frame snapshots
* 🖱️ Accumulating mouse movement and scroll values
* 🎮 Tracking gamepad button and axis states
* 🔄 Translating Silk.NET input types into engine enums
* ⚡ Providing fast polling access without runtime allocations

---

# ❌ Non-Responsibilities

The subsystem does **not**:

* 🚫 Dispatch gameplay input events
* 🚫 Handle input mappings or key bindings
* 🚫 Manage device connection/disconnection
* 🚫 Synchronize across multiple threads
* 🚫 Own rendering or graphics resources
* 🚫 Execute gameplay logic

---

# 📥 Inputs / 📤 Outputs

## 📥 Inputs

| Source             | Data                       |
| ------------------ | -------------------------- |
| `IInputDevice`     | Raw hardware events        |
| `InputManager`     | Frame lifecycle calls      |
| `KeyConverter`     | Keyboard key translation   |
| `MouseConverter`   | Mouse button translation   |
| `GamepadConverter` | Gamepad button translation |

### Incoming Event Types

* ⌨️ Key Down / Up
* 🖱️ Mouse Move
* 🖱️ Mouse Button Down / Up
* 🖱️ Scroll Wheel
* 🎮 Gamepad Button Down / Up
* 🎮 Analog Axis Updates

---

## 📤 Outputs

| Consumer       | Data                                 |
| -------------- | ------------------------------------ |
| `InputManager` | Current and previous state snapshots |
| Query Layer    | Keyboard state                       |
| Query Layer    | Mouse state                          |
| Query Layer    | Gamepad state                        |
| Query Layer    | Mouse position                       |
| Query Layer    | Mouse delta                          |
| Query Layer    | Scroll delta                         |
| Query Layer    | Analog axis values                   |

---

# 🔄 Runtime Pipeline

```text
Silk.NET Devices
        │
        ▼
  Input Events
        │
        ▼
   Converters
        │
        ▼
    IInputSink
        │
        ▼
    InputState
        │
        ▼
  Engine Queries
```

---

## 🟢 Frame Begin

`InputManager.CommitFrame()`

### Actions

* 📸 Current keyboard state → Previous keyboard state
* 📸 Current mouse state → Previous mouse state
* 📸 Current gamepad state → Previous gamepad state
* 🔄 Reset mouse delta
* 🔄 Reset scroll delta

---

## 🟡 Event Processing

During window polling:

### Keyboard

```text
Silk.NET Key
    ▼
KeyConverter
    ▼
KeyCode
    ▼
InputState
```

### Mouse

```text
Silk.NET Mouse
    ▼
MouseConverter
    ▼
MouseButton
    ▼
InputState
```

### Gamepad

```text
Silk.NET Button
    ▼
GamepadConverter
    ▼
GamepadButton
    ▼
InputState
```

---

## 🔵 Frame End

`InputManager.EndFrame()`

Currently reserved for future processing:

* Mouse smoothing
* Input filtering
* Gesture cleanup
* Device-specific post-processing

---

## 🟣 Query Phase

Systems can query:

### Keyboard

* `GetCurrentKey()`
* `GetPreviousKey()`

### Mouse

* `MousePosition`
* `MouseDelta`
* `ScrollDelta`

### Gamepad

* Button states
* Axis values

---

# 🔗 Dependencies

| Dependency         | Purpose                           |
| ------------------ | --------------------------------- |
| `ILogger`          | Debug output                      |
| `Silk.NET.Input`   | Raw platform events               |
| `FrozenDictionary` | Allocation-free converter lookups |
| `Vec2D<float>`     | Mouse position and delta storage  |
| Input Enums        | Engine-level input abstractions   |

---

# ⚡ Performance Characteristics

## Memory

* ✅ Zero allocations per frame
* ✅ Bitmask-based input tracking
* ✅ Fixed-size axis storage

---

## Keyboard State

Uses a 128-bit bitmask:

```text
ulong Low
ulong High
```

Benefits:

* O(1) access
* No collections
* No allocations

---

## Gamepad State

Uses a fixed-size array:

```csharp
float[] Axes
```

Benefits:

* O(1) indexing
* Cache-friendly access
* No dictionary lookups

---

## Converter Performance

All converters use:

```csharp
FrozenDictionary
```

Characteristics:

* Built once during startup
* Immutable
* O(1) lookup
* Allocation-free runtime access

---

# 🧵 Threading Model

## Thread Affinity

**Main Thread Only**

All state mutations and queries are expected to occur on the engine main thread.

---

## Thread Safety

❌ Not Thread-Safe

No locking or synchronization mechanisms are implemented.

---

# 📝 Notes

### 🖱️ Mouse Delta

Mouse movement is accumulated across all mouse events received during a frame and reset during `CommitFrame()`.

---

### 🎮 Gamepad Axes

Axis values are stored continuously and remain valid until updated by a new input event.

---

### 📸 Snapshot Model

Current and previous states are maintained separately, enabling:

* KeyPressed detection
* KeyReleased detection
* Button transitions
* Frame-accurate polling

---

### 🚀 Future Extensions

Potential future additions:

* Raw Input support
* Mouse smoothing
* Input filtering
* Gesture recognition
* Device hot-plug support
* Multi-device profiles

---
