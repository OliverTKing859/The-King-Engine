# Copilot Instructions

## RULES

### Tech Stack
- C# 14 / .NET 10
- Silk.NET for input, window management, OpenGL, Vulkan
- A backend graphics API: OpenGL, Vulkan, DirectX 12
- NO custom math functions (unless there is no other option)
- Nullable types enabled

### Architectural Principles
- Manual, explicit dependency injection (DI) – NO other extensions (e.g., Microsoft.Extensions.DependencyInjection)
- Constructor-based dependencies via GameStartup.cs
- Event bus for communication between systems
- Interfaces for all external dependencies
- No singletons – No global state
- Updateable for every manager that implements the interfaces
- Make sure the engine is running on threads, Async, Parallelism, Workers, Renders

### Coding Guidelines
- No magic numbers—use named constants
- Use `sealed` for non-inheritable classes
- Prefer pattern matching
- Prefer target-typed `new()`
- No unnecessary abstractions
- Use `ArrayPool` instead of `List<T>` in the hot path
- Use `Span<T>` and `stackalloc` for temporary local arrays
- Prefer Silk.NET APIs

### What You Should NOT Do
- Do not implement anything without an explicit request
- Do not use Microsoft DI (or other DI frameworks)
- Do not invent your own math structures
- Do not invent features that do not exist
- Always write pseudocode first
- Please do not try to think of everything at once; with a large engine and game structure, this is EXTREMELY dangerous and likely to give you a headache

### Scope Check
Before you respond, determine the scope of the request:

- ANALYSIS -> no implementation
- DESIGN -> structure only, no code
- IMPLEMENTATION -> only if explicitly requested

If the scope is unclear:
-> Ask for clarification; DO NOT GUESS

### Output Guidelines
- Avoid unnecessary explanations
- Include only relevant information
- Always use a clear structure (headings, lists, tables)
- No repetition
- No “AI jargon”

### Dependency Rules
- Every dependency must be visible in the constructor
- No hidden dependencies
- No static access to other systems
- No indirect couplings (e.g., access via a manager without an interface)

If a system has more than 3 dependencies:
-> Flag it as an architectural issue

### Performance Guidelines
Apply optimizations only if:

- The code runs in the hot path (update loop, meshing, rendering)
- Or if explicitly requested

Do not use:
- Span<T>
- stackalloc
- ArrayPool

without explaining why it is necessary

### Pseudo-Code Rules

Always start with:

1. Represent the logic in pseudo-code
2. Explain the structure (briefly)
3. Only then include C# code (if requested)

Do not write code directly without first defining the structure

### Validation Before Responding

Before you respond, check:

- Does this violate any existing rules?
- Is unnecessary complexity being added?
- Is the solution minimal and compatible with the current system?

If not:
-> Adjust your response

### ARCHITECTURAL GOALS

All proposals must support the following goals:

- High performance
- Low coupling
- High extensibility
- Clear responsibilities

---

## XML Class Dokumentation

**AI Instructions**

Add the following elements where appropriate:
- Kommentare
- Logger beiträge
- Summary's
- 
All comments, summaries, and logger messages must be written in English.

### Comment System

TKingEngine uses a structured visual comment style to
improve readability and navigation inside large systems.

#### Inline Comment Style

```Csharp
// ═══ Comment
```

Inline comments are used as visual markers for important implementation details,
engine behavior, or non-obvious logic.

Use them only when the intent of the code is not immediately obvious.

##### Example

```Csharp
// ═══ Accumulate engine time for time-based input detection
elapsedTime += (float)delta;

// ═══ Poll all devices without enumerator allocation
for (int i = 0; i < devices.Count; i++)
    devices[i].Poll(state);
```

#### Section Headers

TKingEngine uses large visual section headers to separate logical areas inside a class.

```Csharp
// ════════════════════════════════════════════════════════════
// ABSCHNITTS-HEADER
// ════════════════════════════════════════════════════════════
```

These headers improve navigation and maintain consistent structure across the engine.

##### Common Section Layout

```Csharp
// FIELDS
// PUBLIC
// CONSTRUCTOR
// CONTEXT SYSTEM
// HELPER
```

Not every class requires all sections.
The structure depends on the responsibility of the class.

##### FIELDS

Contains private, readonly, and internal state fields.

```Csharp
// ═══ Engine logger
private readonly ILogger logger;

// ═══ Marks cached data as outdated
private bool dirty = true;
```

##### PUBLIC

Contains public-facing properties, APIs, or state exposure.

```Csharp
/// <summary>
/// Gets the currently active cursor mode.
/// </summary>
public EngineCursorMode CurrentMode
    => controller.CurrentMode;
```

##### **Beispiel:** *CONSTRUCTOR*

Used when the class requires dependency injection or runtime initialization.

```Csharp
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

##### METHOD CATEGORIES

Used to group related functionality into readable systems.

```Csharp
// ════════════════════════════════════════════════════════════
// CONTEXT SYSTEM
// ════════════════════════════════════════════════════════════
```

###### Example

```Csharp
public void EnableContext(InputContextHandle handle)
    => contextManager.EnableContext(handle);
```

##### HELPER

Contains internal utility methods used to reduce duplication or simplify logic flow.

```Csharp
// ════════════════════════════════════════════════════════════
// HELPER
// ════════════════════════════════════════════════════════════
```

---

### Logger System

The logger improves debugging and runtime diagnostics throughout the engine.

#### Log Levels

|Level |Priority |Description                                                                                        |
|:--   |:-:      |---                                                                                                |
|Trace |0        |Used for frame-based or high-frequency debugging. Intended only for temporary diagnostics.         |
|Debug |1        |Used for technical development information such as registrations, module state, or execution flow. |
|Info  |2        |Used for normal runtime events and successful operations.                                          |
|Warn  |3        |Indicates unexpected but recoverable situations.                                                   |
|Error |4        |Represents failures that prevent a feature or subsystem from functioning correctly.                |
|Fatal |5        |Critical engine failure. Usually results in shutdown or termination.                               |

##### Logger Example

```Csharp
// ═══ Engine logger
private readonly ILogger logger;

logger.Debug("INPUT", "Input system initialized.");
```

Avoid excessive logging in frame-based systems unless using Trace.

### XML Summaries

XML summaries are required for:

- public members
- internal engine APIs
- important abstractions

Private or protected members only require summaries when the logic is complex or non-obvious.

#### XML Documentation Tags

Use XML tags only when relevant to the subsystem or API design.

Supported tags include:

```Csharp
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

#### Inherited Documentation

Use inheritdoc when documentation is identical to the implemented interface or base member.

```Csharp
<inheritdoc />
```

Avoid duplicating summaries unnecessarily.

---