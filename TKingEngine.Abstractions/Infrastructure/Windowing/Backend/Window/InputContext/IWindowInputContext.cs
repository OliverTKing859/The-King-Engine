namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.WindowInputContext
{
    /// <summary>
    ///     ⚙️ Abstraction layer between window system and input pipeline.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IWindowInputContext"/> provides a bridge that allows the window system
    ///         to expose platform-specific input capabilities to the engine input layer.
    ///     </para>
    ///
    ///     <para>
    ///         This context is used during input backend initialization to bind
    ///         window events (mouse, keyboard, focus, etc.) into the input pipeline.
    ///     </para>
    /// </remarks>
    public interface IWindowInputContext { }
}
