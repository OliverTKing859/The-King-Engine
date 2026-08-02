namespace TKingEngine.Abstractions.Infrastructure.Logger
{
    /// <summary>
    ///     📑 Categorizes log messages to identify their originating subsystem within the engine architecture.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Log categories allow filtering and targeted routing of diagnostic messages across core,
    ///         infrastructure, module, and API layers.
    ///     </para>
    /// </remarks>
    public enum LogCategory
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // ENGINE LAYER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📑 Architectural abstractions layer.</summary>
        Abstraction,
        /// <summary>⚙️ Core engine systems and runtime execution.</summary>
        Core,
        /// <summary>📑 Concrete infrastructure implementations and hardware wrappers.</summary>
        Infrastructure,
        /// <summary>🧩 Module management, orchestration, and service registries.</summary>
        Module,
        /// <summary>🏗️ Composition root and entry point bootstrapping.</summary>
        Root,

        // ════════════════════════════════════════════════════════════════════════════════
        // TERMS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📑 General hardware and API backend layer.</summary>
        Backend,
        /// <summary>⚙️ High-level engine orchestra and lifecycle systems.</summary>
        Engine,
        /// <summary>🎮 High-level game code and custom application logic.</summary>
        Game,
        /// <summary>🖥️ Vulkan API backend execution and diagnostic layer.</summary>
        Vulkan,

        // ════════════════════════════════════════════════════════════════════════════════
        // MODULES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📑 Camera subsystems and projection pipelines.</summary>
        Camera,
        /// <summary>📑 Cursor management and pointer handling.</summary>
        Cursor,
        /// <summary>⌨️ Input management, device handling, and axis mappings.</summary>
        Input,
        /// <summary>🖥️ Rendering pipeline, pass configurations, and draw commands.</summary>
        Render,
        /// <summary>🪟 Windowing subsystem, surface management, and OS events.</summary>
        Window
    }
}
