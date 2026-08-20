using System.Collections.Frozen;
using System.Collections.Generic;

using EngineMouseButton = TKingEngine.API.Module.Input.Mapping.Mouse.MouseButton;

using SilkMouseButton   = Silk.NET.Input.MouseButton;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Mouse
{
    /// <summary>
    ///     🛠️ Static conversion utility mapping <b>Silk.NET mouse buttons</b>
    ///     to engine-specific <see cref="EngineMouseButton"/> values.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 Provides the conversion boundary between the Silk.NET mouse button
    ///         representation and the engine's mouse mapping abstraction.
    ///     </para>
    ///     <para>
    ///         📦 Maintains the supported button mappings in a frozen lookup table
    ///         for deterministic conversion during runtime input processing.
    ///     </para>
    /// </remarks>
    internal static class SilkNetMouseConverter
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // LOOKUP TABLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Frozen lookup table mapping Silk.NET mouse buttons to engine mouse buttons.</i></summary>
        private static readonly FrozenDictionary<SilkMouseButton, EngineMouseButton> Map = Build();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONVERSION API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Attempts to map a Silk.NET mouse button to an engine <see cref="EngineMouseButton"/>.
        /// </summary>
        /// <param name="button">🖱️ <i>The Silk.NET mouse button to convert.</i></param>
        /// <param name="value">
        ///     🎯 <i>The mapped engine mouse button when a mapping exists; otherwise the default value.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> when the mouse button has a defined engine mapping;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool TryConvert(SilkMouseButton button, out EngineMouseButton value)
            => Map.TryGetValue(button, out value);

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD MAP
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Builds the frozen lookup table containing the defined mouse button mappings.
        /// </summary>
        /// <returns>
        ///     A <see cref="FrozenDictionary{TKey, TValue}"/> containing the
        ///     Silk.NET-to-engine mouse button mappings.
        /// </returns>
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
        ///     🗺️ Provides the defined mappings between Silk.NET mouse buttons
        ///     and engine <see cref="EngineMouseButton"/> values.
        /// </summary>
        /// <returns>
        ///     An enumerable sequence containing the supported mouse button mapping pairs.
        /// </returns>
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
