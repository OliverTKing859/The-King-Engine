using TKingEngine.Abstractions.Engine.Core;
using TKingEngine.Abstractions.Engine.Core.Tick;

namespace TKingEngine.Core.Engine
{
    public sealed class EngineLifecycle
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly List<IInitializable> initializables = [];
        private readonly List<IDisposable> disposables = [];
        private readonly List<IPreTickable> preTickable = [];
        private readonly List<ITickable> tickable = [];
        private readonly List<IPostTickable> postTickable = [];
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

        public void RegisterPreUpdate(IPreTickable system)
            => preTickable.Add(system);

        public void RegisterUpdate(ITickable system)
            => tickable.Add(system);

        public void RegisterPostUpdate(IPostTickable system)
            => postTickable.Add(system);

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
            for (int i = 0; i < preTickable.Count; i++)
                preTickable[i].TickPre(delta);
        }

        // ═══ Update      → Gameplay, Camera
        public void TickUpdate(double delta)
        {
            for (int i = 0; i < tickable.Count; i++)
                tickable[i].Tick(delta);
        }

        // ═══ PostUpdate  → Cleanup, Mesh rebuild
        public void TickPost(double delta)
        {
            for (int i = 0; i < postTickable.Count; i++)
                postTickable[i].TickPost(delta);
        }

        // ═══ Render      → Rendering
        public void Render(double alpha)
        {
            for (int i = 0; i < render.Count; i++)
                render[i].Render(alpha);
        }
    }
}