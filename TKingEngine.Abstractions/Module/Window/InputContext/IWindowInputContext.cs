namespace TKingEngine.Abstractions.Module.Window.InputContext
{
    /// <summary>
    ///     🤝 Contract defining the input context bridge bound to a specific platform window instance.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IWindowInputContext"/> provides an abstraction bridge allowing native window implementations
    ///         to expose OS-level hardware input messages to the engine input pipeline.
    ///     </para>
    ///     <para>
    ///         Used during input subsystem initialization to bind low-level window events (keyboard, mouse, focus)
    ///         to high-level engine input dispatchers.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="TKingEngine.Abstractions.Module.Window.API.IWindow"/>
    ///     </para>
    /// </remarks>
    public interface IWindowInputContext { }
}
