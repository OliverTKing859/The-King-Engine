namespace TKingEngine.Internal.Cursor.State
{
    /// <summary>
    ///     🔒 Capability contract that declares whether a cursor backend
    ///     provides native cursor confinement support.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧱 Implemented by concrete cursor backends to communicate their
    ///         native confinement capability to the engine's cursor management layer.
    ///     </para>
    ///     <para>
    ///         ⚙️ <i>Behavior:</i> When <see cref="SupportsNativeConfinement"/> returns
    ///         <see langword="false"/>, the engine must apply confinement through
    ///         its own fallback mechanism (<c>ApplyConfinement()</c>).
    ///         When <see langword="true"/>, the backend handles confinement natively
    ///         and the engine fallback must not be executed.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="ICursorBackend"/>
    ///     </para>
    /// </remarks>
    public interface ICursorConfinementCapability
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CAPABILITIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔒 Indicates whether this backend provides native cursor confinement support.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         If <see langword="false"/>, the engine must apply confinement via its own
        ///         fallback mechanism (e.g., <c>ApplyConfinement()</c>) instead of delegating
        ///         to a platform-native implementation.
        ///     </para>
        /// </remarks>
        bool SupportsNativeConfinement { get; }
    }
}
