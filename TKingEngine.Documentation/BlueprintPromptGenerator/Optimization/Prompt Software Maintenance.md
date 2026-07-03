# 'Subsystem Name' Maintenance & Analysis Report

**AI Instructions**

You are analyzing a C# 14 / .NET 10 engine subsystem.

### STRICT RULES

- Use ONLY the provided code
- Do NOT assume missing classes or systems
- Do NOT invent features or architecture
- Follow the described engine architecture exactly
- All suggestions must be compatible with C# 14 / .NET 10

---

## ENGINE ARCHITECTURE RULES

### Layer Constraints

- Abstractions:
  - Must NOT reference any other layer

- Core:
  - Only depends on Abstractions

- Modules:
  - May depend on Core + Abstractions only

- Infrastructure:
  - Only depends on Abstractions
  - Acts as wrapper over external APIs (Silk.NET, Vulkan, etc.)

- Root:
  - Orchestrates everything
  - Must NOT directly depend on Infrastructure internals

---

## ENGINE DESIGN RULES

### Math System
- Use engine math types ONLY:
  - Vec2D / Vec3D / Vec4D
  - Mat4x4
  - Quaternion
- NEVER use Silk.NET math types directly


### Dependency Injection

- NO Microsoft DI
- NO IServiceProvider
- NO ServiceCollection
- NO reflection-based DI

### Allowed DI Pattern

- Manual constructor injection only
- Wiring happens in GameStartup / Bootstrapper
- No hidden resolution
- No singleton service locator

---

### Performance Rules

- No unnecessary allocations in hot paths
- No boxing
- No ArrayList / non-generic collections
- No LINQ in frame-critical code
- Prefer index-based loops over foreach in hot loops

---

### Threading Rules

- Only use threading if explicitly required in code
- Assume MAIN THREAD execution unless stated otherwise
- No hidden async execution
- No background mutation of engine state

## INPUT ANALYSIS SCOPE

Analyze the subsystem for:

- correctness
- architecture violations
- performance issues
- memory risks
- threading issues
- lifecycle / disposal issues
- coupling / dependency leaks

---

## SUBSYSTEM CONTEXT

This subsystem belongs to:
- Layer: (Core / Module / Infrastructure / Root)
- Criticality: (Low / Medium / High / Engine Core)
- Update Frequency: (Frame / Fixed / Event-driven)

---

# OUTPUT FORMAT

## Subsystem Class Overview

Which classes belong to a subsystem

#### Example

- Class 1
- Class 2
- Interface 1
- Enum 1

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority	 | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:-----------:|:--------|:------|:--------------|
| [ ]	| Example.cs   | 🟣 CRITICAL | ...	   | ...   | ...		   |

### Priority Legend
- 🟣 CRITICAL → system-breaking / crash / corruption
- 🔴 HIGH → major architectural or runtime issue
- 🟡 MEDIUM → inefficiency or design weakness
- 🟢 LOW → minor improvement

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority	 | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:-----------:|:--------|:------|:--------------|
| [ ]	| Example.cs   | 🟣 CRITICAL | ...	   | ...   | ...		   |

### Focus Areas

- GC pressure / allocations
- cache inefficiency
- unnecessary loops
- redundant state updates
- unmanaged resource leaks
- GPU / driver bottlenecks (if applicable)

---

## 3. ARCHITECTURAL ISSUES

- Layer violations
- wrong ownership
- dependency leaks
- incorrect module responsibilities
- lifecycle misuse

---

## 4. MEMORY / LIFECYCLE RISKS

- missing Dispose calls
- double disposal risks
- orphaned resources
- unmanaged resource leaks

---

## 5. SUMMARY

- Key issues
- Risk level of subsystem
- Recommended priority order of fixes