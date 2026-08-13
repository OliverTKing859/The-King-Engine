using TKingEngine.Abstractions.Module.Input.Map;

namespace TKingEngine.Abstractions.Module.Input.API
{    
    /// <summary>
    ///     🤝 <b>Public API contract</b> for creating and registering input action maps.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides the game-facing entry point for declaring input action maps.
    ///         The underlying registry, lookup, evaluation, priority sorting, and
    ///         lifecycle management remain internal engine responsibilities.
    ///     </para>
    ///     <para>
    ///         Creating a map does not explicitly activate or deactivate it.
    ///         Runtime input availability is determined by the currently selected
    ///         input context.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputMaps"/>
    ///     </para>
    /// </remarks>
    public interface IInputCreateMap
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // MAP MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🗺️ Creates and registers an input action map, or returns the existing map
        ///     when an identifier with the same name has already been registered.
        /// </summary>
        /// <param name="name">📄 <i>Unique identifier of the input action map.</i></param>
        /// <param name="priority">📊 <i>Evaluation priority. Higher values are evaluated first.</i></param>
        /// <returns>The registered <see cref="IInputMaps"/> instance used to configure actions and bindings.</returns>
        IInputMaps CreateMap(
            string name,
            int    priority = 0
        );
    }
}
