using System.Collections.Frozen;
using System.Collections.Generic;

using EngineMouseButton = TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse.MouseButton;
using SilkMouseButton   = Silk.NET.Input.MouseButton;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Mouse
{
    /// <summary>
    ///     ⚙️ Converts Silk.NET mouse buttons into engine-specific MouseButton values.
    /// </summary>
    /// <remarks>
    ///     Lightweight deterministic mapping layer for input normalization.
    /// </remarks>
    internal static class SilkNetMouseConverter
    {
        // ════════════════════════════════════════════════════════════
        // LOOKUP TABLE
        // ════════════════════════════════════════════════════════════
        private static readonly FrozenDictionary<SilkMouseButton, EngineMouseButton> Map = Build();

        /// <summary>
        ///     Converts a Silk.NET mouse button into engine representation.
        /// </summary>
        internal static EngineMouseButton? Convert(SilkMouseButton button)
        {
            return Map.TryGetValue(button, out var value)
                ? value
                : null;
        }

        // ════════════════════════════════════════════════════════════
        // BUILD MAP
        // ════════════════════════════════════════════════════════════
        private static FrozenDictionary<SilkMouseButton, EngineMouseButton> Build()
        {
            var dict = new Dictionary<SilkMouseButton, EngineMouseButton>();

            foreach (var (k, v) in GetMappings())
                dict[k] = v;

            return dict.ToFrozenDictionary();
        }
        
        // ════════════════════════════════════════════════════════════
        // MAPPING SOURCE
        // ════════════════════════════════════════════════════════════
        private static IEnumerable<(SilkMouseButton, EngineMouseButton)> GetMappings()
        {
            yield return (SilkMouseButton.Left,     EngineMouseButton.Left);
            yield return (SilkMouseButton.Right,    EngineMouseButton.Right);
            yield return (SilkMouseButton.Middle,   EngineMouseButton.Middle);
            yield return (SilkMouseButton.Button4,  EngineMouseButton.Button4); // ═══ Extended mouse side buttons
            yield return (SilkMouseButton.Button5,  EngineMouseButton.Button5);
            yield return (SilkMouseButton.Button6,  EngineMouseButton.Button6);
            yield return (SilkMouseButton.Button7,  EngineMouseButton.Button7);
            yield return (SilkMouseButton.Button8,  EngineMouseButton.Button8);
            yield return (SilkMouseButton.Button9,  EngineMouseButton.Button9);
            yield return (SilkMouseButton.Button10, EngineMouseButton.Button10);
            yield return (SilkMouseButton.Button11, EngineMouseButton.Button11);
            yield return (SilkMouseButton.Button12, EngineMouseButton.Button12);
        }
    }
}
