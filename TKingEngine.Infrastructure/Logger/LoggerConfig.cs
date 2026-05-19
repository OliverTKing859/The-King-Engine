using System.Collections.Generic;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Logger
{
    public sealed class LoggerConfig
    {
        public bool IsEnableDebug { get; set; } = true;

        public LogLevel MinimumLevel { get; set; } = LogLevel.Debug;

        public HashSet<string> DisabledCategories { get; } = new();

        public HashSet<(string Category, LogLevel? level)> DisabledRules { get; } = new();
    }
}
