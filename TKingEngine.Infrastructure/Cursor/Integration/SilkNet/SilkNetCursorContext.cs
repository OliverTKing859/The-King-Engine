using Silk.NET.Input;
using System;
using TKingEngine.Infrastructure.Window.Integration.SilkNet.Input;
using TKingEngine.Internal.Window;

namespace TKingEngine.Infrastructure.Cursor.Integration.SilkNet
{
    /// <summary>
    ///     🧱 Silk.NET runtime context containing the native mouse device
    ///     required by the cursor backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 Resolves the native Silk.NET mouse device from the associated
    ///         Silk.NET window input context.
    ///     </para>
    ///
    ///     <para>
    ///         🖱️ The resolved mouse is exposed to the Silk.NET cursor backend
    ///         without exposing Silk.NET types through the generic cursor backend context.
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetCursorContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Native Silk.NET mouse device.</summary>
        public IMouse? Mouse { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetCursorContext"/> class.
        /// </summary>
        /// <param name="windowContext">
        ///     🪟 <i>Window context providing access to the Silk.NET input context.</i>
        /// </param>
        internal SilkNetCursorContext(IWindowContext windowContext)
        {
            ArgumentNullException.ThrowIfNull(windowContext);

            var inputContext = windowContext.GetInput();

            if (inputContext is not SilkNetWindowInputContext silkContext)
            {
                throw new InvalidOperationException(
                    $"{nameof(SilkNetCursorContext)} requires a " +
                    $"{nameof(SilkNetWindowInputContext)}."
                );
            }

            Mouse = silkContext.Native.Mice.Count > 0
                ? silkContext.Native.Mice[0]
                : null;
        }
    }
}
