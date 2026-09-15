namespace TKingEngine.API.Module.Input
{
    using TKingEngine.API.Module.Window;

    /// <summary>
    ///     🤝 Defines the high-level input access contract composed of
    ///     action queries, context management, mouse state, mouse delta control,
    ///     scroll state, and action map registration.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧰 Combines the individual input API contracts into a single
    ///         high-level interface for runtime input access.
    ///     </para>
    ///
    ///     <para>
    ///         🧩 The composed capabilities are provided through:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>🔍 <see cref="IInputQuery"/> for action state queries.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🧭 <see cref="IInputContext"/> for input context management.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🖱️ <see cref="IInputMouseState"/> for mouse state access.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🎯 <see cref="IMouseDeltaControl"/> for mouse delta control.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🖱️ <see cref="IInputScrollState"/> for scroll state access.</description>
    ///             </item>
    ///             <item>
    ///                 <description>📜 <see cref="IInputRegisterMap"/> for action map and action registration.</description>
    ///             </item>
    ///         </list>
    ///     </para>
    /// </remarks>
    public interface IInput :
        IInputQuery,
        IInputContext,
        IInputMouseState,
        IMouseDeltaControl,
        IInputScrollState
    {
        /// <summary>Gets the window this input facade is associated with.</summary>
        WindowId WindowId { get; }

        /// <summary>
        ///     📜 Provides access to input action map and action registration operations.
        /// </summary>
        IInputRegisterMap Register { get; }
    }
}
