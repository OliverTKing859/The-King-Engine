using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Composition.Bootstrap;
using TKingEngine.Composition.Registration;
using TKingEngine.Composition.Runtime;

using TKingEngine.Core.Runtime;
using TKingEngine.Core.Runtime.Contracts;

using TKingEngine.Infrastructure.Logger.Boot;
using TKingEngine.Infrastructure.Logger.Console;

namespace TKingEngine.Composition
{
    /// <summary>
    ///     🚀 <b>Root composition entry point</b> coordinating the composition sequence.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The builder coordinates the composition order only. Cohesive responsibilities
    ///         are delegated to dedicated components:
    ///         <list type="bullet">
    ///             <item><description>Runtime Creation — <see cref="EngineRuntimeCreation"/>.</description></item>
    ///             <item><description>Configuration Bootstrap — <see cref="ConfigurationBootstrap"/>.</description></item>
    ///             <item><description>Module Registration — <see cref="ModuleRegistration"/>.</description></item>
    ///             <item><description>Service Registration — <see cref="ServiceRegistration"/>.</description></item>
    ///             <item><description>Context Creation / Loop Configuration — <see cref="EngineRuntimeWiring"/>.</description></item>
    ///             <item><description>Runtime Lifecycle Binding — <see cref="EngineRuntimeLifecycleBindings"/>.</description></item>
    ///             <item><description>Rollback / Cleanup — <see cref="CompositionCleanup"/>.</description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         The engine logger is created early through the Infrastructure console logger
    ///         factory; its category visibility is applied from the TOML boot configuration
    ///         (<c>EngineLoggerVisible.toml</c>) once the boot configuration is loaded.
    ///         Runtime objects are created exclusively through the Core runtime factory and
    ///         consumed as contracts; concrete runtime implementations remain internal.
    ///         The lifecycle, threading, disposal and rollback semantics are unchanged.
    ///     </para>
    ///     <para>⛔ Main-Thread <b>ONLY</b>.</para>
    /// </remarks>
    internal sealed class EngineCompositionBuilder
    {
        /// <summary>
        ///     🏗️ Builds and wires a fully initialized engine instance from the supplied game.
        /// </summary>
        /// <param name="game">🎮 Game specification supplying custom runtime initialization.</param>
        /// <param name="gameConfig">⚙️ Configuration owned by this game instance.</param>
        /// <returns>A delegate that enters the configured platform runtime.</returns>
        internal Action Build(IGame game, GameConfig gameConfig)
        {
            ArgumentNullException.ThrowIfNull(game);
            ArgumentNullException.ThrowIfNull(gameConfig);

            // ═══ Logger is available before any runtime or module work; visibility is applied
            // ═══ from the boot configuration as soon as it is loaded.
            ILogger logger = ConsoleLoggerFactory.Create();

            IEngineRuntimeFactory factory = EngineRuntimeFactory.Instance;
            EngineRuntimeCore runtime = EngineRuntimeCreation.Create(factory, logger);

            try
            {
                // ═══ Bootstrap: resolve configuration roots, load boot files and resolve backend
                // ═══ selections before any module is instantiated.
                ConfigurationBootstrapResult bootstrap = ConfigurationBootstrap.Resolve(logger);
                LoggerBootVisibility.Apply(logger, bootstrap.Configuration);

                EngineModules modules = new ModuleRegistration(
                    logger,
                    bootstrap.Roots,
                    bootstrap.Providers,
                    gameConfig
                    ).Register(runtime.Orchestrator);

                new ServiceRegistration().Register(
                    runtime.Orchestrator.ServiceRegistry,
                    runtime.EventBus,
                    runtime.Threading,
                    runtime.WorkerPool,
                    runtime.Diagnostics,
                    runtime.GameThreadServices
                    );

                runtime.Orchestrator.RunBuildPhase();
                runtime.Orchestrator.RunConfigurePhase();
                runtime.Orchestrator.RunWirePhase();
                runtime.Orchestrator.RunValidatePhase();

                EngineRuntimeWiringResult wiring = EngineRuntimeWiring.Wire(
                    factory, runtime, modules, game, logger
                    );

                new EngineRuntimeLifecycleBindings(
                    logger,
                    runtime.Orchestrator,
                    wiring.Loop,
                    runtime.Threading,
                    modules,
                    wiring.WindowAdapter
                    ).Bind();

                return wiring.Loop.Run;
            }

            catch (Exception buildFailure)
            {
                CompositionCleanup.Rollback(runtime, buildFailure);
                throw; // unreachable: Rollback always rethrows the build failure or an aggregate.
            }
        }
    }
}