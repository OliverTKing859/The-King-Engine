using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Cursor.Manager
{
    /// <summary>
    ///     🤝 Defines the lifecycle contract for the cursor manager responsible for
    ///     pre-tick cursor processing and resource disposal.
    /// </summary>
    internal interface ICursorManager :
        IPreTickable,
        IDisposable
    { }
}
