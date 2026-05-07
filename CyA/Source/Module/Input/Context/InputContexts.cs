using TKingEngine.Abstractions.Input.Handle;

namespace CyA.Source.Module.Input.Context
{
    public static class InputContexts
    {
        public static readonly InputContextHandle Gameplay = new("Gameplay");
        public static readonly InputContextHandle Inventory = new("Inventory");
        public static readonly InputContextHandle Menu = new("Menu");
    }
}
