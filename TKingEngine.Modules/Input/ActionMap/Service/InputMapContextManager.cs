using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Context.Handle;
using TKingEngine.Modules.Input.Map.Context;
using TKingEngine.Modules.Input.Registry;

namespace TKingEngine.Modules.Input.Map.Service
{
    /// <summary>
    ///     🧠 <b>Context manager</b> responsible for registering and selecting
    ///     complete input-map whitelists.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The manager owns context definitions while <see cref="InputRegistry"/>
    ///         remains responsible for action-map storage and evaluation.
    ///     </para>
    ///     <para>
    ///         An input context defines the complete set of action maps permitted
    ///         to participate in input evaluation.
    ///     </para>
    ///     <para>
    ///         Selecting a context replaces the previously selected input state.
    ///         Individual contexts and action maps are never manually enabled
    ///         or disabled by this manager.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputMapContextManager"/>
    ///         <seealso cref="IInputRegistry"/>
    ///         <seealso cref="IInputMapContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputMapContextManager : IInputMapContextManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "ContextManager";

        /// <summary>📚 <i>Engine input registry providing map resolution.</i></summary>
        private readonly IInputRegistry registry;
        /// <summary>📦 <i>Dictionary storing registered input contexts keyed by handle.</i></summary>
        private readonly Dictionary<InputContextHandle, IInputMapContext> contexts = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputMapContext CurrentContext { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputMapContextManager"/> class
        ///     with required registry and logging dependencies.
        /// </summary>
        /// <param name="registry">📚 <i>Input registry used to enable or disable action maps.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger used for diagnostics and context tracking.</i></param>
        public InputMapContextManager(
            IInputRegistry registry,
            ILogger        logger
            )
        {
            this.registry = registry;
            this.logger   = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTER CONTEXT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void RegisterContext(
            InputContextHandle handle,
            params string[]    mapNames
            )
        {
            ArgumentNullException.ThrowIfNull(mapNames);

            if (contexts.ContainsKey(handle))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Context '{handle.Name}' already registered"
                );

                return;
            }

            for (int i = 0; i < mapNames.Length; i++)
            {
                var mapName = mapNames[i];

                ArgumentException.ThrowIfNullOrWhiteSpace(mapName);

                if (registry.GetMap(mapName) is null)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"{LogCategory}:{LogContext} " +
                        $"Context '{handle.Name}' references unknown action map '{mapName}'."
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} " +
                        $"Context '{handle.Name}' references unknown action map '{mapName}'."
                    );
                }
            }

            var context = new InputMapContext(handle.Name, mapNames);

            contexts.Add(handle, context);

            logger.Debug(
                LogCategory,
                LogContext,
                $"Context '{handle.Name}' registered with maps: [{string.Join(", ", mapNames)}]"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SET CONTEXT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void SetContext(InputContextHandle handle)
        {
            if (!contexts.TryGetValue(handle, out var context))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"SetContext: context '{handle.Name}' not found"
                );

                return;
            }

            registry.SetMapWhitelist(context.MapNames);

            CurrentContext = context;

            logger.Debug(
                LogCategory,
                LogContext,
                $"Input context set to '{context.Name}'"
            );
        }
    }
}
