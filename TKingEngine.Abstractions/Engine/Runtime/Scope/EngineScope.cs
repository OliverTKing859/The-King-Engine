namespace TKingEngine.Abstractions.Engine.Runtime.Scope
{
    /// <summary>
    /// Defines the available runtime scopes used during the engine lifecycle.
    /// </summary>
    /// <remarks>
    /// Engine scopes represent distinct execution stages that control
    /// initialization, validation, activation, runtime behavior,
    /// and shutdown processes.
    /// </remarks>
    public enum EngineScope
    {
        /// <summary>
        /// Represents the engine build stage where objects,
        /// services, and runtime structures are created.
        /// </summary>
        Build,

        /// <summary>
        /// Represents the dependency wiring stage where systems
        /// and services are connected together.
        /// </summary>
        Wire,

        /// <summary>
        /// Represents the validation stage where engine state,
        /// configuration, and dependencies are verified.
        /// </summary>
        Validate,

        /// <summary>
        /// Represents the activation stage where systems
        /// transition into an operational state.
        /// </summary>
        Activate,

        /// <summary>
        /// Represents the active runtime stage where the engine
        /// is fully operational and processing execution flow.
        /// </summary>
        Running,

        /// <summary>
        /// Represents the shutdown and cleanup stage where
        /// resources and systems are disposed.
        /// </summary>
        Dispose
    }
}
