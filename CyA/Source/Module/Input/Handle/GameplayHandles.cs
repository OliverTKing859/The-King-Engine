using TKingEngine.Abstractions.Input.Action.Handle;

namespace CyA.Source.Module.Input.Handle
{
    public static class GameplayHandles
    {
        // ════════════════════════════════════════════════════════════
        // MAP
        // ════════════════════════════════════════════════════════════
        public const string Map = "Gameplay";

        public static readonly InputActionHandle Jump = new(Map, "Jump");
        public static readonly InputActionHandle Attack = new(Map, "Attack");
    }
}
