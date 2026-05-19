# 'System Name' Documentation

**AI Instructions**

Add documentation only when it improves maintainability, readability, or architectural understanding.

All documentation must be written in English.

Prefer concise technical explanations over long descriptive text.

## Short Description

Short and precise technical overview of the system.
Keep it concise (3–5 sentences max).
Describe what the system does without implementation details.

---

## Purpose

Why does this system exist?
What problem does it solve?
Why is it required in the engine architecture?

---

## Responsibilities

Clearly define what this system IS responsible for.
Responsibilities must be explicit and isolated.

## Nicht-Verantwortlichkeiten

Explicitly define what this system does NOT handle.
Important to prevent feature creep and overengineering.

---

## Ownership

Define object ownership and lifetime rules.

### Owns

Which objects/resources are created and destroyed by this system?

### Does Not Own

Which references/services are only used temporarily or externally managed?
 
### Lifetime

Describe when the system is:
- Created
- Activated
- Disposed
- Recreated (if applicable)

---

## Threading Model

Define threading guarantees and restrictions.

### Thread Affinity

Which thread is this system allowed to run on?

- Main Thread
- Render Thread
- Worker Thread
- Multi-Threaded
- Thread-Agnostic

### Thread Safety

Is the system thread-safe?

- Yes / No / Partial

## Synchronization Rules

Describe synchronization requirements.

- Locks
- Atomic operations
- Concurrent collections
- Immutable data
- Double buffering
- Message queues

## Restrictions

Important threading constraints.

- Must never block the main thread
- Must not access GPU resources outside render thread
- No async operations during shutdown
- etc.

---

## Architektur

High-level architecture overview.

### Layer

Which architectural layer does this belong to?

#### Examples:
- Abstractions
- Core
- Modules
- Infrastructure
- Root

### Design Style

Describe the architectural style.

#### Examples:

- OOP
- ECS
- Data-Oriented
- Event-Driven
- Service-Based
- Pipeline-Based

### Data Flow

Explain how data moves through the system.

#### Example:
Input → Analyzer → Registry → Query Service → Gameplay

---

## Core Data Structures

Define important structs, classes, handles, registries, caches, etc.

#### Example:
```CSharp
struct ExampleData
{
    public int Id;
    public Vector3 Position;
}
```

### Important Structures

---

## System Pipeline

> Use only if the system has a meaningful execution flow.

### Pipeline Diagram

```mermaid
graph TD
    A[Input] --> B[Processing]
    B --> C[Validation]
    C --> D[Runtime Execution]
    D --> E[Output]
```

### Pipeline Description

1. Input data enters the system.
2. The data is validated and transformed.
3. Runtime execution processes the data.
4. Output is forwarded to dependent systems.
5. Failure cases trigger warnings/errors.

### Failure Paths

Describe important error scenarios.

---

## Inputs / Outputs

### Inputs

Which data enters the system?

### Outputs

Which data leaves the system?

---

## Dependencies

### Internal Dependencies

Engine systems or modules this system depends on.

### External Dependencies

External libraries/frameworks/apis.

---

## State & Determinism

### Stateful

Does the system maintain runtime state?

- Yes / No

### Deterministic

Does identical input always produce identical output?

- Fully Deterministic
- Partially Deterministic
- Non-Deterministic

### Frame Dependency

Is execution tied to frame timing?

- Frame-Dependent
- Fixed-Timestep
- Independent

### Randomness

Is randomization allowed?

- Yes / No
- Seeded / Non-Seeded

---

## Performance Characteristics

### Complexity

Expected complexity.

#### Examples:
- O(1)
- O(n)
- O(log n)

### Allocation Rules

Runtime allocation policy.

#### Examples:
- No per-frame allocations
- Object pooling required
- Stack allocation preferred
- Cache-friendly iteration

### Hot Paths

Performance-critical sections.

---

## Constraints (falls vorhanden)

### Technical Constraints

### Memory Constraints

### API Constraints

### Platform Constraints

- Windows only
- Vulkan/OpenGL restrictions
- Silk.NET limitations
- etc.

---

## Error Handling

### Recoverable Errors

Errors the system can safely continue from.

### Fatal Errors

Errors that require shutdown or abort.

### Validation Rules

Required invariants and validation checks.

---

## Edge Cases

Important unusual situations.

- Empty registries
- Missing devices
- Duplicate registration
- Invalid handles
- Race conditions
- Lost graphics context
- etc.

---

## Extensibility

Explain how the system can be extended safely.

### Supported Extension Points

-
-
-

### Unsafe Modifications

Changes likely to break architecture or performance.

---

## Security & Safety Rules

Optional section for sensitive systems.

#### Examples:
- No unsafe pointer exposure
- Validate external input
- Prevent double disposal
- Restrict unmanaged memory access

## Long Description

Detailed explanation of the complete system behavior.
Can include:
- Internal architecture
- Runtime behavior
- Lifecycle flow
- Memory ownership
- Optimization strategy
- Design philosophy
