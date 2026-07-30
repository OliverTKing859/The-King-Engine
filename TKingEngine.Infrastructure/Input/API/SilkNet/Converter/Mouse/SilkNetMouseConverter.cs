using System.Collections.Frozen;
using System.Collections.Generic;

using EngineMouseButton =
    TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse.MouseButton;

using SilkMouseButton   =
    Silk.NET.Input.MouseButton;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Mouse
{
    /// <summary>
    ///     🛠️ Static conversion utility responsible for mapping <b>Silk.NET mouse buttons</b>
    ///     to engine-specific <see cref="EngineMouseButton"/> representations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides deterministic translation from Silk.NET mouse button
    ///         values to the engine-specific mouse button representation.
    ///     </para>
    ///     <para>
    ///         Encapsulates backend button enumeration details behind the engine API abstraction.
    ///     </para>
    /// </remarks>
    internal static class SilkNetMouseConverter
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // LOOKUP TABLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Immutable lookup table translating backend mouse buttons to engine representations.</i></summary>
        private static readonly FrozenDictionary<SilkMouseButton, EngineMouseButton> Map = Build();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONVERSION API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Converts a Silk.NET mouse button enum into its engine equivalent.
        /// </summary>
        /// <param name="button">🖱️ <i>The Silk.NET mouse button value.</i></param>
        /// <returns>
        ///     The mapped <see cref="EngineMouseButton"/> value if recognized; otherwise, <see langword="null"/>.
        /// </returns>
        internal static EngineMouseButton? Convert(SilkMouseButton button)
        {
            return Map.TryGetValue(button, out var value)
                ? value : null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD MAP
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Builds the underlying frozen dictionary containing all supported mouse mappings.
        /// </summary>
        /// <returns>An immutable dictionary populated with button pairings.</returns>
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
        /// <summary>
        ///     👋 Defines all supported mouse button mappings between Silk.NET and the engine.
        /// </summary>
        /// <returns>An enumerable sequence of mouse button pairs.</returns>
        private static IEnumerable<(SilkMouseButton, EngineMouseButton)> GetMappings()
        {
            yield return (SilkMouseButton.Left,     EngineMouseButton.Left);
            yield return (SilkMouseButton.Right,    EngineMouseButton.Right);
            yield return (SilkMouseButton.Middle,   EngineMouseButton.Middle);
            yield return (SilkMouseButton.Button4,  EngineMouseButton.Button4); // ═══ Extended mouse side buttons
            yield return (SilkMouseButton.Button5,  EngineMouseButton.Button5); // ═══ Extended mouse side buttons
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
