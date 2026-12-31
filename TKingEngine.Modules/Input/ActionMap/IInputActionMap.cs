using TKingEngine.API.Module.Input.Action.Type;

using TKingEngine.Modules.Input.Action;
using TKingEngine.Modules.Input.Analyzer;

namespace TKingEngine.Modules.Input.ActionMap
{
    /// <summary>
    ///     🤝 <b>Input action map contract</b> defining the operations and metadata
    ///     required to manage and evaluate a group of input actions.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 An input action map groups related <see cref="IInputAction"/> instances
    ///         under a unique name and provides their registration, lookup, and evaluation.
    ///     </para>
    ///
    ///     <para>
    ///         📊 The map exposes a priority and creation index used by the surrounding
    ///         input system to identify its evaluation ordering.
    ///     </para>
    ///
    ///     <para>
    ///         🧹 Implementations must support explicit destruction of the action map
    ///         and its associated action state.
    ///     </para>
    /// </remarks>
    internal interface IInputActionMap
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Unique identifier of the input action map.</summary>
        string Name          { get; }

        /// <summary>📊 Priority used to determine the action map's evaluation order.</summary>
        int    Priority      { get; }

        /// <summary>⏱️ Deterministic creation index of the action map.</summary>
        ulong  CreationIndex { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers an input action within the action map.
        /// </summary>
        /// <param name="actionName">📄 <i>Unique name of the action.</i></param>
        /// <param name="actionType">⚙️ <i>Behavior type assigned to the action.</i></param>
        /// <returns>The existing or newly registered <see cref="IInputAction"/>.</returns>
        IInputAction Register(string actionName, InputActionType actionType);

        // ════════════════════════════════════════════════════════════════════════════════
        // GET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Retrieves an input action by its unique name.
        /// </summary>
        /// <param name="actionName">📄 <i>Name of the action to locate.</i></param>
        /// <returns>The matching <see cref="IInputAction"/>, or <c>null</c> when no action is registered with the specified name.</returns>
        IInputAction GetAction(string actionName);

        // ════════════════════════════════════════════════════════════════════════════════
        // EVALUATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Evaluates the registered input actions against the supplied input analyzer.
        /// </summary>
        /// <param name="analyzer">🛠️ <i>Input analysis context used during action evaluation.</i></param>
        /// <returns><c>true</c> when an evaluated action is consumed; otherwise, <c>false</c>.</returns>
        bool Evaluate(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // DESTROY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Permanently destroys the input action map and releases its registered action state.
        /// </summary>
        void Destroy();
    }
}