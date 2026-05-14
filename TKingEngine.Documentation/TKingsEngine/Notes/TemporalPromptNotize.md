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

### Core

### Infra
- `AssetLoader`
- `OpenGLRenderContext`
- `OpenGLShaderProgram`
- `OpenGLVertexBuffer`
- `OpenGLIndexBuffer`
- `OpenGLTexture2D`
- `OpenGLTextureAtlas`

### Modules
- `IGameContext`
- `InputContextManager`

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
- [ ] Manager entschlacken

Phase 2 — Intern optimieren
- [ ] Registry
- [ ] ActionMap
- [ ] InputAction
- [ ] Resolver
- [ ] eventuell ContextManager
- [ ] Doku verbessern

Phase 3 — Bootstrap verbessern
- [ ] Modulregistrierung
- [ ] bessere Engine Composition
- [ ] weniger God Bootstrap

Ich lese zuerst deinen kompletten bestehenden Code sorgfältig durch, bevor ich irgendetwas vorschlage.Okay. Ich habe deinen kompletten Code gelesen — `EngineLoop`, `EngineLifecycle`, `EngineContext`, `EngineComposition`. Jetzt kann ich dir die ehrliche Diagnose geben und den echten Weg raus zeigen.

Zunächst das Wichtigste: dein `EngineLoop` und `EngineLifecycle` sind bereits sehr gut gebaut. Das ist nicht das Problem. Das Problem sitzt ausschließlich in Root — und es hat einen konkreten Namen.

**Die eigentliche Diagnose:** `EngineComposition` hat ein Typwissens-Problem, kein Strukturproblem. Die 4-Phasen-Struktur (Build/Wire/Validate/Activate) ist richtig. Aber die Klasse kennt jeden konkreten Typ beim Namen — `InputManager`, `SilkNetWindow`, `CursorManager` — und das ist der Keim der God-Class. Mit jedem neuen System wächst sie um 30-50 Zeilen, unweigerlich.

Zuerst das strukturelle Gesamtbild:Jetzt der vollständige Code — alles was du brauchst, kein Platzhalter:

---

### 1. `IEngineLoopBuilder` — das fehlende Interface

Das ist der Kern der Lösung. Dein `EngineLifecycle` bleibt unverändert — wir wrappen ihn nur in ein Interface das Module bekommen dürfen.

```csharp
// TKingEngine.Abstractions/Core/Engine/Loop/IEngineLoopBuilder.cs

namespace TKingEngine.Abstractions.Core.Engine.Loop
{
    /// <summary>
    /// Erlaubt Modulen sich selbst im EngineLoop zu registrieren.
    /// Root sieht nie welche konkreten Systeme registriert werden.
    /// </summary>
    public interface IEngineLoopBuilder
    {
        void RegisterInitializable(IInitializable target);
        void RegisterPreUpdate(IPreTickable target);
        void RegisterUpdate(ITickable target);
        void RegisterPostUpdate(IPostTickable target);
        void RegisterRenderable(IRenderable target);
        void RegisterDisposable(IDisposable target);
    }
}
```

---

### 2. `EngineLoopBuilder` — dünner Wrapper über deinen bestehenden `EngineLifecycle`

```csharp
// TKingEngine.Core/Engine/EngineLoopBuilder.cs

using TKingEngine.Abstractions.Core.Engine.Lifecycle;
using TKingEngine.Abstractions.Core.Engine.Loop;

namespace TKingEngine.Core.Engine
{
    /// <summary>
    /// Adapts EngineLifecycle to IEngineLoopBuilder.
    /// Module rufen Register* auf — nicht Root.
    /// </summary>
    public sealed class EngineLoopBuilder : IEngineLoopBuilder
    {
        private readonly EngineLifecycle _lifecycle;

        public EngineLoopBuilder(EngineLifecycle lifecycle)
        {
            _lifecycle = lifecycle;
        }

        public void RegisterInitializable(IInitializable t)  => _lifecycle.Register(t);
        public void RegisterPreUpdate(IPreTickable t)         => _lifecycle.RegisterPreUpdate(t);
        public void RegisterUpdate(ITickable t)               => _lifecycle.RegisterUpdate(t);
        public void RegisterPostUpdate(IPostTickable t)       => _lifecycle.RegisterPostUpdate(t);
        public void RegisterRenderable(IRenderable t)         => _lifecycle.RegisterRender(t);
        public void RegisterDisposable(IDisposable t)         => _lifecycle.Register(t);
    }
}
```

---

### 3. `IEngineModule` — mit dem Builder in `Activate()`

```csharp
// TKingEngine.Abstractions/Core/Engine/Modules/IEngineModule.cs

using TKingEngine.Abstractions.Core.Engine.Loop;

namespace TKingEngine.Abstractions.Core.Engine.Modules
{
    public interface IEngineModule
    {
        string Name { get; }

        void Build();
        void Wire(IEngineModuleContext ctx);
        void Validate();
        void Activate(IEngineLoopBuilder loop);  // ← Module registrieren sich SELBST
        void Dispose();
    }
}
```

---

### 4. `IEngineModuleContext` — unverändert, komplett

```csharp
// TKingEngine.Abstractions/Core/Engine/Modules/IEngineModuleContext.cs

namespace TKingEngine.Abstractions.Core.Engine.Modules
{
    public interface IEngineModuleContext
    {
        TModule Get<TModule>() where TModule : class, IEngineModule;
        bool TryGet<TModule>(out TModule? module) where TModule : class, IEngineModule;
        bool Has<TModule>() where TModule : class, IEngineModule;
    }
}
```

---

### 5. `EngineModuleContext` — die Implementierung

```csharp
// TKingEngine.Root/Engine/Context/EngineModuleContext.cs

using TKingEngine.Abstractions.Core.Engine.Modules;

namespace TKingEngine.Root.Engine.Context
{
    public sealed class EngineModuleContext : IEngineModuleContext
    {
        private readonly Dictionary<Type, IEngineModule> _modules = new();

        // ════════════════════════════════════════════════════════════
        // NUR ROOT DARF REGISTRIEREN — internal
        // ════════════════════════════════════════════════════════════
        internal void Register<TModule>(TModule module)
            where TModule : class, IEngineModule
        {
            _modules[typeof(TModule)] = module;
        }

        // ════════════════════════════════════════════════════════════
        // READ-ONLY für alle Module
        // ════════════════════════════════════════════════════════════
        public TModule Get<TModule>() where TModule : class, IEngineModule
        {
            if (_modules.TryGetValue(typeof(TModule), out var m))
                return (TModule)m;

            throw new InvalidOperationException(
                $"[ModuleContext] '{typeof(TModule).Name}' nicht registriert."
            );
        }

        public bool TryGet<TModule>(out TModule? module)
            where TModule : class, IEngineModule
        {
            if (_modules.TryGetValue(typeof(TModule), out var raw))
            {
                module = (TModule)raw;
                return true;
            }
            module = default;
            return false;
        }

        public bool Has<TModule>() where TModule : class, IEngineModule =>
            _modules.ContainsKey(typeof(TModule));
    }
}
```

---

### 6. `CoreModule` — Beispiel für ein einfaches Modul

```csharp
// TKingEngine.Root/Engine/Modules/CoreModule.cs

using TKingEngine.Abstractions.Core.Engine.Loop;
using TKingEngine.Abstractions.Core.Engine.Modules;
using TKingEngine.Core.Events;
using TKingEngine.Core.Time;
using TKingEngine.Infrastructure.Logger;

namespace TKingEngine.Root.Engine.Modules
{
    public sealed class CoreModule : IEngineModule
    {
        public string Name => "Core";

        public ConsoleLogger Logger   { get; private set; } = null!;
        public EventBus      EventBus { get; private set; } = null!;
        public TimeManager   Time     { get; private set; } = null!;

        public void Build()
        {
            Logger   = new ConsoleLogger();
            EventBus = new EventBus();
            Time     = new TimeManager();
            Logger.Info("[Core] Built");
        }

        public void Wire(IEngineModuleContext ctx) { }

        public void Validate()
        {
            ArgumentNullException.ThrowIfNull(Logger,   nameof(Logger));
            ArgumentNullException.ThrowIfNull(EventBus, nameof(EventBus));
            ArgumentNullException.ThrowIfNull(Time,     nameof(Time));
        }

        // Core braucht kein Lifecycle-Slot — keine Registrierung nötig
        public void Activate(IEngineLoopBuilder loop) { }

        public void Dispose() { }
    }
}
```

---

### 7. `InputModule` — registriert sich SELBST im Loop

Das ist die entscheidende Klasse. Root sieht `RegisterPreUpdate` nie mehr.

```csharp
// TKingEngine.Root/Engine/Modules/InputModule.cs

using TKingEngine.Abstractions.Core.Engine.Lifecycle;
using TKingEngine.Abstractions.Core.Engine.Loop;
using TKingEngine.Abstractions.Core.Engine.Modules;
using TKingEngine.Infrastructure.Input.SilkNet;
using TKingEngine.Infrastructure.Input.SilkNet.Devices;
using TKingEngine.Modules.Input;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Context;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Root.Engine.Modules
{
    public sealed class InputModule : IEngineModule
    {
        // ════════════════════════════════════════════════════════════
        // WIRED DEPS
        // ════════════════════════════════════════════════════════════
        private CoreModule   _core   = null!;
        private WindowModule _window = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API — andere Module können das lesen
        // ════════════════════════════════════════════════════════════
        public string              Name           => "Input";
        public InputState          State          { get; private set; } = null!;
        public InputRegistry       Registry       { get; private set; } = null!;
        public InputAnalyzer       Analyzer       { get; private set; } = null!;
        public InputContextManager ContextManager { get; private set; } = null!;
        public InputManager        Manager        { get; private set; } = null!;
        public InputQueryService   QueryService   { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        public void Build() { }   // Objekte brauchen Logger aus Core → Wire

        public void Wire(IEngineModuleContext ctx)
        {
            _core   = ctx.Get<CoreModule>();
            _window = ctx.Get<WindowModule>();

            State          = new InputState(_core.Logger);
            Registry       = new InputRegistry(_core.Logger);
            Analyzer       = new InputAnalyzer(State, _core.Logger);
            ContextManager = new InputContextManager(Registry, _core.Logger);
            Manager        = new InputManager(_core.Logger, State, Analyzer, Registry);
            QueryService   = new InputQueryService(Registry, ContextManager);
        }

        public void Validate()
        {
            ArgumentNullException.ThrowIfNull(Manager,      nameof(Manager));
            ArgumentNullException.ThrowIfNull(QueryService, nameof(QueryService));
        }

        public void Activate(IEngineLoopBuilder loop)
        {
            // ⚡ SILK.NET CONSTRAINT — erst nach Window-Loaded erlaubt
            var inputContext = _window.Window.CreateInput();
            var devices = SilkNetInputFactory.Create(
                inputContext,
                _core.Logger,
                new InputDeviceConfig
                {
                    EnableKeyboard = true,
                    EnableMouse    = true,
                    EnableGamepad  = false
                }
            );

            Manager.AttachDevices(devices);

            // ════════════════════════════════════════════════════════
            // SELBST-REGISTRIERUNG — Root sieht das nie
            // ════════════════════════════════════════════════════════
            loop.RegisterInitializable((IInitializable)Manager);
            loop.RegisterPreUpdate(Manager);
            loop.RegisterPostUpdate(Manager);
            loop.RegisterDisposable((IDisposable)Manager);
            loop.RegisterDisposable((IDisposable)QueryService);

            _core.Logger.Info("[Input] Activated");
        }

        public void Dispose() { }   // via loop.RegisterDisposable bereits registriert
    }
}
```

---

### 8. `CursorModule` — optional, null-safe

```csharp
// TKingEngine.Root/Engine/Modules/CursorModule.cs

using TKingEngine.Abstractions.Core.Engine.Loop;
using TKingEngine.Abstractions.Core.Engine.Modules;
using TKingEngine.Infrastructure.Cursor;
using TKingEngine.Infrastructure.Input.SilkNet.Devices.Mouse;
using TKingEngine.Modules.Cursor;

namespace TKingEngine.Root.Engine.Modules
{
    public sealed class CursorModule : IEngineModule
    {
        private CoreModule   _core   = null!;
        private WindowModule _window = null!;
        private InputModule  _input  = null!;

        public string         Name    => "Cursor";
        public CursorManager? Manager { get; private set; }  // null wenn kein Mouse

        public void Build() { }

        public void Wire(IEngineModuleContext ctx)
        {
            _core   = ctx.Get<CoreModule>();
            _window = ctx.Get<WindowModule>();
            _input  = ctx.Get<InputModule>();
        }

        public void Validate() { }  // Optional — kein harter Fehler bei fehlendem Mouse

        public void Activate(IEngineLoopBuilder loop)
        {
            var mouse = _input.Manager
                .GetDevices()
                .OfType<MouseDevice>()
                .FirstOrDefault();

            if (mouse?.RawMouse is null)
            {
                _core.Logger.Info("[Cursor] Kein Mouse — übersprungen");
                return;
            }

            Manager = new CursorManager(
                new CursorController(_window.Window, mouse.RawMouse, mouse),
                _core.Logger
            );

            _core.Logger.Info("[Cursor] Activated");
        }

        public void Dispose() => Manager?.Dispose();
    }
}
```

---

### 9. `EngineOrchestrator` — Root als reiner Startknopf

```csharp
// TKingEngine.Root/Engine/EngineOrchestrator.cs

using TKingEngine.Abstractions.Core.Engine.Game;
using TKingEngine.Abstractions.Core.Engine.Modules;
using TKingEngine.Core.Engine;
using TKingEngine.Core.Game;
using TKingEngine.Core.Loop;
using TKingEngine.Root.Engine.Context;
using TKingEngine.Root.Engine.Modules;

namespace TKingEngine.Root.Engine
{
    /// <summary>
    /// Root-Einstiegspunkt. Kennt nur IEngineModule und die Pipeline.
    /// Enthält KEINE Domänen-Logik — nur Orchestrierung.
    /// </summary>
    public sealed class EngineOrchestrator
    {
        private readonly EngineModuleContext _ctx   = new();
        private readonly List<IEngineModule> _order = new();

        // ════════════════════════════════════════════════════════════
        // ENTRY POINT
        // ════════════════════════════════════════════════════════════
        public TKingEngine Build(IGame game)
        {
            RegisterModules();          // einzige Stelle mit Typwissen

            RunPhase("Build",    m => m.Build());
            RunPhase("Wire",     m => m.Wire(_ctx));
            RunPhase("Validate", m => m.Validate());

            return CreateEngine(game);  // Activate kommt nach Window-Loaded
        }

        // ════════════════════════════════════════════════════════════
        // REGISTER — EINZIGE ERLAUBTE STELLE FÜR TYPNAMEN
        // Neues System = nur hier eine Zeile hinzufügen
        // ════════════════════════════════════════════════════════════
        private void RegisterModules()
        {
            Add(new CoreModule());
            Add(new WindowModule());
            Add(new InputModule());
            Add(new CursorModule());
            // Add(new RendererModule());   ← morgen, ohne weiteren Root-Edit
            // Add(new PhysicsModule());
            // Add(new AudioModule());
        }

        // ════════════════════════════════════════════════════════════
        // CREATE ENGINE — Silk.NET Constraint beachten
        // ════════════════════════════════════════════════════════════
        private TKingEngine CreateEngine(IGame game)
        {
            var core   = _ctx.Get<CoreModule>();
            var window = _ctx.Get<WindowModule>();

            var engineCtx = new EngineContext(
                core.EventBus,
                core.Time,
                core.Time,
                window.Manager
            );

            var loop    = new EngineLoop(engineCtx, game, core.Logger);
            var builder = new EngineLoopBuilder(loop.Lifecycle);

            // Activate + Game.Initialize erst NACH Window-Loaded
            // → Silk.NET Input/Window ist erst dann verfügbar
            window.Manager.Loaded += () =>
            {
                // Root ruft nur foreach — weiß nicht was registriert wird
                RunPhase("Activate", m => m.Activate(builder));

                var gameCtx = BuildGameContext(game);
                core.Logger.Info("[Orchestrator] Initializing game");
                game.Initialize(gameCtx);
            };

            core.Logger.Info("[Orchestrator] Engine ready");
            return new TKingEngine(loop);
        }

        // ════════════════════════════════════════════════════════════
        // GAME CONTEXT — erlaubte Ausnahme für IGame-Schnittstelle
        // ════════════════════════════════════════════════════════════
        private GameContext BuildGameContext(IGame game)
        {
            var core   = _ctx.Get<CoreModule>();
            var input  = _ctx.Get<InputModule>();
            var cursor = _ctx.Get<CursorModule>();

            return new GameContext(
                core.Logger,
                input.QueryService,
                input.Registry,
                input.ContextManager,
                cursor.Manager,       // null wenn kein Mouse — GameContext trägt das
                core.Time
            );
        }

        // ════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════
        private void Add<TModule>(TModule module) where TModule : class, IEngineModule
        {
            _ctx.Register(module);
            _order.Add(module);
        }

        private void RunPhase(string name, Action<IEngineModule> phase)
        {
            if (_ctx.TryGet<CoreModule>(out var core))
                core!.Logger.Info($"[Orchestrator] Phase: {name}");

            foreach (var module in _order)
                phase(module);
        }
    }
}
```

---

## Die drei Fragen für die Zukunft — beantwortet

**Hot Reload:** `IEngineModule` bekommt eine optionale `Reload()`-Methode. Orchestrator ruft `module.Dispose()` → `module.Build()` → `module.Wire(_ctx)` → `module.Activate(builder)` für ein einzelnes Modul. Der Rest der Engine läuft weiter. Möglich weil Module sich selbst kennen — Root muss nichts wissen.

**Vulkan statt Silk.NET:** Du erstellst `VulkanWindowModule : IEngineModule` und tauschst in `RegisterModules()` eine Zeile aus: `Add(new VulkanWindowModule())`. `InputModule` und alle anderen ziehen über `ctx.Get<WindowModule>()` — solange `VulkanWindowModule` dieselbe Schnittstelle liefert, merkt keiner etwas.

**DI-Container:** `EngineModuleContext` ist bereits dein leichtgewichtiger Service-Locator. Wenn du später Microsoft.Extensions.DI oder Autofac willst, tauschst du nur `EngineModuleContext` aus — `IEngineModuleContext` bleibt identisch. Kein Modul muss sich ändern.