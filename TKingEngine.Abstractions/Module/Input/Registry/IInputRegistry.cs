using TKingEngine.Abstractions.Module.Input.Action;
using TKingEngine.Abstractions.Module.Input.Map;

namespace TKingEngine.Abstractions.Module.Input.Registry
{
    /// <summary>
    ///     🤝 Contract defining the setup and registration interface for input action maps and bindings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📄 The <b>input registry API</b> acts as a setup-time gateway designed for initialization phases.
    ///         The registry API is responsible for creating and configuring input action maps.
    ///         Runtime evaluation is handled internally through the Input module processing pipeline.
    ///     </para>
    ///     <para>
    ///         ⚙️ Responsibilities and separation:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>
    ///                     <see cref="IInputRegistry"/> — Configuration and registration interface used during setup.
    ///                 </description>
    ///             </item>
    ///             <item>
    ///                 <description>
    ///                     <b>IInput</b> — Runtime query interface evaluated during active engine loops.
    ///                 </description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧩 <i>Example usage:</i>
    ///         <code>
    ///         var map = registry.CreateMap("Gameplay", priority: 50);
    ///         map.Register("Jump", InputActionType.Pressed)
    ///            .AddKey(KeyCode.Space);
    ///         </code>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputMaps"/>
    ///     </para>
    /// </remarks>
    public interface IInputRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Retrieves an existing action map by its unique name identifier.
        /// </summary>
        /// <param name="name">📄 <i>Target action map identifier.</i></param>
        /// <returns>The matching <see cref="IInputMaps"/> instance, or <c>null</c> if not found.</returns>
        IInputMaps? GetMap(string name);

        void SetMapWhitelist(IReadOnlyList<string> mapNames);
    }
}
