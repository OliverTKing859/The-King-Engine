using TKingEngine.API.Module.Input.Context.Handle;
using TKingEngine.Modules.Input.Map.Context;

namespace TKingEngine.Modules.Input.Map.Service
{
    /// <summary>
    ///     🤝 <b>Service contract</b> for querying the currently selected input context.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An input context defines a complete whitelist of action maps that are
    ///         permitted to participate in input evaluation.
    ///     </para>
    ///     <para>
    ///         The service exposes the context currently selected by the input system.
    ///         Context selection itself is performed through the public
    ///         <see cref="API.IInputMapContext"/> interface.
    ///     </para>
    ///     <para>
    ///         Selecting a context replaces the previous input state. Individual action
    ///         maps do not need to be manually enabled or disabled by the caller.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputMapContext"/>
    ///         <seealso cref="InputContextHandle"/>
    ///         <seealso cref="API.IInputMapContext"/>
    ///     </para>
    /// </remarks>
    internal interface IInputMapContextManager
    {
        void RegisterContext(InputContextHandle handle, params string[] mapNames);

        void SetContext(InputContextHandle handle);

        /// <summary>
        ///     🗺️ Gets the input context currently selected by the input system.
        /// </summary>
        /// <value>
        ///     The currently selected <see cref="IInputMapContext"/>,
        ///     or <c>null</c> when no input context has been selected.
        /// </value>
        IInputMapContext CurrentContext { get; }
    }
}
