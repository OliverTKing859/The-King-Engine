using Silk.NET.Input;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.WindowInputContext;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet.InputContext
{
    /// <summary>
    ///     📦 Wraps a native Silk.NET input context and exposes it
    ///     through the engine window input abstraction.
    /// </summary>
    internal sealed class WindowInputContext
        : IWindowInputContext
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>📦 Gets the underlying native Silk.NET input context.</summary>
        public IInputContext Native { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Initializes a new instance of the
        ///     <see cref="WindowInputContext"/> class.
        /// </summary>
        /// <param name="native">
        ///     Native Silk.NET input context.
        /// </param>
        public WindowInputContext(
            IInputContext native
            )
        {
            Native = native;
        }
    }
}
