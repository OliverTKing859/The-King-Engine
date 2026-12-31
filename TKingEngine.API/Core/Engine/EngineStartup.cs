using System.Reflection;
using System.Runtime.Loader;

using TKingEngine.API.Core.Game;

namespace TKingEngine.API.Core.Engine
{
    /// <summary>
    ///     🚀 Public game-facing startup facade of the engine API.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         A game starts the engine exclusively through this facade and the public
    ///         <see cref="IGame"/> contract. The game neither references nor sees the
    ///         internal Root startup implementation (<c>EngineIgniter</c>) or any other
    ///         internal engine assembly.
    ///     </para>
    ///     <para>
    ///         The facade resolves the engine runtime startup contract
    ///         (<see cref="IEngineStartup"/>) from the engine runtime assembly deployed
    ///         alongside the game. The API carries no compile-time dependency on Root.
    ///         Because the engine runtime is deployed as loose assemblies (not listed in
    ///         the game's deps.json), the facade loads it by path and registers a
    ///         resolving handler that probes the application base directory for the
    ///         remaining engine closure. All engine assemblies load into the default
    ///         context, so the public API contract types keep a single shared identity.
    ///     </para>
    /// </remarks>
    public static class EngineStartup
    {
        private const string RuntimeAssemblyName = "TKingEngine.Root";

        /// <summary>
        ///     Composes and runs the engine for <paramref name="game"/> until the platform
        ///     requests shutdown.
        /// </summary>
        /// <param name="game">Game implementation driven by the engine runtime.</param>
        /// <param name="gameConfig">Optional configuration owned by this game instance.</param>
        public static void Start(IGame game, GameConfig? gameConfig = null)
        {
            ArgumentNullException.ThrowIfNull(game);
            ResolveStartup().Start(game, gameConfig ?? new GameConfig());
        }

        private static IEngineStartup ResolveStartup()
        {
            string rootPath = Path.Combine(AppContext.BaseDirectory, RuntimeAssemblyName + ".dll");
            if (!File.Exists(rootPath))
                throw new InvalidOperationException(
                    $"The engine runtime '{RuntimeAssemblyName}.dll' was not found in '{AppContext.BaseDirectory}'. " +
                    "Ensure the engine runtime is deployed alongside the game."
                    );

            // ═══ The engine closure is deployed as loose assemblies outside the game's
            // ═══ deps. json; resolve them from the application base on demand.
            AssemblyLoadContext.Default.Resolving -= ResolveEngineAssembly;
            AssemblyLoadContext.Default.Resolving += ResolveEngineAssembly;

            Assembly runtime = AssemblyLoadContext.Default.LoadFromAssemblyPath(rootPath);
            Type? startupType = runtime.GetTypes().FirstOrDefault(static type =>
                typeof(IEngineStartup).IsAssignableFrom(type)
                && type.IsClass
                && !type.IsAbstract
                && type.GetConstructor(Type.EmptyTypes) is not null
            );

            if (startupType is null)
                throw new InvalidOperationException(
                    $"No public {nameof(IEngineStartup)} implementation was found in '{RuntimeAssemblyName}'."
                    );

            return (IEngineStartup)Activator.CreateInstance(startupType)!;
        }

        private static Assembly? ResolveEngineAssembly(AssemblyLoadContext context, AssemblyName name)
        {
            string path = Path.Combine(AppContext.BaseDirectory, (name.Name ?? string.Empty) + ".dll");

            return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
        }
    }
}