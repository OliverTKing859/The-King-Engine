# 🎯 Input Binding Subsystem Documentation

## 📦 Subsystem Overview

### Core Components

| Component              | Description                               |
| ---------------------- | ----------------------------------------- |
| `InputBinding`         | Abstract base class for all binding types |
| `KeyCodeBinding`       | Keyboard key binding                      |
| `MouseButtonBinding`   | Mouse button binding                      |
| `GamepadButtonBinding` | Gamepad button binding                    |
| `GamepadAxisBinding`   | Analog gamepad axis binding               |
| `BindingKind`          | Distinguishes digital and analog bindings |

---

# 🎯 Summary

The **Input Binding Subsystem** provides a device-independent abstraction layer between hardware input and gameplay actions.

Instead of querying keyboards, mice, or gamepads directly, gameplay systems interact with reusable bindings that represent player intent.

This enables:

* 🎮 Multi-device support
* 🔄 Input rebinding
* 💾 Configuration serialization
* 🧩 Consistent gameplay input logic

without exposing hardware-specific implementation details.

---

# 🏗️ Architectural Position

The subsystem sits between input analysis and gameplay systems.

```text
Hardware Devices
        │
        ▼
InputState
        │
        ▼
InputAnalyzer
        │
        ▼
InputBinding
        │
        ▼
Action Maps
        │
        ▼
Gameplay
```

---

# ✅ Responsibilities

The subsystem is responsible for:

### 🎯 Binding Abstraction

* Representing hardware inputs as reusable bindings
* Providing a unified API across all devices
* Encapsulating device-specific details

---

### 🎮 Digital Input Evaluation

* `IsPressed()`
* `IsHeld()`
* `IsReleased()`

---

### ⏱️ Timing-Based Evaluation

* `GetHoldTime()`
* `IsLongPressed()`
* `IsDoublePressed()`

---

### 🎚️ Analog Input Evaluation

* `GetAxis()`
* Deadzone filtering
* Axis normalization

---

### 💾 Persistence Support

* Serialization to string representations
* Configuration storage support
* Rebinding support

---

### 🎹 Modifier Support

* Keyboard modifier combinations
* Mouse modifier combinations
* Gamepad modifier combinations

Examples:

```text
CTRL + S
SHIFT + W
LT + RT + A
```

---

# ❌ Non-Responsibilities

The subsystem does **not**:

* 🚫 Poll hardware devices directly
* 🚫 Store raw input state
* 🚫 Manage input devices
* 🚫 Discover connected devices
* 🚫 Own action maps
* 🚫 Dispatch input events
* 🚫 Resolve action conflicts
* 🚫 Manage gameplay logic

---

# 📥 Inputs / 📤 Outputs

## 📥 Inputs

| Source          | Description               |
| --------------- | ------------------------- |
| `InputAnalyzer` | Evaluated hardware state  |
| `KeyCode`       | Keyboard key identifier   |
| `MouseButton`   | Mouse button identifier   |
| `GamepadButton` | Gamepad button identifier |
| `GamepadAxis`   | Analog axis identifier    |
| `deadzone`      | Analog noise threshold    |
| `modifiers`     | Required secondary inputs |

---

## 📤 Outputs

### Digital Results

| Output         | Type   |
| -------------- | ------ |
| `IsPressed()`  | `bool` |
| `IsHeld()`     | `bool` |
| `IsReleased()` | `bool` |

---

### Timing Results

| Output              | Type    |
| ------------------- | ------- |
| `GetHoldTime()`     | `float` |
| `IsLongPressed()`   | `bool`  |
| `IsDoublePressed()` | `bool`  |

---

### Analog Results

| Output      | Type    |
| ----------- | ------- |
| `GetAxis()` | `float` |

Range:

```text
[-1.0, 1.0]
```

---

### Persistence Results

| Output             | Type     |
| ------------------ | -------- |
| Serialized Binding | `string` |

Example:

```text
Keyboard.Space
Mouse.LeftButton
Gamepad.A
Gamepad.LeftTrigger
```

---

# 🔄 Evaluation Pipeline

## Digital Binding Flow

```text
Binding Query
      │
      ▼
Modifier Check
      │
      ▼
Primary Token Evaluation
      │
      ▼
InputAnalyzer
      │
      ▼
Result
```

---

### Step 1 — Binding Classification

The subsystem first determines:

```text
Button
or
Axis
```

using:

```csharp
BindingKind
```

---

### Step 2 — Modifier Evaluation

Applicable only to button bindings.

Example:

```text
CTRL + SHIFT + P
```

Evaluation:

```text
All Modifiers Held?
          │
          ├─ No → False
          │
          └─ Yes
                │
                ▼
        Evaluate Main Binding
```

---

### Step 3 — Primary Input Evaluation

The cached token is forwarded to:

```text
InputAnalyzer
```

which performs:

* Press detection
* Release detection
* Hold detection
* Double press detection
* Long press detection

---

### Step 4 — Result Delivery

Returns:

```text
bool
```

or

```text
float
```

depending on the binding type.

---

# 🎮 Binding Types

## ⌨️ KeyCodeBinding

Represents a keyboard key.

Examples:

```text
Space
Escape
F1
LeftShift
```

---

## 🖱️ MouseButtonBinding

Represents a mouse button.

Examples:

```text
Left Mouse
Right Mouse
Middle Mouse
```

---

## 🎮 GamepadButtonBinding

Represents a digital gamepad button.

Examples:

```text
A
B
X
Y
Start
Back
```

---

## 🎚️ GamepadAxisBinding

Represents an analog gamepad axis.

Examples:

```text
Left Stick X
Left Stick Y
Right Trigger
```

---

# 🔗 Dependencies

| Dependency        | Purpose                      |
| ----------------- | ---------------------------- |
| `InputAnalyzer`   | Hardware state evaluation    |
| `InputToken`      | Fast input lookup identifier |
| `BindingKind`     | Evaluation path selection    |
| `InputDeviceType` | Device routing               |
| Input Enums       | Hardware identification      |
| `InputConstants`  | Deadzone configuration       |

---

# ⚡ Performance Characteristics

## Runtime Complexity

| Operation      | Complexity |
| -------------- | ---------- |
| Token Lookup   | O(1)       |
| Press Query    | O(1)       |
| Hold Query     | O(1)       |
| Axis Query     | O(1)       |
| Modifier Check | O(n)       |

*n = modifier count*

---

## Allocation Policy

### Runtime

✅ No allocations during binding evaluation

✅ Cached token usage

✅ Direct analyzer queries

✅ No reflection

---

## Hot Paths 🔥

Frequently executed methods:

```csharp
IsPressed()
IsHeld()
IsReleased()
GetAxis()
```

These methods may execute thousands of times per frame and should remain allocation-free.

---

# 🧵 Threading Model

## Thread Affinity

**Main Thread Only**

Input bindings are evaluated during the engine update phase.

---

## Thread Safety

❌ Not Thread-Safe

The subsystem relies on `InputAnalyzer`, which is also designed for single-threaded execution.

---

# 📝 Technical Notes

### 🎯 Cached Input Tokens

All button bindings cache their `InputToken` during construction.

Benefits:

* No token construction per frame
* Reduced CPU overhead
* Zero allocation queries

---

### 🎚️ Axis Bindings

`GamepadAxisBinding` intentionally provides:

```text
false
```

for:

* IsPressed
* IsHeld
* IsReleased
* IsLongPressed
* IsDoublePressed

because analog-to-digital conversion belongs elsewhere.

---

### 🎹 Modifier Evaluation

Current implementation:

```text
Modifier
    ▼
Create InputToken
    ▼
InputAnalyzer.IsDown()
```

Potential future optimization:

```text
Pre-Cached Modifier Tokens
```

to eliminate token creation completely.

---

### 🚀 Design Philosophy

The subsystem follows a simple principle:

```text
InputState
     = Storage

InputAnalyzer
     = Interpretation

InputBinding
     = Abstraction
```

This separation keeps gameplay code independent from hardware devices and allows new input backends to be integrated without changing gameplay systems.
