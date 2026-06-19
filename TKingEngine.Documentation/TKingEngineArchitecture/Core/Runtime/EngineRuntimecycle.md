# Definition of the Engine Lifecycle

## Build

Builds all modules and initializes their internal basic structures.
No dependencies or external links are used at this stage.

---

## Wire

Connects modules to one another and resolves all dependencies via the ModuleContext.
No logic is executed; only references are set.

---

## Validate

Checks the complete consistency of all modules after wiring.
Ensures that all required dependencies are present and correctly initialized.

---

## Activate

Initializes system-level or hardware-dependent resources (e.g., GPU, window, device handles).
Modules transition to a “ready-to-run” state.

---

## Runtime

Integrates modules into the running engine loop.
Registers update, render, and event callbacks and activates the actual runtime behavior.

---

## Dispose

Destroys all modules and their resources in the reverse order of initialization and safely releases all native and managed resources.

Translated with DeepL.com (free version)