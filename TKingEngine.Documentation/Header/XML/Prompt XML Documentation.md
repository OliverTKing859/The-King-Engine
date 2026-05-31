# XML Class Dokumentation

**AI Instructions**

Add the following elements where appropriate:
- Kommentare
- Logger beiträge
- Summary's
- 
All comments, summaries, and logger messages must be written in English.

## Comment System

TKingEngine uses a structured visual comment style to
improve readability and navigation inside large systems.

### Inline Comment Style

```csharp
// ═══ Comment
```

Inline comments are used as visual markers for important implementation details,
engine behavior, or non-obvious logic.

Use them only when the intent of the code is not immediately obvious.

#### Example

```csharp
// ═══ Accumulate engine time for time-based input detection
elapsedTime += (float)delta;

// ═══ Poll all devices without enumerator allocation
for (int i = 0; i < devices.Count; i++)
    devices[i].Poll(state);
```

### Section Headers

TKingEngine uses large visual section headers to separate logical areas inside a class.

```csharp
// ════════════════════════════════════════════════════════════
// ABSCHNITTS-HEADER
// ════════════════════════════════════════════════════════════
```

These headers improve navigation and maintain consistent structure across the engine.

#### Common Section Layout

```csharp
// FIELDS
// PUBLIC
// CONSTRUCTOR
// CONTEXT SYSTEM
// HELPER
```

Not every class requires all sections.
The structure depends on the responsibility of the class.

#### FIELDS

Contains private, readonly, and internal state fields.

```csharp
// ═══ Engine logger
private readonly ILogger logger;

// ═══ Marks cached data as outdated
private bool dirty = true;
```

#### PUBLIC PROPERTIES

Contains public-facing properties, APIs, or state exposure.

```csharp
/// <summary>
/// Gets the currently active cursor mode.
/// </summary>
public EngineCursorMode CurrentMode
    => controller.CurrentMode;
```

#### **Beispiel:** *CONSTRUCTOR*

Used when the class requires dependency injection or runtime initialization.

```csharp
/// <summary>
/// Initializes a new instance of the InputManager class.
/// </summary>
public InputManager(
    ILogger logger,
    InputState state)
{
    this.logger = logger;
    this.state = state;
}
```

#### METHOD CATEGORIES

Used to group related functionality into readable systems.

```csharp
// ════════════════════════════════════════════════════════════
// CONTEXT SYSTEM
// ════════════════════════════════════════════════════════════
```

##### Example

```csharp
public void EnableContext(InputContextHandle handle)
    => contextManager.EnableContext(handle);
```

#### HELPER

Contains internal utility methods used to reduce duplication or simplify logic flow.

```csharp
// ════════════════════════════════════════════════════════════
// HELPER
// ════════════════════════════════════════════════════════════
```

---

## Logger System

The logger improves debugging and runtime diagnostics throughout the engine.

### Log Levels

|Level |Priority |Description                                                                                        |
|:--   |:-:      |---                                                                                                |
|Trace |0        |Used for frame-based or high-frequency debugging. Intended only for temporary diagnostics.         |
|Debug |1        |Used for technical development information such as registrations, module state, or execution flow. |
|Info  |2        |Used for normal runtime events and successful operations.                                          |
|Warn  |3        |Indicates unexpected but recoverable situations.                                                   |
|Error |4        |Represents failures that prevent a feature or subsystem from functioning correctly.                |
|Fatal |5        |Critical engine failure. Usually results in shutdown or termination.                               |

#### Logger Example

```csharp
// ═══ Engine logger
private readonly ILogger logger;

logger.Debug("INPUT",
    "Input system initialized."
);
```

Avoid excessive logging in frame-based systems unless using Trace.

## XML Summaries

XML summaries are required for:

- public members
- internal engine APIs
- important abstractions

Private or protected members only require summaries when the logic is complex or non-obvious.

### XML Documentation Tags

Use XML tags only when relevant to the subsystem or API design.

Supported tags include:

```csharp
<summary>
<remarks>
<param>
<returns>
<exception>
<example>
<see>
<seealso>
<inheritdoc />
```

### Inherited Documentation

Use inheritdoc when documentation is identical to the implemented interface or base member.

```csharp
<inheritdoc />
```

Avoid duplicating summaries unnecessarily.