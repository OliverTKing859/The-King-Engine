using Create_your_Adventure.Source.DevDebug;

namespace Create_your_Adventure.Source.KingsEngine.Core
{
    /// <summary>
    /// Controls the deterministic update pipeline with ordered stages.
    /// Systems register into specific stages. The engine calls each stage
    /// in sequence every frame. Dispose runs in LIFO order.
    /// </summary>
    public sealed class EngineLifecycle
    {
        // ════════════════════════════════════════════════════════════
        // STAGE LISTS (ordered — insertion order = execution order)
        // ════════════════════════════════════════════════════════════
        private readonly List<ITickable> preUpdate = [];
        private readonly List<ITickable> update = [];
        private readonly List<ITickable> postUpdate = [];
        private readonly List<IRenderable> render = [];

        // ═══ All disposables in registration order (Dispose = reverse)
        private readonly List<IDisposable> disposables = [];

        // ════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════

        /// <summary>
        /// Registers a tickable system into the PreUpdate stage.
        /// PreUpdate runs first: Time.BeginFrame, Input.BeginFrame.
        /// </summary>
        public void RegisterPreUpdate(ITickable system)
        {
            preUpdate.Add(system);
            ConsoleLogger.Info($"[LIFECYCLE] Registered PreUpdate: {system.GetType().Name}");
        }

        /// <summary>
        /// Registers a tickable system into the Update stage.
        /// Update runs second: Camera, Gameplay, World logic.
        /// </summary>
        public void RegisterUpdate(ITickable system)
        {
            update.Add(system);
            ConsoleLogger.Info($"[LIFECYCLE] Registered Update: {system.GetType().Name}");
        }

        /// <summary>
        /// Registers a tickable system into the PostUpdate stage.
        /// PostUpdate runs third: Mesh rebuild, Visibility, Cleanup.
        /// </summary>
        public void RegisterPostUpdate(ITickable system)
        {
            postUpdate.Add(system);
            ConsoleLogger.Info($"[LIFECYCLE] Registered PostUpdate: {system.GetType().Name}");
        }

        /// <summary>
        /// Registers a renderable system into the Render stage.
        /// </summary>
        public void RegisterRenderable(IRenderable system)
        {
            render.Add(system);
            ConsoleLogger.Info($"[LIFECYCLE] Registered Render: {system.GetType().Name}");
        }

        /// <summary>
        /// Registers a disposable system. Dispose runs in reverse registration order (LIFO).
        /// </summary>
        public void RegisterDisposable(IDisposable system)
        {
            disposables.Add(system);
        }

        // ════════════════════════════════════════════════════════════
        // TICK — called once per frame from GameLoop
        // ════════════════════════════════════════════════════════════

        /// <summary>
        /// Executes all tick stages in order: PreUpdate → Update → PostUpdate.
        /// For fine-grained control, call TickPreUpdate/TickUpdate/TickPostUpdate individually.
        /// </summary>
        public void Tick(double deltaTime)
        {
            TickPreUpdate(deltaTime);
            TickUpdate(deltaTime);
            TickPostUpdate(deltaTime);
        }

        /// <summary>
        /// Runs PreUpdate stage only: Time, Input polling.
        /// </summary>
        public void TickPreUpdate(double deltaTime)
        {
            for (int i = 0; i < preUpdate.Count; i++)
                preUpdate[i].Tick(deltaTime);
        }

        /// <summary>
        /// Runs Update stage only: Camera, Gameplay, World logic.
        /// </summary>
        public void TickUpdate(double deltaTime)
        {
            for (int i = 0; i < update.Count; i++)
                update[i].Tick(deltaTime);
        }

        /// <summary>
        /// Runs PostUpdate stage only: Mesh rebuild, Visibility.
        /// </summary>
        public void TickPostUpdate(double deltaTime)
        {
            for (int i = 0; i < postUpdate.Count; i++)
                postUpdate[i].Tick(deltaTime);
        }

        /// <summary>
        /// Executes all render systems in order.
        /// </summary>
        public void Render()
        {
            for (int i = 0; i < render.Count; i++)
                render[i].Render();
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE — LIFO order
        // ════════════════════════════════════════════════════════════

        /// <summary>
        /// Disposes all registered systems in reverse registration order (LIFO).
        /// </summary>
        public void DisposeAll()
        {
            ConsoleLogger.Info("[LIFECYCLE] Disposing all systems...");

            for (int i = disposables.Count - 1; i >= 0; i--)
            {
                disposables[i].Dispose();
            }

            ConsoleLogger.Info("[LIFECYCLE] All systems disposed");
        }
    }
}
