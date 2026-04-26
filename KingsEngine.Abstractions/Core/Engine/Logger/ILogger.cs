namespace TKingEngine.Abstractions.Core.Engine.Logger
{
    /// <summary>
    ///     Logging contract used throughout all engine layers for structured,
    ///     severity-tagged diagnostic output.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         All log messages follow the convention:
    ///         <code>
    ///             logger.Info("[SYSTEM] Message");
    ///         </code>
    ///         where <c>SYSTEM</c> is an all-caps identifier for the subsystem emitting
    ///         the message (e.g. <c>ENGINE</c>, <c>LIFECYCLE</c>, <c>CHUNK</c>, <c>RENDER</c>).
    ///     </para>
    ///     <para>
    ///         <see cref="Debug"/> output is gated behind <see cref="IsEnableDebug"/>
    ///         so verbose diagnostic messages can be suppressed in release builds
    ///         without changing call sites.
    ///     </para>
    ///     <para>
    ///         The concrete implementation in <c>TKingEngine.Infrastructure</c> is
    ///         <c>ConsoleLogger</c>. Alternative implementations (file, remote) can be
    ///         substituted at the bootstrapper without touching any other layer.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///         Implemented in <c>TKingEngine.Infrastructure</c>;
    ///         consumed across all layers.
    ///     </para>
    /// </remarks>
    public interface ILogger
    {
        // ════════════════════════════════════════════════════════════
        // CONFIGURATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets or sets whether debug messages should be enabled.
        /// </summary>
        /// <value>
        /// <c>true</c> if debug messages are enabled; otherwise, <c>false</c>.
        /// </value>
        /// <remarks>
        /// When <c>false</c>, the <see cref="Debug(string)"/> method will not output any messages.
        /// </remarks>
        bool IsEnableDebug { get; }

        // ════════════════════════════════════════════════════════════
        // LOG METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Logs an informational message for expected, non-error events
        ///     such as system initialisation and lifecycle transitions.
        /// </summary>
        /// <param name="message">
        ///     The message to log. Should follow the format <c>"[SYSTEM] Description"</c>.
        /// </param>
        void Info(string message);

        /// <summary>
        ///     Logs a warning for unexpected but recoverable conditions that
        ///     do not halt execution (e.g. missing optional asset, fallback path taken).
        /// </summary>
        /// <param name="message">
        ///     The warning message. Should follow the format <c>"[SYSTEM] Description"</c>.
        /// </param>
        void Warn(string message);

        /// <summary>
        ///     Logs an error for failures that impair correct operation and require
        ///     attention (e.g. resource load failure, invalid state).
        /// </summary>
        /// <param name="message">
        ///     The error message. Should follow the format <c>"[SYSTEM] Description"</c>.
        /// </param>
        void Error(string message);

        /// <summary>
        ///     Logs a verbose diagnostic message intended for development and debugging only.
        ///     Calls to this method are no-ops when <see cref="IsEnableDebug"/> is
        ///     <see langword="false"/>.
        /// </summary>
        /// <param name="message">
        ///     The debug message. Should follow the format <c>"[SYSTEM] Description"</c>.
        /// </param>
        void Debug(string message);
    }
}
