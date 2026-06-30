using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Manager;

namespace TKingEngine.Abstractions.Module.Input
{
    /// <summary>
    ///     ⚙️ Central runtime entry point for the entire input system.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IInputRuntime"/> exposes both the high-level input facade
    ///         and the low-level input manager as a unified runtime contract.
    ///     </para>
    ///
    ///     <para>
    ///         This interface represents the bridge between:
    ///         initialization (setup phase) and gameplay execution (runtime phase).
    ///     </para>
    ///
    ///     <para>
    ///         It ensures that input processing and input querying remain
    ///         consistently accessible through a single engine entry point.
    ///     </para>
    /// </remarks>
    public interface IInputRuntime
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 High-level input facade used by gameplay systems.
        /// </summary>
        IInput Facade   { get; }

        /// <summary>
        ///     ⚙️ Low-level input manager responsible for device lifecycle
        ///     and input pipeline orchestration.
        /// </summary>
        IInputManager Manager { get; }
    }
}
