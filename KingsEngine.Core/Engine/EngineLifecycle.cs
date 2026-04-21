using TKingEngine.Abstractions.Engine.Core;

namespace TKingEngine.Core.Engine
{
    public sealed class EngineLifecycle
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly List<IInitializable> initializables = [];
        private readonly List<IDisposable> disposables = [];
        private readonly List<ITickable> preUpdate = [];
        private readonly List<ITickable> update = [];
        private readonly List<ITickable> postUpdate = [];
        private readonly List<IRenderable> render = [];

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public EngineLifecycle() { }

        // ════════════════════════════════════════════════════════════
        // REGISTRIERUNG
        // ════════════════════════════════════════════════════════════
        public void Register(IInitializable system) 
            => initializables.Add(system);

        public void Register(IDisposable system)
            => disposables.Add(system);

        public void RegisterPreUpdate(ITickable system)
            => preUpdate.Add(system);

        public void RegisterUpdate(ITickable system)
            => update.Add(system);

        public void RegisterPostUpdate(ITickable system)
            => postUpdate.Add(system);

        public void RegisterRender(IRenderable system)
            => render.Add(system);

        // ════════════════════════════════════════════════════════════
        // EXECUTION
        // ════════════════════════════════════════════════════════════
        // ═══ Initialization
        public void InitializeAll()
        {
            for (int i = 0; i < initializables.Count; i++)
                initializables[i].Initialize();
        }

        // ═══ Disposing
        public void DisposeAll()
        {
            for (int i = disposables.Count - 1; i >= 0; i--)
                disposables[i].Dispose();
        }

        // ═══ PreUpdate   → Input, Time
        public void TickPre(double delta)
        {
            for (int i = 0; i < preUpdate.Count; i++)
                preUpdate[i].Tick(delta);
        }

        // ═══ Update      → Gameplay, Camera
        public void TickUpdate(double delta)
        {
            for (int i = 0; i < update.Count; i++)
                update[i].Tick(delta);
        }

        // ═══ PostUpdate  → Cleanup, Mesh rebuild
        public void TickPost(double delta)
        {
            for (int i = 0; i < postUpdate.Count; i++)
                postUpdate[i].Tick(delta);
        }

        // ═══ Render      → Rendering
        public void Render(double alpha)
        {
            for (int i = 0; i < render.Count; i++)
                render[i].Render(alpha);
        }
    }
}