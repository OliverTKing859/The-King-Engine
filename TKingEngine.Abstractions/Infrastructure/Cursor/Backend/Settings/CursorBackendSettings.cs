namespace TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Settings
{
    /// <summary>
    ///     ⚙️ Base class for cursor backend configuration.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Concrete settings types (e.g. <c>SilkNetCursorSettings</c>)
    ///         extend this class and are passed to
    ///         <see cref="ICursorBackendResolver.Resolve"/> to select and
    ///         construct the matching cursor backend.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public abstract class CursorBackendSettings { }
}
