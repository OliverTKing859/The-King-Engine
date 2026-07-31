namespace TKingEngine.Abstractions.Infrastructure.Logger
{
    /// <summary>
    ///     🖨️ Defines the severity levels used by the engine logging system.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Log levels control filtering, output priority, and diagnostic visibility
    ///         across engine and game systems.
    ///     </para>
    ///     <para>
    ///         Lower values represent more verbose output, while higher values indicate
    ///         more critical runtime conditions.
    ///     </para>
    /// </remarks>
    public enum LogLevel
    {
        /// <summary>🖨️ Highly detailed diagnostic information used for low-level tracing.</summary>
        Trace = 0,
        /// <summary>🖨️ Technical debug information intended for development-time analysis.</summary>
        Debug = 1,
        /// <summary>🖨️ General runtime information about normal engine operations.</summary>
        Info = 2,
        /// <summary>🖨️ Warning indicating unexpected but non-fatal conditions.</summary>
        Warn = 3,
        /// <summary>🖨️ Error indicating a failed operation or subsystem issue.</summary>
        Error = 4,
        /// <summary>💥 Critical failure that may lead to engine shutdown or instability.</summary>
        Fatal = 5
    }
}
