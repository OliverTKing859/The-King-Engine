using TKingEngine.Abstractions.Core.Engine.Lifecycle;
using TKingEngine.Abstractions.Core.Engine.Loop;

namespace TKingEngine.Core.Engine
{
    public sealed class EngineLoopBuilder : IEngineLoopBuilder
    {
        private readonly EngineLifecycle engineLifecycle;

        public EngineLoopBuilder(EngineLifecycle lifecycle)
        {
            engineLifecycle = lifecycle;
        }

        public void RegisterInitializable(IInitializable target)
            => engineLifecycle.Register(target);

        public void RegisterPreUpdate(IPreTickable target)
            => engineLifecycle.RegisterPreUpdate(target);

        public void RegisterUpdate(ITickable target)
            => engineLifecycle.RegisterUpdate(target);

        public void RegisterPostUpdate(IPostTickable target)
            => engineLifecycle.RegisterPostUpdate(target);

        public void RegisterRenderable(IRenderable target)
            => engineLifecycle.RegisterRender(target);

        public void RegisterDisposable(IDisposable target)
            => engineLifecycle.Register(target);
    }
}
