# 'Subsystem Name' Documentation

**AI Instructions**

Add documentation only when it improves maintainability, readability, or architectural understanding.

All documentation must be written in English.

Prefer concise technical explanations over long descriptive text.

## Subsystem Class Overview

Which classes belong to a subsystem

#### Example

- Class 1
- Class 2
- Interface 1
- Enum 1

## Summary

Provide a short technical overview of the subsystem.

Explain:

- its primary purpose
- why it exists
- which engine problem it solves

Keep this section concise.

---

## Responsibilities

Describe the exact responsibilities of the subsystem.

#### Examples:
- state management
- event routing
- lifecycle orchestration
- input processing
- rendering coordination

### Non-Responsibilities

Explicitly describe what the subsystem does not handle.

This section is important to avoid architectural leakage and responsibility overlap.

#### Examples:
- does not own rendering resources
- does not perform physics simulation
- does not manage memory lifetime
- does not create gameplay logic

---

## Inputs / Outputs

### Inputs

Describe which data, events, or dependencies enter the subsystem.

#### Examples:
- user input
- engine events
- delta time
- window callbacks
- device state
- 
### Outputs

Describe which data, state changes, or events the subsystem produces.

#### Examples:
- processed input actions
- lifecycle events
- render commands
- updated state snapshots

---

## Pipeline

Use only for systems with multi-stage execution flow.

Describe the execution order step-by-step.

#### Example:
- Poll devices
- Analyze state transitions
- Process action maps
- Dispatch events

##### Optional:
- include error handling flow
- include lifecycle ordering
- include threading notes

---

## Dependencies

List internal engine systems or external libraries required by the subsystem.

#### Examples:
- Silk.NET
- OpenGL
- EventBus
- InputRegistry
- EngineLifecycle

---

## Notes

#### Optional section for:
- performance considerations
- threading assumptions
- ownership rules
- disposal behavior
- architectural constraints

Use this section sparingly.