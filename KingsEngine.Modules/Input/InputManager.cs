using TKingEngine.Abstractions.Engine.Core;
using TKingEngine.Abstractions.Input.Devices;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    /// 
    /// </summary>
    public sealed class InputManager : IInitializable, ITickable, IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public InputManager()
        {
        }

        // ════════════════════════════════════════════════════════════
        // INITIALIZION
        // ════════════════════════════════════════════════════════════
        public void Initialize()
        {
        }

        // ════════════════════════════════════════════════════════════
        // ITICKABLE
        // ════════════════════════════════════════════════════════════
        public void Tick(double deltaTime)
        {
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        public void Dispose()
        {
        }
    }
}