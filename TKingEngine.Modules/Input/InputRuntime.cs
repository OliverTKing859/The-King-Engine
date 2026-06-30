using TKingEngine.Abstractions.Module.Input;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Manager;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    /// 
    /// </summary>
    internal sealed class InputRuntime : IInputRuntime
    {

        /// <summary>
        /// 
        /// </summary>
        public IInputManager Manager { get; }

        /// <summary>
        /// 
        /// </summary>
        public IInput        Facade  { get; }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="manager"></param>
        /// <param name="facade"></param>
        public InputRuntime(
            IInputManager manager,
            IInput        facade
            )
        {
            Manager = manager;
            Facade  = facade;
        }
    }
}
