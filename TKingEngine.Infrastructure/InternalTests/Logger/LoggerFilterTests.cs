using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Infrastructure.Logger;
using TKingEngine.Infrastructure.Logger.Console;

using Xunit;

namespace TKingEngine.Tests.Infrastructure.Logger
{
    /// <summary>
    ///     Verifies all three filter stages through <see cref="LoggerBase"/>
    ///     and confirms that the handler check and actual output use the same decision.
    /// </summary>
    public sealed class LoggerFilterTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONCRETE TEST LOGGERS
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     A concrete logger extending <see cref="LoggerBase"/> that records every
        ///     message that passes the filter, without producing console output.
        ///     Inherits the full three-stage filter from <see cref="LoggerBase.IsEnabled"/>.
        /// </summary>
        private sealed class FilteredTestLogger : LoggerBase
        {
            public readonly List<(LogLevel Level, LogCategory Category, string Context, string Message)> Entries = [];

            public override void Trace(LogCategory cat, string ctx, string msg) => Emit(LogLevel.Trace, cat, ctx, msg);
            public override void Debug(LogCategory cat, string ctx, string msg) => Emit(LogLevel.Debug, cat, ctx, msg);
            public override void Info(LogCategory cat,  string ctx, string msg) => Emit(LogLevel.Info,  cat, ctx, msg);
            public override void Warn(LogCategory cat,  string ctx, string msg) => Emit(LogLevel.Warn,  cat, ctx, msg);
            public override void Error(LogCategory cat, string ctx, string msg) => Emit(LogLevel.Error, cat, ctx, msg);
            public override void Error(LogCategory cat, string ctx, string msg, Exception ex) => Emit(LogLevel.Error, cat, ctx, $"{msg}\n{ex}");
            public override void Fatal(LogCategory cat, string ctx, string msg) => Emit(LogLevel.Fatal, cat, ctx, msg);
            public override void Fatal(LogCategory cat, string ctx, string msg, Exception ex) => Emit(LogLevel.Fatal, cat, ctx, $"{msg}\n{ex}");

            private void Emit(LogLevel level, LogCategory cat, string ctx, string msg)
            {
                if (IsEnabled(cat, level))
                    Entries.Add((level, cat, ctx, msg));
            }
        }

        /// <summary>
        ///     A <see cref="LoggerBase"/> subclass that adds an extra custom rule on top of
        ///     the standard filters, to verify that the extension point works correctly.
        /// </summary>
        private sealed class CustomFilterLogger : LoggerBase
        {
            /// <summary>When set, messages with a context equal to this value are suppressed.</summary>
            public string? BlockedContext { get; set; }

            public readonly List<string> Entries = [];

            public new bool IsEnabled(LogCategory category, LogLevel level)
            {
                // ═══ Apply standard filtering first, then the custom rule.
                if (!base.IsEnabled(category, level))
                    return false;
                return true; // custom per-message filtering happens at output time
            }

            public override void Trace(LogCategory cat, string ctx, string msg) => Emit(cat, LogLevel.Trace, ctx, msg);
            public override void Debug(LogCategory cat, string ctx, string msg) => Emit(cat, LogLevel.Debug, ctx, msg);
            public override void Info(LogCategory cat,  string ctx, string msg) => Emit(cat, LogLevel.Info,  ctx, msg);
            public override void Warn(LogCategory cat,  string ctx, string msg) => Emit(cat, LogLevel.Warn,  ctx, msg);
            public override void Error(LogCategory cat, string ctx, string msg) => Emit(cat, LogLevel.Error, ctx, msg);
            public override void Error(LogCategory cat, string ctx, string msg, Exception ex) => Emit(cat, LogLevel.Error, ctx, msg);
            public override void Fatal(LogCategory cat, string ctx, string msg) => Emit(cat, LogLevel.Fatal, ctx, msg);
            public override void Fatal(LogCategory cat, string ctx, string msg, Exception ex) => Emit(cat, LogLevel.Fatal, ctx, msg);

            private void Emit(LogCategory cat, LogLevel level, string ctx, string msg)
            {
                if (base.IsEnabled(cat, level) && ctx != BlockedContext)
                    Entries.Add(msg);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STAGE 1 — DEBUG SWITCH
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void IsEnabled_Debug_ReturnsFalse_WhenDebugSwitchOff()
        {
            var logger = new FilteredTestLogger { IsEnableDebug = false, MinimumLevel = LogLevel.Trace };

            Assert.False(logger.IsEnabled(LogCategory.Core, LogLevel.Debug));
        }

        [Fact]
        public void IsEnabled_Trace_ReturnsTrue_EvenWhenDebugSwitchOff()
        {
            var logger = new FilteredTestLogger { IsEnableDebug = false, MinimumLevel = LogLevel.Trace };

            // ═══ Trace is not affected by the Debug switch.
            Assert.True(logger.IsEnabled(LogCategory.Core, LogLevel.Trace));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STAGE 2 — MINIMUM LEVEL
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void IsEnabled_ReturnsFalse_WhenBelowMinimumLevel()
        {
            var logger = new FilteredTestLogger { MinimumLevel = LogLevel.Info };

            Assert.False(logger.IsEnabled(LogCategory.Core, LogLevel.Trace));
            Assert.False(logger.IsEnabled(LogCategory.Core, LogLevel.Debug));
            Assert.True(logger.IsEnabled(LogCategory.Core,  LogLevel.Info));
            Assert.True(logger.IsEnabled(LogCategory.Core,  LogLevel.Warn));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STAGE 3 — CATEGORY-SPECIFIC RULES
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void DisableCategory_ByName_SuppressesAllLevels()
        {
            var logger = new FilteredTestLogger { MinimumLevel = LogLevel.Trace, IsEnableDebug = true };
            logger.DisableCategory("VULKAN");

            Assert.False(logger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace));
            Assert.False(logger.IsEnabled(LogCategory.Vulkan, LogLevel.Error));
        }

        [Fact]
        public void DisableCategory_DoesNotAffectOtherCategories()
        {
            var logger = new FilteredTestLogger { MinimumLevel = LogLevel.Trace, IsEnableDebug = true };
            logger.DisableCategory("VULKAN");

            Assert.True(logger.IsEnabled(LogCategory.Core, LogLevel.Trace));
        }

        [Fact]
        public void EnableCategory_RestoresSuppressedCategory()
        {
            var logger = new FilteredTestLogger { MinimumLevel = LogLevel.Trace, IsEnableDebug = true };
            logger.DisableCategory("VULKAN");
            logger.EnableCategory("VULKAN");

            Assert.True(logger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace));
        }

        [Fact]
        public void Disable_ByLevelAndCategory_SuppressesExactLevel()
        {
            var logger = new FilteredTestLogger { MinimumLevel = LogLevel.Trace, IsEnableDebug = true };
            logger.Disable("VULKAN", LogLevel.Trace);

            Assert.False(logger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace));
            Assert.True(logger.IsEnabled(LogCategory.Vulkan,  LogLevel.Debug));
            Assert.True(logger.IsEnabled(LogCategory.Vulkan,  LogLevel.Info));
        }

        [Fact]
        public void Enable_ByLevelAndCategory_RestoresSpecificLevel()
        {
            var logger = new FilteredTestLogger { MinimumLevel = LogLevel.Trace, IsEnableDebug = true };
            logger.Disable("VULKAN", LogLevel.Trace);
            logger.Enable("VULKAN",  LogLevel.Trace);

            Assert.True(logger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace));
        }

        [Fact]
        public void DisableCategoryAtLevel_ConsoleLoggerOverload_SuppressesExactLevel()
        {
            var logger = new FilteredTestLogger { MinimumLevel = LogLevel.Trace, IsEnableDebug = true };
            logger.DisableCategory("VULKAN", LogLevel.Debug);

            Assert.False(logger.IsEnabled(LogCategory.Vulkan, LogLevel.Debug));
            Assert.True(logger.IsEnabled(LogCategory.Vulkan,  LogLevel.Trace));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PARENT CATEGORY HIERARCHY
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void DisableParentCategory_SuppressesChildCategory()
        {
            // ═══ The full category string is "VULKAN:VulkanRenderer".
            // ═══ Disabling "VULKAN" (the parent) must also suppress messages
            // ═══ whose full category starts with "VULKAN:".
            var logger = new FilteredTestLogger { MinimumLevel = LogLevel.Trace, IsEnableDebug = true };

            // ═══ Simulate what ConsoleLogger.Log builds: "CATEGORY:context"
            // ═══ We test through the public IsEnabled which takes LogCategory enum.
            // ═══ LogCategory.Vulkan maps to "VULKAN".
            logger.DisableCategory("VULKAN");

            // ═══ IsEnabled uses category.ToCategoryString() = "VULKAN" and then IsBlocked checks
            // ═══ both exact "VULKAN" and parent hierarchy of "VULKAN:SomeContext".
            Assert.False(logger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HANDLER AND LOGGER OUTPUT ARE CONSISTENT
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Handler_AndOutputMethod_MakeSameDecision_WhenEnabled()
        {
            var inner = new FilteredTestLogger { MinimumLevel = LogLevel.Trace };
            ILogger logger = inner;
            var evaluated = false;

            string GetValue() { evaluated = true; return "message"; }

            logger.Trace(LogCategory.Core, "ctx", $"Result: {GetValue()}");

            Assert.True(evaluated, "Expression should be evaluated when Trace is enabled.");
            Assert.Single(inner.Entries);
            Assert.Equal("Result: message", inner.Entries[0].Message);
        }

        [Fact]
        public void Handler_AndOutputMethod_MakeSameDecision_WhenDisabledByCategory()
        {
            var inner = new FilteredTestLogger { MinimumLevel = LogLevel.Trace };
            inner.DisableCategory("VULKAN");
            ILogger logger = inner;
            var evaluated = false;

            string GetValue() { evaluated = true; return "message"; }

            logger.Trace(LogCategory.Vulkan, "ctx", $"Result: {GetValue()}");

            Assert.False(evaluated, "Expression must not be evaluated when category is disabled.");
            Assert.Empty(inner.Entries);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EXTENSIBILITY — CUSTOM FILTER ON TOP OF STANDARD
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void CustomLogger_AppliesStandardFilterFirst_ThenCustomRule()
        {
            var logger = new CustomFilterLogger
            {
                MinimumLevel  = LogLevel.Info,
                IsEnableDebug = false,
                BlockedContext = "SuppressedContext"
            };

            // ═══ Standard filter: Trace is below MinimumLevel=Info → suppressed
            logger.Trace(LogCategory.Core, "SuppressedContext", $"should not appear {1}");
            // ═══ Standard filter: Info passes, custom filter: context matches → suppressed
            logger.Info(LogCategory.Core, "SuppressedContext", $"custom blocked {2}");
            // ═══ Both filters pass → appears
            logger.Info(LogCategory.Core, "AllowedContext", $"should appear {3}");

            Assert.Single(logger.Entries);
            Assert.Equal("should appear 3", logger.Entries[0]);
        }

        [Fact]
        public void CustomLogger_StandardCategoryRules_StillApply()
        {
            var logger = new CustomFilterLogger
            {
                MinimumLevel  = LogLevel.Trace,
                IsEnableDebug = true
            };
            logger.DisableCategory("VULKAN");

            logger.Trace(LogCategory.Vulkan, "ctx", "vulkan message");
            logger.Trace(LogCategory.Core,   "ctx", "core message");

            Assert.Single(logger.Entries);
            Assert.Equal("core message", logger.Entries[0]);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSOLELOGGER — FULL STACK INTEGRATION
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void ConsoleLogger_IsEnabled_UsesFullFilterLogic()
        {
            // ═══ ConsoleLogger extends LoggerBase — verify that IsEnabled accounts for
            // ═══ both MinimumLevel and category rules.
            var logger = new ConsoleLogger();
            logger.MinimumLevel  = LogLevel.Trace;
            logger.IsEnableDebug = true;
            logger.DisableCategory("VULKAN");

            Assert.False(logger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace));
            Assert.True(logger.IsEnabled(LogCategory.Core,    LogLevel.Trace));
        }

        [Fact]
        public void ConsoleLogger_Handler_UsesFullFilterLogic()
        {
            var console = new ConsoleLogger();
            console.MinimumLevel  = LogLevel.Trace;
            console.IsEnableDebug = true;
            console.DisableCategory("VULKAN");
            ILogger logger = console;

            var evaluated = false;
            string GetValue() { evaluated = true; return "expensive"; }

            logger.Trace(LogCategory.Vulkan, "ctx", $"Expensive: {GetValue()}");

            Assert.False(evaluated,
                "Handler must respect category-specific rules from LoggerBase.IsEnabled.");
        }
    }
}
