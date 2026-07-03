# 🎮 Input Analyzer Subsystem Documentation

## 📦 Subsystem Overview

### Core Components

| Component        | Description                                                          |
| ---------------- | -------------------------------------------------------------------- |
| `InputAnalyzer`  | Central high-level input evaluation system                           |
| `InputConstants` | Shared timing, deadzone and threshold configuration                  |
| `InputToken`     | Atomic representation of a single device input                       |
| `InputChord`     | Composite input consisting of a primary token and optional modifiers |

---

# 🎯 Summary

The **Input Analyzer Subsystem** transforms raw device states from `InputState` into high-level, gameplay-friendly input queries.

It acts as the intelligence layer between low-level hardware state and gameplay systems.

The subsystem provides a unified API for:

* ⌨️ Keyboard input
* 🖱️ Mouse input
* 🎮 Gamepad input

while also handling advanced input behavior such as:

* Hold detection
* Long presses
* Double presses
* Input chords / combos
* Analog stick processing
* Deadzone filtering

---

# ✅ Responsibilities

The subsystem is responsible for:

### 🎯 Digital Input Analysis

* Detecting button press states
* Detecting button release states
* Detecting hold states
* Tracking hold duration

### ⏱️ Temporal Input Logic

* Long press detection
* Double press detection
* Timing window evaluation
* Delta time validation

### 🎮 Analog Input Processing

* Axis value retrieval
* Deadzone filtering
* Radial stick deadzones
* Analog response curves

### 🎹 Combo Evaluation

* Chord validation
* Modifier verification
* Rising-edge combo detection

---

# ❌ Non-Responsibilities

The subsystem does **not**:

* 🚫 Store raw hardware state
* 🚫 Manage input devices
* 🚫 Register action bindings
* 🚫 Maintain action maps
* 🚫 Dispatch gameplay events
* 🚫 Communicate through EventBus
* 🚫 Create gameplay logic
* 🚫 Manage rendering resources
* 🚫 Own physics systems

---

# 📥 Inputs / 📤 Outputs

## 📥 Inputs

| Source        | Description               |
| ------------- | ------------------------- |
| `InputState`  | Raw device state snapshot |
| `float delta` | Frame delta time          |
| `float time`  | Accumulated engine time   |
| `InputToken`  | Single input query unit   |
| `InputChord`  | Composite input query     |
| `GamepadAxis` | Analog axis identifier    |

---

## 📤 Outputs

### Digital Queries

| Query          | Description                |
| -------------- | -------------------------- |
| `IsDown()`     | Input currently held       |
| `IsPressed()`  | Input activated this frame |
| `IsReleased()` | Input released this frame  |

---

### Temporal Queries

| Query               | Description                      |
| ------------------- | -------------------------------- |
| `IsLongPressed()`   | Held longer than threshold       |
| `IsDoublePressed()` | Pressed twice within time window |

---

### Combo Queries

| Query              | Description                |
| ------------------ | -------------------------- |
| `IsComboPressed()` | Chord activated this frame |
| `IsComboHeld()`    | Chord currently active     |

---

### Analog Queries

| Query             | Description           |
| ----------------- | --------------------- |
| `GetAxis()`       | Filtered axis value   |
| `GetLeftStick()`  | Processed left stick  |
| `GetRightStick()` | Processed right stick |

---

# 🔄 Runtime Pipeline

```text
InputState
     │
     ▼
InputAnalyzer.Update()
     │
     ▼
UpdateAllTokens()
     │
     ▼
UpdateToken()
     │
     ▼
Timing Analysis
     │
     ├─ Hold Detection
     ├─ Long Press Detection
     ├─ Double Press Detection
     └─ Combo Evaluation
     │
     ▼
Gameplay Queries
```

---

## 🟢 Update Phase

Executed once per frame:

### Step 1

Clamp incoming delta time

```text
delta = Min(delta, MaxDeltaTime)
```

Purpose:

* 🛡️ Prevent lag spikes from corrupting timing logic
* 🛡️ Prevent accidental long-press activation
* 🛡️ Prevent skipped double-press windows

---

### Step 2

Store current engine time

Used for:

* Double press calculations
* Hold duration tracking

---

### Step 3

Update all registered tokens

Processing order:

```text
Keyboard Tokens
      ▼
Mouse Tokens
      ▼
Gamepad Tokens
```

---

## 🟡 Token Update Phase

For each token:

### Reset Frame Flags

```text
doublePressed = false
```

Double presses are valid for exactly:

```text
1 Frame
```

---

### Hold Tracking

If token is currently held:

```text
holdTime += delta
```

If released:

```text
holdTime = 0
```

---

### Double Press Evaluation

On rising edge:

```text
CurrentTime - LastPressTime
```

If within:

```text
DoublePressTime
```

Then:

```text
doublePressed = true
```

Otherwise:

```text
lastPressTime = CurrentTime
```

---

# 🎮 Analog Processing

## Deadzone Filtering

Purpose:

* Eliminate stick drift
* Remove hardware noise
* Stabilize idle controllers

---

## Radial Deadzone

Instead of filtering X and Y separately:

```text
(X² + Y²)½
```

is evaluated.

Benefits:

✅ Uniform stick response

✅ Natural analog movement

✅ Consistent diagonal behavior

---

## Response Curves

Optional curve processing:

```text
Raw Input
     ▼
Deadzone
     ▼
Response Curve
     ▼
Final Output
```

Used to improve:

* Precision aiming
* Camera control
* Fine movement control

---

# 🔗 Dependencies

| Dependency        | Purpose                        |
| ----------------- | ------------------------------ |
| `InputState`      | Raw state source               |
| `ILogger`         | Diagnostics and debugging      |
| `InputConstants`  | Shared thresholds              |
| `InputToken`      | Atomic input abstraction       |
| `InputChord`      | Combo abstraction              |
| `InputDeviceType` | Device routing                 |
| Input Enums       | Device-specific token indexing |
| `Vec2D<float>`    | Analog stick output            |

---

# ⚡ Performance Characteristics

## Runtime Complexity

| Operation           | Complexity              |
| ------------------- | ----------------------- |
| Token Query         | O(1)                    |
| Hold Lookup         | O(1)                    |
| Double Press Lookup | O(1)                    |
| Axis Query          | O(1)                    |
| Chord Evaluation    | O(n) *(modifier count)* |

---

## Allocation Policy

### Runtime

✅ No per-frame allocations

✅ Cached token arrays

✅ Fixed-size state storage

✅ Span-based iteration

---

## Hot Paths 🔥

Performance-critical operations:

* `UpdateAll()`
* `UpdateToken()`
* `IsPressed()`
* `IsReleased()`
* `GetAxis()`
* `GetLeftStick()`
* `GetRightStick()`

These methods execute every frame and should remain allocation-free.

---

# 🧵 Threading Model

## Thread Affinity

**Main Thread Only**

All updates and queries are expected to occur on the engine thread.

---

## Thread Safety

❌ Not Thread-Safe

The subsystem intentionally avoids synchronization overhead.

---

# 📝 Technical Notes

### 🎯 Token Indexing

Token offsets are calculated dynamically at startup:

```text
Keyboard Range
      ▼
Mouse Range
      ▼
Gamepad Range
```

Benefits:

* No magic numbers
* Enum-size independent
* Future-proof expansion

---

### ⏱️ Double Press Lifetime

A detected double press exists for:

```text
One Frame
```

Consumers must query it during the frame it occurs.

---

### 🛡️ Lag Protection

```text
MaxDeltaTime = 0.05f
```

Prevents:

* False long presses
* Missed double presses
* Timing corruption after frame stalls

---

### 🚀 Optimization Strategy

The analyzer is designed as a pure query layer:

```text
InputState
     ▼
InputAnalyzer
     ▼
Gameplay
```

No device access, no allocations, no event routing.

This keeps the subsystem deterministic, cache-friendly, and suitable for execution every frame.
