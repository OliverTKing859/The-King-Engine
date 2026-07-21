# XML Class Dokumentation 

**AI Instructions**

Add the following elements where appropriate:

* Comments
* Logger entries
* Summaries

All comments, summaries, and logger messages must be written in English.

---

## CODE ALIGNMENT

TKingEngine uses vertical alignment for related declarations and assignments to improve readability and visual scanning.

When multiple variables, parameters, fields, or assignments belong to the same logical block, they should be aligned so that identifiers, assignment operators, and values form clean visual columns.

This rule applies only within the same logical code block.

### Example

#### Field Alignment

```csharp
// ═══ 🧠 Engine Logger
private readonly ILogger         logger;

// ═══ ⚙️ Engine Input State
private readonly InputState      state;

// ═══ ⚙️ Engine Input Analyzer
private readonly InputAnalyzer   analyzer;

// ═══ ⚙️ Engine Input Registry
private readonly InputRegistry   registry;

// ═══ ⚙️ Engine Input Query Service
private readonly InputQueryService queryService;

```

#### Constructor Parameter Alignment

```csharp
public InputManager(
    ILogger           logger,
    InputState        state,
    InputAnalyzer     analyzer,
    InputRegistry     registry,
    InputQueryService queryService)
{
// Assignment Alignment
this.logger       = logger;
this.state        = state;
this.analyzer     = analyzer;
this.registry     = registry;
this.queryService = queryService;
}

```

#### Local Variable Alignment

```csharp
var actionMap     = registry.GetMap(name);
var contextHandle = InputContext.Gameplay;
var priority      = actionMap.Priority;

```

### Rules

* Align declarations only inside the same logical block.
* Align constructor assignments whenever multiple assignments appear together.
* Align field declarations when several fields of similar purpose are grouped together.
* Do not insert excessive spacing across unrelated code sections.
* Readability takes priority over strict alignment.
* Small blocks containing one or two declarations do not require alignment.
* When a new declaration is added to an aligned block, the entire block should be realigned.
* The assignment operator (=) should form a consistent vertical column whenever practical.

The goal is to make large engine systems easier to scan and maintain without affecting functionality.

---

## WRAPPING & LINE BREAKS

To maintain clean and scanable code structures, long declarations, assignments, and returns must be wrapped across multiple lines rather than written as a single continuous line. 

### Rules

* **Return Statements:** When returning new wrapped instances or complex expressions, place the arguments or body on a new indented line.
* **Class Inheritances:** Place the colon (`:`) and the base interface/class on a new indented line below the class definition.
* **Constructor Parameters & Multi-line Bodies:** Wrap parameters cleanly and place simple assignments inside a multi-line body if they enhance clarity.

### Examples

#### Wrapped Return Statement
```csharp
// ❌ Avoid single-line chaining for complex returns
return new SilkNetNativeWindowHandle(native);

//  Clean wrapped format
return new SilkNetNativeWindowHandle(
    native
);

```

#### Wrapped Class Inheritance

```csharp
// ❌ Avoid pushing inheritances far to the right
public sealed class InputBackendFactory : IInputBackendFactory

//  Clean wrapped format
public sealed class InputBackendFactory :
    IInputBackendFactory

```

#### Wrapped Constructor & Body

```csharp
// ❌ Avoid squeezing parameters and logic onto one line
public SilkNetWindowInputContext(IInputContext native) { Native = native; }

//  Clean wrapped format
public SilkNetWindowInputContext(
    IInputContext native
)
{
    Native = native;
}

```

---

## Comment System

TKingEngine uses a structured visual comment style to improve readability and navigation inside large systems.

### Inline Comment Style

```csharp
// ═══ Comment

```

Inline comments are used as visual markers for important implementation details, engine behavior, or non-obvious logic.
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
// SECTION HEADER
// ════════════════════════════════════════════════════════════

```

These headers improve navigation and maintain consistent structure across the engine.

#### Common Section Layout

```csharp
// FIELDS
// PUBLIC / PROPERTIES
// CONSTRUCTOR
// CONTEXT SYSTEM
// HELPER

```

Not every class requires all sections. The structure depends on the responsibility of the class.

#### FIELDS

Contains private, readonly, and internal state fields.

* **Rule:** Every comment must be prefixed with a fitting structural emoji (e.g., `🧠`, `⚙️`, `📦`) to visually define the field's purpose.

```csharp
// ═══ 🧠 Console logger
private readonly ILogger logger;

// ═══ 📦 Marks cached data as outdated
private bool dirty = true;

```

#### PUBLIC / PROPERTIES (and Methods)

Contains public-facing properties, APIs, or state exposure.

* **Rule:** Comments and single-line summaries above properties and public methods must begin with a fitting structural emoji.

```csharp
/// <summary>
///     🚀 Gets the currently active cursor mode.
/// </summary>
public EngineCursorMode CurrentMode
    => controller.CurrentMode;

```

#### **Example:** *CONSTRUCTOR*

Used when the class requires dependency injection or runtime initialization.

```csharp
/// <summary>
///     Initializes a new instance of the InputManager class.
/// </summary>
public InputManager(
    ILogger    logger,
    InputState state)
{
    this.logger = logger;
    this.state  = state;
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
/// <summary>
///     🔄 Enables the specified input context within the system.
/// </summary>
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
It is designed for structured, category-based logging with optional class/context information to provide clear runtime traceability.

### Log Levels

| Level | Priority | Description |
| --- | --- | --- |
| Trace | 0 | Used for frame-based or high-frequency debugging. Intended only for temporary diagnostics. |
| Debug | 1 | Used for technical development information such as registrations, module state, or execution flow. |
| Info | 2 | Used for normal runtime events and successful operations. |
| Warn | 3 | Indicates unexpected but recoverable situations. |
| Error | 4 | Represents failures that prevent a feature or subsystem from functioning correctly. |
| Fatal | 5 | Critical engine failure. Usually results in shutdown or termination. |

#### Logger Example

```csharp
// ═══ 🧠 Console Logger
private readonly ILogger logger;
// ═══ 📦 Logging Category
private static readonly LogCategory LogCategory = LogCategory.Input;
// ═══ 🧭 Logging Context
private static readonly string LogContext = "ActionMap";

logger.Debug(
    LogCategory,
    LogContext,
    "Input system initialized."
);

```

### Exception Handling Rules

All exceptions must be explicitly logged using the logger system.

* Use **Warn** when the system can continue execution safely.
* Use **Error** when a failure causes a subsystem or feature to stop functioning or crash.
* Use **Fatal** only for critical engine failures that require shutdown or termination.

#### Example:

##### High-Level

```csharp
try
{
    InitializeVulkan();
}
catch (Exception ex)
{
    logger.Error(
        LogCategory.Vulkan,
        "LogContext",
        "Vulkan initialization failed.",
        ex
    );
}

```

##### Low-Level

```csharp
if (!InitializeVulkan())
{
    logger.Error(LogCategory.Vulkan, "LogContext", "Vulkan initialization failed.");
    return false;

    throw new InvalidOperationException(
        $"{LogCategory}:{ LogContext} Vulkan initialization failed."
    );
}

```

---

### Logging Guidelines

* Avoid excessive logging in frame-based systems unless using **Trace**.
* Debug logs should be used for development and subsystem state tracking only.
* Always prefer structured categories (`LogCategory + LogContext`) over raw string concatenation.
* Keep logging consistent across all engine modules.

---

## XML Summaries

XML summaries are required for:

* public members
* internal engine APIs
* important abstractions

Private or protected members only require summaries when the logic is complex or non-obvious.

### 🧠 Emoji Usage in XML Summaries (IMPORTANT RULE)

Emojis are **allowed and required inside XML summaries** for fields, public properties, and methods, following strict semantic constraints:

#### Allowed Usage

* Only for **categorical marking**
* Only when improving scanability
* Only in **engine-level or diagnostic APIs**

#### Recommended Cases

#### Empfohlene Fälle

|  Emoji  |                          Meaning                           |     |
| :-----: | :--------------------------------------------------------: | --- |
| *Topic* |                        **Classes**                         |     |
|   🧱    |                         *Classes*                          |     |
|   🤝    |                        *Interfaces*                        |     |
|   🏛️   |                        *Abstracts*                         |     |
|   📋    |                         *Structs*                          |     |
|   🌍    |                   *Union* (later C# 15)                    |     |
|   🐣    |                       *Constructor*                        |     |
|         |                                                            |     |
| *Topic* |                   **Function Keywords**                    |     |
|   ⚙️    |    *System Logic, Engine Systems, Methods / Funktions*     |     |
|   🧠    |                  *Orchestrator, Manager*                   |     |
|   🛠️   |                    *Resolver, Backend*                     |     |
|   📦    |            *Data, State, Configuration, Cache*             |     |
|   🩷    |                        *Lifecycle*                         |     |
|   📒    |                         *Context*                          |     |
|   🎆    |                          *Events*                          |     |
|   👋    |                       Helper Methods                       |     |
|   📄    |                     *Names Properties*                     |     |
|   📜    |                    *Registry, Register*                    |     |
|   🐍    |                   *Pipeline, Data flow*                    |     |
|   🔄    |                 *Updates, Processing Loop*                 |     |
|   🗺️   |                *Maps, Actionmaps, Mapping*                 |     |
|   🚀    |          *Performance, Runtime APIs, Fast Paths*           |     |
|   🧭    |                   *Navigation, Routing*                    |     |
|    ⌛    |            *Frame, Deltatime, Accumulated time*            |     |
|   🕰️   |                          *Ticks*                           |     |
|   ⏱️    |                       *Fixed Ticks*                        |     |
|   🔍    |                      *Search, Lookup*                      |     |
|   📺    |                          *Noise*                           |     |
|         |                                                            |     |
| *Topic* |                     **Text Keywords**                      |     |
|   📔    |                         *Pattern*                          |     |
|   📰    |                      *Section Header*                      |     |
|   💬    |                        *Commentary*                        |     |
|   🎲    |                       *Block, Voxel*                       |     |
|   📂    |                          *Usings*                          |     |
|   🗂️   |                        *Structure*                         |     |
|   🧩    |                         *Example*                          |     |
|         |                                                            |     |
| *Topic* |                    **Threads Keywords**                    |     |
|   ⚠️    |          *Limitations, Warnings, Critical Notes*           |     |
|   ♻️    |                       *Thread Safe*                        |     |
|    ⛔    |                     *Main Thread Only*                     |     |
|   🔒    |                 *Internally Synchronized*                  |     |
|         |                                                            |     |
| *Topic* |                    **Module Lifecycle**                    |     |
|   🏗️   |     *Create(), Factory, Build, Instanz, Architecture*      |     |
|   🔌    |                      *Wire, Wireable*                      |     |
|    ✅    |                  *Validate, Validatable*                   |     |
|   🚀    |                  *Activate, Activatable*                   |     |
|   🔁    |                   *Runtime, Runtimable*                    |     |
|   🧹    |              *Dispose, Disposable, Destroy()*              |     |
|         |                                                            |     |
| *Topic* |                    **Module Keywords**                     |     |
|   🧩    |             *Module, IModule, ModuleContext,*              |     |
|   📚    |               *More Module, ModuleRegistry*                |     |
|   🧷    |         *Service, IModuleServices, ModuleService*          |     |
|   🧺    | *ServiceRegistry, IModuleServiceRegistry, ServiceRegistry* |     |
|   📊    |               *List Modules, Modules Order*                |     |
|         |                                                            |     |
| *Topic* |                       **Properties**                       |     |
|   🔼    |                 *bool, Enabled Properties*                 |     |
|   🚩    |                *Is(...) Properties, Dirty*                 |     |
|   🔽    |                   *Disabled Properties*                    |     |
|   🎚️   |                           *bool*                           |     |
|         |                                                            |     |
| *Topic* |                      **Input Topic**                       |     |
|   ⌨️    |                         *Keyboard*                         |     |
|   🖱️   |                          *Mouse*                           |     |
|   🎮    |                 *Game controller, Gamepad*                 |     |
|   🕹️   |              *Joystick, Controller Joysticks*              |     |
|         |                                                            |     |
| *Topic* |                       **Window Topic                       |     |
|   🪟    |                          *Window*                          |     |

> For certain texts, please insert an appropriate emoji.
> For example: “key.held” is `🔥` because it revs up the CPU.

#### Forbidden Usage

* decorative emoji usage
* multiple emojis per summary
* emojis in low-level SDK/public API noise
* replacing technical meaning with emoji

---

### Rule of Thumb

> Emojis in XML summaries must *clarify structure*, not decorate text.

---

### Example

```csharp
/// <summary>
///     ⚙️ Central composition root responsible for constructing,
///     wiring, validating, and activating all engine modules.
/// </summary>

```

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

### XML Documentation Formatting

Format XML documentation for readability in the source code.
Do not write long summaries, remarks, descriptions, or examples as a single continuous block of text.
Prefer wrapping content across multiple lines and aligning indentation consistently with the surrounding code.

```csharp
/// <summary>
///     ⚙️ Central composition root responsible for constructing,
///     wiring, validating, and activating all engine modules.
/// </summary>

```

#### Single-Line Summaries (Short Messages / Properties / Public Fields)

For public properties, simple fields, or very short, self-explanatory messages, collapse the XML summary into a **single line** to reduce visual noise and save vertical space. **Ensure the matching emoji is placed right at the beginning.**

```csharp
/// <summary>📦 The unique identifier for the engine instance.</summary>
public Guid InstanceId { get; init; }

/// <summary>🚀 Gets a value indicating whether the engine is currently running.</summary>
public bool IsRunning { get; private set; }

```

#### Larger Documentation Blocks

For larger documentation blocks:

* Use indentation inside XML tags.
* Wrap long sentences across multiple lines.
* Separate logical sections with empty XML lines when appropriate.
* Use `<para>` elements for distinct paragraphs.
* Keep list items vertically aligned and easy to scan.
* Favor source-code readability over minimizing line count.

```csharp
/// <remarks>
///     <para>
///         The orchestrator executes the engine startup lifecycle
///         in multiple phases.
///     </para>
///     
///     <list type="number">
///         <item>
///             <description>
///                 Register engine modules.
///             </description>
///         </item>
///     </list>
/// </remarks>

```

The goal is to keep XML documentation visually consistent with the surrounding codebase and easy to maintain during code reviews.

### 🧵 Thread Marking Rule (MANDATORY UNDER CLASS SUMMARIES)

A thread marker is REQUIRED directly under every XML <summary>
for public classes and internal engine APIs that are non-trivial.

This marker defines the execution or processing context of the class
within the engine (e.g. update loop, rendering, IO, simulation).

#### RULES:

- Must be placed immediately AFTER the XML summary block
- Must NOT be omitted for engine-relevant or non-trivial classes
- Must describe the primary execution thread/context
- Must NOT be decorative or optional
- Must use one consistent naming style across the codebase
- 
#### FORMAT:

```csharp
<summary>
    ⚙️ Handles core simulation update logic.

    🧵 Thread: Simulation / Main Update Loop
</summary>

```

! Drag the emoji sliders at the top !

#### ALLOWED THREAD VALUES:

- Main Thread
- Render Thread
- Simulation Thread
- IO Thread
- Worker Thread
- Unknown / Unspecified (only if truly unavoidable)

#### STRICT RULES:

- Do NOT assign multiple threads unless explicitly designed as a pipeline
- Do NOT omit the thread marker when context is known
- Do NOT use decorative or unrelated text
- Always prefer clarity over brevity

### Inherited Documentation

Use inheritdoc when documentation is identical to the implemented interface or base member.

```csharp
<inheritdoc />

```

Avoid duplicating summaries unnecessarily.
