using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Level;

namespace TKingEngine.Infrastructure.Logger.Console;

/// <summary>
///     Infrastructure-owned creation entry for the console logger.
/// </summary>
/// <remarks>
///     Composition creates the engine logger exclusively through this factory; the
///     concrete <see cref="ConsoleLogger"/> implementation remains internal to
///     Infrastructure. No <c>InternalsVisibleTo</c> is required.
/// </remarks>
public static class ConsoleLoggerFactory
{
    /// <summary>Creates the development console logger with the engine default threshold.</summary>
    public static ILogger Create()
        => new ConsoleLogger { MinimumLevel = LogLevel.Debug };
}