using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Context.Handle;

using TKingEngine.Modules.Input.Registry;

namespace TKingEngine.Modules.Input.Context
{
    /// <summary>
    ///     🧠 <b>Context manager</b> responsible for resolving input contexts
    ///     and forwarding activation commands to associated action maps.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Coordinates context-based activation requests by resolving registered action maps
    ///         through the input registry.
    ///     </para>
    ///     <para>
    ///         The primary operational workflow consists of:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="RegisterContext"/></term>
    ///                 <description>📜 <i>Registers input context definitions bound to unique handles.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="EnableContext"/></term>
    ///                 <description>🗺️ <i>Looks up mapped action maps and activates them within the input registry.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="DisableContext"/></term>
    ///                 <description>🗺️ <i>Looks up mapped action maps and deactivates them within the input registry.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputContextService"/>
    ///         <seealso cref="InputRegistry"/>
    ///         <seealso cref="InputContext"/>
    ///     </para>
    /// </remarks>
    public sealed class InputContextManager : IInputContextService
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly ILogger            logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "ContextManager";

        /// <summary>📚 <i>Engine input registry providing map resolution.</i></summary>
        private readonly InputRegistry registry;
        /// <summary>📦 <i>Dictionary storing registered input contexts keyed by handle.</i></summary>
        private readonly Dictionary<InputContextHandle, InputContext> contexts = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputContextManager"/> class
        ///     with required registry and logging dependencies.
        /// </summary>
        /// <param name="registry">📚 <i>Input registry used to enable or disable action maps.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger used for diagnostics and context tracking.</i></param>
        public InputContextManager(
            InputRegistry registry,
            ILogger       logger
            )
        {
            this.logger   = logger;
            this.registry = registry;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTREGISTRY - CONTEXT SYSTEM
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void RegisterContext(
            InputContextHandle handle,
            params string[]    mapNames
            )
        {
            if (contexts.ContainsKey(handle))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Context '{handle.Name}' already registered – skipping"
                );

                return;
            }

            var context = new InputContext(
                handle.Name,
                mapNames
            );

            contexts[handle] = context;

            logger.Debug(
                LogCategory,
                LogContext,
                $"Context '{handle.Name}' registered with maps: [{string.Join(", ", mapNames)}]"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUT – CONTEXT SWITCHING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void EnableContext(InputContextHandle handle)
        {
            if (!contexts.TryGetValue(handle, out var context))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"EnableContext: context '{handle.Name}' not found"
                );

                return;
            }

            var mapNames = context.MapNames;

            for (int i = 0; i < mapNames.Count; i++)
            {
                var map = registry.GetMap(mapNames[i]);

                if (map is null)
                {
                    logger.Warn(
                        LogCategory,
                        LogContext,
                        $"EnableContext '{handle.Name}': map '{mapNames[i]}' not found"
                    );

                    continue;
                }

                map.Enable();
            }

            logger.Debug(
                LogCategory,
                LogContext,
                $"Context '{handle.Name}' enabled"
            );
        }

        /// <inheritdoc />
        public void DisableContext(InputContextHandle handle)
        {
            if (!contexts.TryGetValue(handle, out var context))
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"DisableContext: context '{handle.Name}' not found"
                );

                return;
            }

            var mapNames = context.MapNames;

            for (int i = 0; i < mapNames.Count; i++)
            {
                var map = registry.GetMap(mapNames[i]);

                if (map is null)
                {
                    logger.Warn(
                        LogCategory,
                        LogContext,
                        $"DisableContext '{handle.Name}': map '{mapNames[i]}' not found"
                    );
                    continue;
                }

                map.Disable();
            }

            logger.Debug(
                LogCategory,
                LogContext,
                $"Context '{handle.Name}' disabled"
            );
        }
    }
}
