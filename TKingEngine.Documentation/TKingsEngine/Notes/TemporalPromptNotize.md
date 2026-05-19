# Optimierung der Architektur der TKingEngine

## Was gemacht werden sollte

### Problem 1: ChunkChoord

- ChunkCoord muss Abstrahiert werden.
- Aktuell IChunkChoord wurde erstellt hat aber keine Funktion

### Problem 2: MeshManager ist nicht generisch sondern Voxelartig

- MeshManager ist für das Meshen zuständig
- Lösung: VoxelMeshBuilder unter CyA

### Problem 3: IRenderContext hat keine Verweise

## Summarys / Kommentare fehlen / Consolelogger

### Abstraction
- `IAssetLoader`
- `Geometry`

- `IInputContextService`
- `ICursor`
- `ILogger`
- `LogLevel`

### Core

### Infra
- `LoggerConfig`
- `ConsoleLogger`

### Modules
- `IGameContext`
- `InputContextManager`
- `InputAction`
- `IInputContext`

## Tausch



        /// <summary>
        /// Gets or initializes whether to create an OpenGL debug context.
        /// Debug contexts provide additional error checking and validation, useful during development.
        /// Should be disabled in release builds for better performance.
        /// Default: true in DEBUG builds, false otherwise.
        /// </summary>
#if DEBUG
        public bool DebugContext { get; init; } = true;
#else
        public bool DebugContext { get; init; } = false;
#endif

---

`InputAnalyzer` Advanced Combo system

`InputBinding` `Serialize` Data-driven Input System (JSON / config / editor)

`InputConstant` LongThreshold als Konfigurierbarkeit und nicht Global statisch

`InputActionMap` - PushContext = „lege neuen Input-Layer oben drauf“
                 - PopContext = „entferne obersten Layer“
                 - Stack = automatisches State-Management

Phase 1 — Cleanup
- [X] Cursor rausziehen
- [X] Interfaces splitten
- [X] Manager entschlacken

Phase 2 — Bootstrap verbessern
- [X] Modulregistrierung
- [X] bessere Engine Composition
- [X] weniger God Bootstrap
- [X] Root Scope Rules
- [X] Abstractionen.Core.Engine Namespace optimierungen
- [X] Logger - gehört es zu Infra oder zu Core?

Phase 3 — Optimieren
- [ ] TKingEngine.Root (Logger, Summarys, Commentarys und noch andere Code Optimierungen)
- [X] TKingEngine.Modules.Input (Logger, Summarys, Commentarys und noch andere Code Optimierungen)
- [ ] TKingEngine.Core (Logger, Summarys, Commentarys und noch andere Code Optimierungen)

Phase 4 - Dokumentationen
- [ ] TKingEngine.Root 
- [X] TKingEngine.Modules.Input
- [ ] TKingEngine.Core
- [ ] CyaGame (Input Gameplay Dokumentation, Benutzung)

Phase 5 - Vulkan Renderer