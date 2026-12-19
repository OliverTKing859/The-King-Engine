using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using Xunit;

namespace TKingEngine.Tests.Infrastructure.Logger
{
    /// <summary>
    ///     Verifies the interpolated string handler types.
    ///     All calls use <see cref="ILogger"/> as the static type because that is how
    ///     the handler overloads (default interface methods) are resolved by the compiler —
    ///     exactly matching real engine call sites where <c>_logger</c> is typed as
    ///     <see cref="ILogger"/>.
    /// </summary>
    public sealed class LogHandlerTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // TEST DOUBLES
        // ════════════════════════════════════════════════════════════════════════════════

        private sealed class RecordingLogger : ILogger
        {
            public LogLevel MinimumLevel { get; set; } = LogLevel.Trace;
            public bool     IsEnableDebug { get; set; } = true;

            public readonly List<(LogLevel Level, string Message)> Entries = [];

            public void Trace(LogCategory cat, string ctx, string msg) => AddEntry(LogLevel.Trace, cat, msg);
            public void Debug(LogCategory cat, string ctx, string msg) => AddEntry(LogLevel.Debug, cat, msg);
            public void Info(LogCategory cat,  string ctx, string msg) => AddEntry(LogLevel.Info,  cat, msg);
            public void Warn(LogCategory cat,  string ctx, string msg) => AddEntry(LogLevel.Warn,  cat, msg);
            public void Error(LogCategory cat, string ctx, string msg) => AddEntry(LogLevel.Error, cat, msg);
            public void Error(LogCategory cat, string ctx, string msg, Exception ex) => AddEntry(LogLevel.Error, cat, $"{msg}\n{ex}");
            public void Fatal(LogCategory cat, string ctx, string msg) => AddEntry(LogLevel.Fatal, cat, msg);
            public void Fatal(LogCategory cat, string ctx, string msg, Exception ex) => AddEntry(LogLevel.Fatal, cat, $"{msg}\n{ex}");

            public void EnableCategory(string category)           { }
            public void DisableCategory(string category)          { }
            public void Enable(string category, LogLevel level)   { }
            public void Disable(string category, LogLevel level)  { }
            public bool IsEnabled(LogCategory category, LogLevel level)
                => MinimumLevel <= level && !(level == LogLevel.Debug && !IsEnableDebug);

            public bool IsTraceEnabled(LogCategory category) => IsEnabled(category, LogLevel.Trace);

            public bool IsDebugEnabled(LogCategory category) => IsEnabled(category, LogLevel.Debug);

            private void AddEntry(LogLevel level, LogCategory cat, string msg)
            {
                if (((ILogger)this).IsEnabled(cat, level))
                    Entries.Add((level, msg));
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Returns a pair of (ILogger for calling, RecordingLogger for assertions).
        ///     Using ILogger as the call type ensures the compiler resolves the handler
        ///     overloads — the same static-type contract used throughout the engine.
        /// </summary>
        private static (ILogger logger, RecordingLogger recorder) Make(
            LogLevel minimumLevel = LogLevel.Trace, bool debugEnabled = true)
        {
            var r = new RecordingLogger { MinimumLevel = minimumLevel, IsEnableDebug = debugEnabled };
            return (r, r);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HANDLER — DISABLED LEVEL: EXPRESSIONS NOT EVALUATED
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Trace_WhenTraceDisabled_DoesNotEvaluateInterpolatedHole()
        {
            var (logger, _) = Make(minimumLevel: LogLevel.Debug);
            var evaluated = false;
            string GetValue() { evaluated = true; return "expensive"; }

            logger.Trace(LogCategory.Core, "ctx", $"Message: {GetValue()}");

            Assert.False(evaluated, "Interpolated hole must not be evaluated when Trace is disabled.");
        }

        [Fact]
        public void Debug_WhenDebugSwitchOff_DoesNotEvaluateInterpolatedHole()
        {
            var (logger, _) = Make(minimumLevel: LogLevel.Trace, debugEnabled: false);
            var evaluated = false;
            string GetValue() { evaluated = true; return "expensive"; }

            logger.Debug(LogCategory.Core, "ctx", $"Message: {GetValue()}");

            Assert.False(evaluated, "Interpolated hole must not be evaluated when IsEnableDebug is false.");
        }

        [Fact]
        public void Info_WhenBelowMinimumLevel_DoesNotEvaluateInterpolatedHole()
        {
            var (logger, _) = Make(minimumLevel: LogLevel.Warn);
            var evaluated = false;
            string GetValue() { evaluated = true; return "expensive"; }

            logger.Info(LogCategory.Core, "ctx", $"Message: {GetValue()}");

            Assert.False(evaluated, "Interpolated hole must not be evaluated when Info is below MinimumLevel.");
        }

        [Fact]
        public void Warn_WhenBelowMinimumLevel_DoesNotEvaluateInterpolatedHole()
        {
            var (logger, _) = Make(minimumLevel: LogLevel.Error);
            var evaluated = false;
            string GetValue() { evaluated = true; return "expensive"; }

            logger.Warn(LogCategory.Core, "ctx", $"Warn: {GetValue()}");

            Assert.False(evaluated);
        }

        [Fact]
        public void Error_WhenBelowMinimumLevel_DoesNotEvaluateInterpolatedHole()
        {
            var (logger, _) = Make(minimumLevel: LogLevel.Fatal);
            var evaluated = false;
            string GetValue() { evaluated = true; return "expensive"; }

            logger.Error(LogCategory.Core, "ctx", $"Error: {GetValue()}");

            Assert.False(evaluated);
        }

        [Fact]
        public void Fatal_WhenBelowMinimumLevel_DoesNotEvaluateInterpolatedHole()
        {
            var (logger, _) = Make(minimumLevel: (LogLevel)(LogLevel.Fatal + 1));
            var evaluated = false;
            string GetValue() { evaluated = true; return "expensive"; }

            logger.Fatal(LogCategory.Core, "ctx", $"Fatal: {GetValue()}");

            Assert.False(evaluated);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HANDLER — ENABLED LEVEL: CORRECT MESSAGE PRODUCED
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Trace_WhenEnabled_ProducesCorrectMessage()
        {
            var (logger, rec) = Make(minimumLevel: LogLevel.Trace);
            int value = 42;

            logger.Trace(LogCategory.Core, "ctx", $"Value is {value}");

            Assert.Single(rec.Entries);
            Assert.Equal("Value is 42", rec.Entries[0].Message);
            Assert.Equal(LogLevel.Trace, rec.Entries[0].Level);
        }

        [Fact]
        public void Debug_WhenEnabled_ProducesCorrectMessage()
        {
            var (logger, rec) = Make(minimumLevel: LogLevel.Debug);

            logger.Debug(LogCategory.Core, "ctx", $"Debug value: {99}");

            Assert.Single(rec.Entries);
            Assert.Equal("Debug value: 99", rec.Entries[0].Message);
        }

        [Fact]
        public void Info_WhenEnabled_ProducesCorrectMessage()
        {
            var (logger, rec) = Make(minimumLevel: LogLevel.Info);

            logger.Info(LogCategory.Core, "ctx", $"Info: {"hello"}");

            Assert.Single(rec.Entries);
            Assert.Equal("Info: hello", rec.Entries[0].Message);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HANDLER — FORMATTING (integers only to avoid locale dependency)
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Handler_FormatsFormatString_Correctly()
        {
            var (logger, rec) = Make();
            int value = 42;

            logger.Trace(LogCategory.Core, "ctx", $"Padded: {value:D5}");

            Assert.Equal("Padded: 00042", rec.Entries[0].Message);
        }

        [Fact]
        public void Handler_FormatsAlignment_Correctly()
        {
            var (logger, rec) = Make();
            int value = 7;

            logger.Trace(LogCategory.Core, "ctx", $"Aligned: {value,5}");

            Assert.Equal("Aligned:     7", rec.Entries[0].Message);
        }

        [Fact]
        public void Handler_FormatsAlignmentAndFormat_Correctly()
        {
            var (logger, rec) = Make();
            int value = 9;

            logger.Trace(LogCategory.Core, "ctx", $"Value: {value,6:D3}");

            Assert.Equal("Value:    009", rec.Entries[0].Message);
        }

        [Fact]
        public void Handler_MultipleHoles_AllEvaluated()
        {
            var (logger, rec) = Make();
            int a = 1, b = 2, c = 3;

            logger.Trace(LogCategory.Core, "ctx", $"a={a} b={b} c={c}");

            Assert.Equal("a=1 b=2 c=3", rec.Entries[0].Message);
        }

        [Fact]
        public void Handler_NullStringHole_HandledCorrectly()
        {
            var (logger, rec) = Make();
            string? nullValue = null;

            logger.Trace(LogCategory.Core, "ctx", $"Value: {nullValue}");

            Assert.Equal("Value: ", rec.Entries[0].Message);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HANDLER — DISABLED: NO ENTRY RECORDED
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Trace_WhenDisabled_NoEntryRecorded()
        {
            var (logger, rec) = Make(minimumLevel: LogLevel.Info);

            logger.Trace(LogCategory.Core, "ctx", $"Should not appear {42}");

            Assert.Empty(rec.Entries);
        }

        [Fact]
        public void Debug_WhenDebugOff_NoEntryRecorded()
        {
            var (logger, rec) = Make(minimumLevel: LogLevel.Trace, debugEnabled: false);

            logger.Debug(LogCategory.Core, "ctx", $"Should not appear {42}");

            Assert.Empty(rec.Entries);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STRING OVERLOADS STILL WORK
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Trace_PlainStringOverload_StillWorks()
        {
            var (logger, rec) = Make(minimumLevel: LogLevel.Trace);
            string prebuilt = "Already built";

            logger.Trace(LogCategory.Core, "ctx", prebuilt);

            Assert.Single(rec.Entries);
            Assert.Equal(prebuilt, rec.Entries[0].Message);
        }

        [Fact]
        public void Error_ExceptionOverload_StillWorks()
        {
            var (logger, rec) = Make(minimumLevel: LogLevel.Error);
            var ex = new InvalidOperationException("test error");

            logger.Error(LogCategory.Core, "ctx", "Something failed", ex);

            Assert.Single(rec.Entries);
            Assert.Contains("Something failed", rec.Entries[0].Message);
            Assert.Contains("test error", rec.Entries[0].Message);
        }

        [Fact]
        public void Fatal_ExceptionOverload_StillWorks()
        {
            var (logger, rec) = Make(minimumLevel: LogLevel.Fatal);
            var ex = new InvalidOperationException("fatal error");

            logger.Fatal(LogCategory.Core, "ctx", "System failure", ex);

            Assert.Single(rec.Entries);
            Assert.Contains("System failure", rec.Entries[0].Message);
            Assert.Contains("fatal error", rec.Entries[0].Message);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IsEnabled DEFAULT IMPLEMENTATION
        // ════════════════════════════════════════════════════════════════════════════════

        [Theory]
        [InlineData(LogLevel.Trace, LogLevel.Trace, true,  true)]
        [InlineData(LogLevel.Trace, LogLevel.Debug, true,  true)]
        [InlineData(LogLevel.Debug, LogLevel.Trace, true,  false)]
        [InlineData(LogLevel.Trace, LogLevel.Debug, false, false)]
        [InlineData(LogLevel.Info,  LogLevel.Info,  true,  true)]
        [InlineData(LogLevel.Warn,  LogLevel.Info,  true,  false)]
        internal void IsEnabled_DefaultImpl_RespectsMinLevelAndDebugSwitch(
            LogLevel minimumLevel, LogLevel queryLevel, bool debugEnabled, bool expected)
        {
            var (logger, _) = Make(minimumLevel, debugEnabled);

            bool actual = logger.IsEnabled(LogCategory.Core, queryLevel);

            Assert.Equal(expected, actual);
        }
    }
}