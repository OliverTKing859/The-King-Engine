using TKingEngine.Abstractions.Core.Engine.Lifecycle;

namespace TKingEngine.Abstractions.Core.Engine.Loop
{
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
