using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Core.Threading;

/// <summary>Thrown when an operation is invoked outside its owning TKE execution role.</summary>
internal sealed class ThreadAffinityException : InvalidOperationException
{

    public ThreadRole ExpectedRole { get; }

    public ThreadRole ActualRole { get; }

    public int ActualThreadId { get; }

    public int? OwnerThreadId { get; }
    public ThreadAffinityException(
        ThreadRole expectedRole,
        ThreadRole actualRole,
        int        actualThreadId,
        int?       ownerThreadId = null
        )
        : base(CreateMessage(
            expectedRole,
            actualRole,
            actualThreadId,
            ownerThreadId
            )
        )
    {
        ExpectedRole   = expectedRole;
        ActualRole     = actualRole;
        ActualThreadId = actualThreadId;
        OwnerThreadId  = ownerThreadId;
    }

    private static string CreateMessage(
        ThreadRole expectedRole,
        ThreadRole actualRole,
        int        actualThreadId,
        int?       ownerThreadId
        )
    {
        string owner = ownerThreadId is int id
            ? $" Owner thread: {id}."
            : string.Empty;

        return $"Thread affinity violation. Expected role {expectedRole}; actual role {actualRole} on managed thread {actualThreadId}.{owner}";
    }
}
