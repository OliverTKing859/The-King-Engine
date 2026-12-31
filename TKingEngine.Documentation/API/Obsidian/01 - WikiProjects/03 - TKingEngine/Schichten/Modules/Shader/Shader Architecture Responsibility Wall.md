# Shader Architecture & Responsibility Wall

Diese Regeln sind verbindlich für weitere Shader-Änderungen.

## Schichten

| Schicht | Darf | Darf nicht |
|---|---|---|
| `TKingEngine.API` | Public Shader-, Program-, Variant- und Diagnostics-Verträge | Compiler, Registry, Source Graph oder Vulkan-Typen exponieren |
| `TKingEngine.Root` | Komponenten erzeugen, Dependencies verdrahten, Lifecycle steuern | Source Processing, Compilation, Recomposition oder Artifact Replacement implementieren |
| `TKingEngine.Modules.Shader` | Source Workflow, Compilation Orchestration, Artifact-, Program-, Variant- und Runtime-Verwaltung | Native Vulkan-Ressourcen besitzen |
| `TKingEngine.Internal` | interne Domain-Werte, Contracts und immutable Daten | öffentliche Developer-Workflow-Implementierung oder Backend-Code enthalten |
| `TKingEngine.Graphics` | backend-neutrale Pipeline-, Layout- und Binding-Verträge | Vulkan, Shaderc oder Window/Platform-Typen verwenden |
| `TKingEngine.Modules.Renderer` | Material-Auflösung, Render Submission und Pipeline-Beschreibungen | Shader Compilation oder historische Shader Registries verwalten |
| `TKingEngine.Infrastructure` | Shaderc, SPIR-V Reflection, Vulkan und native Lifetime | Public Game API definieren |

## Shader API

- `IShader` ist der einzige zentrale öffentliche Shader-Einstiegspunkt.
- Es wird kein paralleles `IShaderService` eingeführt.
- Ein Program beschreibt Stage-Komposition.
- Eine Variant gehört eindeutig zu einem Program.
- Artifact-Identitäten bleiben diagnostische Runtime-Details und werden nicht zum normalen Developer-Workflow gemacht; Renderer-Auflösung erfolgt bevorzugt über interne Resolver.
- Program- und Variant-Views werden nur über validierte Registration-/Resolution-Pfade erzeugt.
- Unsupported-Funktionalität muss explizit diagnostiziert werden; leere Rückgaben dürfen keine Fähigkeit vortäuschen.

## Recomposition

```text
HotReloadCoordinator
    → Generation und Worker-Handoff
RuntimeRecompositionCoordinator
    → betroffene Definitionsobjekte und Candidate-Vorbereitung
ProgramComposer
    → Program-Validation
VariantComposer
    → Variant-Validation
RuntimeStateStore
    → gemeinsamer Candidate-Commit oder vollständiger Reject
Renderer / Graphics
    → Pipeline Candidate, Aktivierung und Frame-safe Retirement
```

Eine Generation darf erst sichtbar werden, wenn Artifact, Programs, Variants und die
erforderlichen Pipeline-Candidates erfolgreich vorbereitet sind. Ein Teil-Commit ist nicht zulässig.

## Pipeline und Ownership

- Background Worker erzeugen keine nativen Vulkan-Pipelines.
- Pipeline Creation und Activation laufen im Render-Kontext.
- Alte Pipelines bleiben bis zur Frame Completion verwendbar.
- `Device.WaitIdle()` ist kein normaler Hot-Reload-Mechanismus.
- Renderer und Graphics besitzen native Pipeline-/Layout-Ressourcen; Shader besitzt nur logische Runtime-Zustände.

## Review-Fragen vor Änderungen

1. Liegt die Änderung in der richtigen Schicht?
2. Ist die Verantwortung Source, Compilation, Composition, Runtime, Renderer oder Backend?
3. Wird ein bestehender Active-State atomar oder teilweise verändert?
4. Werden Generation, Artifact-Identität und Pipeline-Cache-Identität konsistent behandelt?
5. Bleibt Last-Known-Good bei jedem Fehler erhalten?
6. Wird eine interne Registry oder ein nativer Typ versehentlich öffentlich?
7. Entsteht ein zweiter Workflow neben dem bestehenden, und ist das ausdrücklich begründet?
8. Werden Ownership, Shutdown und Frame Completion berücksichtigt?
