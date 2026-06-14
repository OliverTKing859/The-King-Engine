using System.Collections.Frozen;
using System.Collections.Generic;

using EngineMouseButton = TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Mouse.MouseButton;
using SilkMouseButton = Silk.NET.Input.MouseButton;

namespace TKingEngine.Infrastructure.Input.SilkNet.Converter.Mouse
{
    /// <summary>
    ///     Converts Silk.NET mouse buttons into the internal engine representation.
    /// </summary>
    /// <remarks>
    ///     This class acts as a pure mapping layer between <see cref="Silk.NET.Input.MouseButton"/>
    ///     and <see cref="EngineMouseButton"/>.
    /// 
    ///     Provides a deterministic mapping layer between Silk.NET mouse input
    ///     and engine-specific MouseButton values.
    ///     Lightweight lookup-based converter used during input polling.
    /// </remarks>
    public static class MouseConverter
    {
        // ════════════════════════════════════════════════════════════
        // LOOKUP TABLE
        // ════════════════════════════════════════════════════════════
        private static readonly FrozenDictionary<SilkMouseButton, EngineMouseButton> Map = Build();

        /// <summary>
        ///     Converts a Silk.NET mouse button into the engine-specific mouse button enum.
        /// </summary>
        /// <param name="button">The Silk.NET mouse button input.</param>
        /// <returns>
        ///     Corresponding <see cref="EngineMouseButton"/> if mapping exists, otherwise null.
        /// </returns>
        public static EngineMouseButton? Convert(SilkMouseButton button)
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
            yield return (SilkMouseButton.Left, EngineMouseButton.Left);
            yield return (SilkMouseButton.Right, EngineMouseButton.Right);
            yield return (SilkMouseButton.Middle, EngineMouseButton.Middle);
            yield return (SilkMouseButton.Button4, EngineMouseButton.Button4); // ═══ Extended mouse side buttons
            yield return (SilkMouseButton.Button5, EngineMouseButton.Button5); // ═══ Extended mouse side buttons
        }
    }
}
