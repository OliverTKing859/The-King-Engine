using Silk.NET.Input;
using TKingEngine.Abstractions.Module.Window.InputContext;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet.InputContext
{
    /// <summary>
    ///     📦 Wraps a native Silk.NET input context and exposes it
    ///     through the engine window input abstraction.
    /// </summary>
    internal sealed class SilkNetWindowInputContext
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
        ///     <see cref="SilkNetWindowInputContext"/> class.
        /// </summary>
        /// <param name="native">
        ///     Native Silk.NET input context.
        /// </param>
        public SilkNetWindowInputContext(
            IInputContext native
            )
        {
            Native = native;
        }
    }
}
