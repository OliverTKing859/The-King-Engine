using TKingEngine.Abstractions.Engine.Runtime.Scope;

namespace TKingEngine.Abstractions.Engine.Runtime.Execution
{
    /// <summary>
    /// Represents the runtime execution context used by the engine
    /// during a specific execution phase.
    /// </summary>
    /// <remarks>
    /// The execution context provides information about the current
    /// engine scope and the active execution phase.
    /// </remarks>
    public readonly struct EngineExecutionContext
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the engine scope associated with the current execution context.
        /// </summary>
        public EngineScope Scope { get; }

        /// <summary>
        /// Gets the current execution phase name.
        /// </summary>
        public string Phase { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="EngineExecutionContext"/> struct.
        /// </summary>
        /// <param name="scope">
        /// The engine scope associated with the execution context.
        /// </param>
        /// <param name="phase">
        /// The current execution phase name.
        /// </param>
        public EngineExecutionContext(EngineScope scope, string phase)
        {
            Scope = scope;
            Phase = phase;
        }
    }
}
