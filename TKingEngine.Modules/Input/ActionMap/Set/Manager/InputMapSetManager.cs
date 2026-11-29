using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Map.Handle;

using TKingEngine.Modules.Input.Map.Set;
using TKingEngine.Modules.Input.Registry;

namespace TKingEngine.Modules.Input.ActionMap.Set.Manager
{
    /// <summary>
    ///     🧠 <b>Input context manager</b> responsible for registering input context
    ///     definitions and selecting the context used for input evaluation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 The manager owns the registered <see cref="IInputMapSet"/> definitions
    ///         and associates them with their corresponding <see cref="InputMapSetHandle"/>
    ///         instances.
    ///     </para>
    ///
    ///     <para>
    ///         📚 Action map storage and whitelist application remain the responsibility
    ///         of the <see cref="IInputRegistry"/>. During context selection, the manager
    ///         passes the selected context's map identifiers to the registry.
    ///     </para>
    ///
    ///     <para>
    ///         🩷 Selecting a context replaces the previously selected input state.
    ///         This manager does not maintain individual activation state for action maps.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IInputMapSetManager" />
    ///         <seealso cref="IInputMapSet" />
    ///         <seealso cref="IInputRegistry" />
    ///     </para>
    /// </remarks>
    internal sealed class InputMapSetManager : IInputMapSetManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>>Console logger used for context management diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        /// <summary>📦 <i>Logging category used for input context management.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifying the input context manager.</i></summary>
        private static readonly string      LogContext  = "ContextManager";

        /// <summary>📚 <i>Input registry used for action map resolution and whitelist application.</i></summary>
        private readonly IInputRegistry _registry;
        /// <summary>📦 <i>Registered input contexts indexed by their handles.</i></summary>
        private readonly Dictionary<InputMapSetHandle, IInputMapSet> _sets = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputMapSet CurrentMapSet { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputMapSetManager"/> class
        ///     with required registry and logging dependencies.
        /// </summary>
        /// <param name="registry">📚 <i>Input registry used to enable or disable action maps.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger used for diagnostics and context tracking.</i></param>
        public InputMapSetManager(
            IInputRegistry registry,
            ILogger        logger
            )
        {
            this._registry = registry;
            this._logger   = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTER CONTEXT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void RegisterMapSet(
            InputMapSetHandle handle,
            params string[]    mapNames
            )
        {
            ArgumentNullException.ThrowIfNull(mapNames);

            if (_sets.ContainsKey(handle))
            {
                _logger.Warn(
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

                if (_registry.GetMap(mapName) is null)
                {
                    _logger.Error(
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

            var set = new InputMapSet(handle.Name, mapNames);

            _sets.Add(handle, set);

            _logger.Debug(
                LogCategory,
                LogContext,
                $"Context '{handle.Name}' registered with maps: [{string.Join(", ", mapNames)}]"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SET CONTEXT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void SetActiveMapSet(InputMapSetHandle handle)
        {
            if (!_sets.TryGetValue(handle, out var set))
            {
                _logger.Warn(
                    LogCategory,
                    LogContext,
                    $"SetContext: context '{handle.Name}' not found"
                );

                return;
            }

            _registry.SetMapWhitelist(set.MapNames);

            CurrentMapSet = set;

            _logger.Debug(
                LogCategory,
                LogContext,
                $"Input context set to '{set.Name}'"
            );
        }
    }
}
