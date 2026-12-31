using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Core.Threading;

/// <summary>
///     Immutable frame describing one thread's active role binding.
/// </summary>
internal sealed class RoleFrame(
    EngineThreadingContext context,
    ThreadRole             role,
    Thread                 thread,
    RoleFrame?             previous
    )
{
    public EngineThreadingContext Context { get; } = context;

    public ThreadRole Role { get; } = role;

    public Thread Thread { get; } = thread;

    public RoleFrame? Previous { get; } = previous;
}