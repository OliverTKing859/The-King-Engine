namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Settings
{
    /// <summary>
    ///     ⚙️ Base class for window backend configuration.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Concrete settings types (e.g. <c>SilkNetWindowSettings</c>)
    ///         extend this class and are passed to
    ///         <see cref="IWindowBackendResolver.Resolve"/> to select and
    ///         construct the matching window backend.
    ///     </para>
    ///
    ///     <para>
    ///         This class is a pure marker for backend selection —
    ///         actual window configuration is provided via <see cref="WindowConfig"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public abstract class WindowBackendSettings { }
}
