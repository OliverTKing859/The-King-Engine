using Silk.NET.Input;
using TKingEngine.Abstractions.Module.Window.InputContext;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet.InputContext
{
    /// <summary>
    ///     ⌨️ Infrastructure adapter wrapping Silk.NET input contexts for engine input module consumption.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as an abstraction container for exposing a native Silk.NET <see cref="IInputContext"/> 
    ///         instance to internal engine input handling sub-systems.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related contracts:</i>
    ///         <seealso cref="IWindowInputContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetWindowInputContext : IWindowInputContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🛠️ Gets the underlying native Silk.NET input context handle.</summary>
        public IInputContext Native { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetWindowInputContext"/> class.
        /// </summary>
        /// <param name="native">🛠️ <i>The native Silk.NET input context instance to wrap.</i></param>
        public SilkNetWindowInputContext(IInputContext native)
        {
            Native = native;
        }
    }
}
