using TKingEngine.Abstractions.Engine.Core.Lifecycle;

namespace TKingEngine.Abstractions.Engine.Core.Loop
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
