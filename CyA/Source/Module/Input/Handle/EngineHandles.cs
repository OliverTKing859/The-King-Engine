using TKingEngine.Abstractions.Input.Action.Handle;

namespace CyA.Source.Module.Input.Handle
{
    /// <summary>
    /// Compile-time-safe handles for all actions registered in the "Engine" input map.
    /// </summary>
    /// <remarks>
    /// These handles reference the default engine actions registered via
    /// <c>InputRegistry.RegisterEngineDefault()</c>.
    ///
    /// For game-specific actions, create a separate handle class per map:
    /// <code>
    /// public static class GameplayHandles { ... }
    /// public static class UIHandles       { ... }
    /// </code>
    /// </remarks>
    public static class EngineHandles
    {
        // ════════════════════════════════════════════════════════════
        // MAP
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// The name of the Engine input map.
        /// </summary>
        public const string Map = "Engine";

        // ════════════════════════════════════════════════════════════
        // MOVEMENT
        // ════════════════════════════════════════════════════════════
        public static readonly InputActionHandle MoveForward  = new(Map, "MoveForward");
        public static readonly InputActionHandle MoveBackward = new(Map, "MoveBackward");
        public static readonly InputActionHandle MoveLeft     = new(Map, "MoveLeft");
        public static readonly InputActionHandle MoveRight    = new(Map, "MoveRight");
        public static readonly InputActionHandle MoveUp       = new(Map, "MoveUp");
        public static readonly InputActionHandle MoveDown     = new(Map, "MoveDown");
        public static readonly InputActionHandle Sprint       = new(Map, "Sprint");

        // ════════════════════════════════════════════════════════════
        // SPECIAL
        // ════════════════════════════════════════════════════════════
        public static readonly InputActionHandle MoveUpDouble = new(Map, "MoveUpDouble");
        public static readonly InputActionHandle MoveUpLong   = new(Map, "MoveUpLong");

        // ════════════════════════════════════════════════════════════
        // SYSTEM
        // ════════════════════════════════════════════════════════════
        public static readonly InputActionHandle ToggleCursorLock = new(Map, "ToggleCursorLock");
        public static readonly InputActionHandle Debug = new(Map, "Debug");
    }
}
