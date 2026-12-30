using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Core.Threading;

/// <summary>
///     Engine-lifetime owner for logical role scopes, affinity diagnostics,
///     and the root cancellation token. It does not create operating-system threads.
/// </summary>
internal sealed class EngineThreadingContext : IEngineThreadingContext
{
    [ThreadStatic]
    private static RoleFrame? currentFrame;

    private readonly CancellationTokenSource _cancellation = new();
    private readonly CancellationToken       _cancellationToken;
    private readonly Thread?[]               _roleOwners;
    private readonly object[]                _roleGates;
    private readonly int[]                   _activeRoleScopes;
    private          int                     _state = (int)ThreadingLifecycleState.Created;
    private          int                     _cancellationSignalState;
    private          int                     _cancellationSignalThreadId;

    /// <inheritdoc />
    public ThreadingLifecycleState State
        => (ThreadingLifecycleState)Volatile.Read(ref _state);

    /// <inheritdoc />
    public CancellationToken CancellationToken => _cancellationToken;

    /// <inheritdoc />
    public ThreadRole CurrentRole
        => ReferenceEquals(currentFrame?.Context, this)
            ? currentFrame.Role
            : ThreadRole.Unknown;

    /// <inheritdoc />
    public int CurrentManagedThreadId => Environment.CurrentManagedThreadId;

    public EngineThreadingContext()
    {
        _cancellationToken = _cancellation.Token;
        int roleCount = Enum.GetValues<ThreadRole>().Length;
        _roleOwners       = new Thread?[roleCount];
        _roleGates        = Enumerable.Range(0, roleCount).Select(_ => new object()).ToArray();
        _activeRoleScopes = new int[roleCount];
    }

    /// <inheritdoc />
    public bool IsRoleOwnerThread(ThreadRole role)
    {
        if (role is ThreadRole.Unknown or ThreadRole.Worker || !Enum.IsDefined(role))
            return false;

        return ReferenceEquals(
            Volatile.Read(ref _roleOwners[(int)role]),
            Thread.CurrentThread
            );
    }

    /// <inheritdoc />
    public void Start()
    {
        if (Interlocked.CompareExchange(
                ref _state,
                (int)ThreadingLifecycleState.Starting,
                (int)ThreadingLifecycleState.Created
                )
            != (int)ThreadingLifecycleState.Created)
        {
            throw new InvalidOperationException(
                $"Cannot start threading context in state {State}."
                );
        }

        if (Interlocked.CompareExchange(
                ref _state,
                (int)ThreadingLifecycleState.Running,
                (int)ThreadingLifecycleState.Starting
                )
            != (int)ThreadingLifecycleState.Starting)
        {
            throw new InvalidOperationException(
                $"Threading-context startup was interrupted in state {State}."
                );
        }
    }

    /// <inheritdoc />
    public IDisposable EnterRole(ThreadRole role)
    {
        if (role is ThreadRole.Unknown || !Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(
                nameof(role),
                role,
                "A concrete TKE thread role is required."
                );

        ThreadingLifecycleState currentState = State;

        if (!CanEnterRole(currentState, role))
            throw new InvalidOperationException(
                $"Cannot enter role {role} in threading-context state {State}."
                );

        Thread thread = Thread.CurrentThread;
        int roleIndex = (int)role;

        lock (_roleGates[roleIndex])
        {
            currentState = State;

            if (!CanEnterRole(currentState, role))
            {
                throw new InvalidOperationException(
                    $"Cannot enter role {role} in threading-context state {State}."
                    );
            }

            if (role != ThreadRole.Worker)
            {
                Thread? owner = _roleOwners[roleIndex];

                if (owner is not null && !ReferenceEquals(owner, thread))
                {
                    throw new ThreadAffinityException(
                        role,
                        CurrentRole,
                        thread.ManagedThreadId,
                        owner.ManagedThreadId
                        );
                }

                _roleOwners[roleIndex] = thread;
            }

            _activeRoleScopes[roleIndex]++;
        }

        RoleFrame frame = new(this, role, thread, currentFrame);
        currentFrame = frame;

        return new RoleScope(frame);
    }

    /// <inheritdoc />
    public void RequireRole(ThreadRole expectedRole)
    {
        if (expectedRole is ThreadRole.Unknown || !Enum.IsDefined(expectedRole))
            throw new ArgumentOutOfRangeException(
                nameof(expectedRole),
                expectedRole,
                "A concrete TKE thread role is required."
                );

        RoleFrame? frame = currentFrame;
        ThreadRole actualRole = ReferenceEquals(frame?.Context, this)
            ? frame.Role
            : ThreadRole.Unknown;

        if (actualRole != expectedRole ||
            (frame is not null && !ReferenceEquals(frame.Thread, Thread.CurrentThread)))
        {
            Thread? owner = expectedRole == ThreadRole.Worker
                ? null
                : Volatile.Read(ref _roleOwners[(int)expectedRole]);

            throw new ThreadAffinityException(
                expectedRole,
                actualRole,
                Environment.CurrentManagedThreadId,
                owner?.ManagedThreadId
                );
        }
    }

    /// <inheritdoc />
    public void RequireRoleOwnerThread(ThreadRole expectedRole)
    {
        if (expectedRole is ThreadRole.Unknown or ThreadRole.Worker || !Enum.IsDefined(expectedRole))
            throw new ArgumentOutOfRangeException(
                nameof(expectedRole),
                expectedRole,
                "An exclusive TKE role is required."
                );

        if (IsRoleOwnerThread(expectedRole))
            return;

        Thread? owner = Volatile.Read(ref _roleOwners[(int)expectedRole]);
        throw new ThreadAffinityException(
            expectedRole,
            CurrentRole,
            Environment.CurrentManagedThreadId,
            owner?.ManagedThreadId
            );
    }

    /// <inheritdoc />
    public void ReleaseRoleOwner(ThreadRole role)
    {
        if (role is ThreadRole.Unknown or ThreadRole.Worker || !Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(
                nameof(role),
                role,
                "Only an exclusive TKE role owner can be released."
                );

        if (State != ThreadingLifecycleState.Running)
            throw new InvalidOperationException(
                $"Cannot transfer role {role} in threading-context state {State}."
                );

        int roleIndex = (int)role;
        lock (_roleGates[roleIndex])
        {
            if (_activeRoleScopes[roleIndex] != 0)
                throw new InvalidOperationException(
                    $"Cannot release role {role} while one or more role scopes are active."
                    );

            Thread? owner = _roleOwners[roleIndex];
            if (owner is null)
                return;

            if (!ReferenceEquals(owner, Thread.CurrentThread))
            {
                throw new ThreadAffinityException(
                    role,
                    CurrentRole,
                    Environment.CurrentManagedThreadId,
                    owner.ManagedThreadId
                    );
            }

            _roleOwners[roleIndex] = null;
        }
    }

    /// <inheritdoc />
    public void BeginShutdown()
    {
        while (true)
        {
            ThreadingLifecycleState current = State;

            if (current is ThreadingLifecycleState.Stopped or ThreadingLifecycleState.Disposed)
            {
                return;
            }

            if (current == ThreadingLifecycleState.Stopping)
            {
                SignalCancellation();

                return;
            }

            if (Interlocked.CompareExchange(
                    ref _state,
                    (int)ThreadingLifecycleState.Stopping,
                    (int)current
                    )
                != (int)current)
            {
                continue;
            }

            SignalCancellation();

            return;
        }
    }

    /// <inheritdoc />
    public void CompleteShutdown()
    {
        if (State is ThreadingLifecycleState.Created or ThreadingLifecycleState.Starting or ThreadingLifecycleState.Running)
            BeginShutdown();

        if (State == ThreadingLifecycleState.Stopping)
            SignalCancellation();
    }

    /// <summary>
    ///     Acknowledges runtime completion after the owning coordinator has verified
    ///     that all runtime participants have exited their entry points.
    /// </summary>
    public void AcknowledgeRuntimeStopped()
    {
        if (State is ThreadingLifecycleState.Created or ThreadingLifecycleState.Starting or ThreadingLifecycleState.Running)
            throw new InvalidOperationException(
                "Runtime completion cannot be acknowledged before shutdown was requested."
                );

        Interlocked.CompareExchange(
            ref _state,
            (int)ThreadingLifecycleState.Stopped,
            (int)ThreadingLifecycleState.Stopping
            );
    }

    /// <inheritdoc />
    public void Dispose()
    {
        CompleteShutdown();

        ThreadingLifecycleState current = State;
        if (current is ThreadingLifecycleState.Stopped or ThreadingLifecycleState.Stopping)
        {
            Interlocked.Exchange(ref _state, (int)ThreadingLifecycleState.Disposed);
            _cancellation.Dispose();
        }
    }

    internal void ExitRole(RoleFrame frame)
    {
        if (!ReferenceEquals(Thread.CurrentThread, frame.Thread))
            throw new InvalidOperationException(
                "A TKE role scope must be disposed on the thread that entered it."
                );

        if (!ReferenceEquals(currentFrame, frame))
            throw new InvalidOperationException(
                "TKE role scopes must be disposed in reverse entry order."
                );

        currentFrame = frame.Previous;

        lock (_roleGates[(int)frame.Role])
            _activeRoleScopes[(int)frame.Role]--;
    }

    private static bool CanEnterRole(ThreadingLifecycleState state, ThreadRole role)
        => state == ThreadingLifecycleState.Running
            || (state is ThreadingLifecycleState.Created or ThreadingLifecycleState.Starting)
            && role == ThreadRole.Platform
            || (state is ThreadingLifecycleState.Stopping or ThreadingLifecycleState.Stopped)
            && role is ThreadRole.Platform or ThreadRole.Render;

    private void SignalCancellation()
    {
        int signalState = Interlocked.CompareExchange(
            ref _cancellationSignalState,
            1,
            0
            );

        if (signalState == 0)
        {
            Volatile.Write(ref _cancellationSignalThreadId, Environment.CurrentManagedThreadId);

            try
            {
                _cancellation.Cancel();
            }

            finally
            {
                Volatile.Write(ref _cancellationSignalThreadId, 0);
                Volatile.Write(ref _cancellationSignalState, 2);
            }

            return;
        }

        if (signalState == 1 &&
            Volatile.Read(ref _cancellationSignalThreadId) == Environment.CurrentManagedThreadId)
        {
            return;
        }

        if (signalState == 1)
        {
            SpinWait spinner = new();

            while (Volatile.Read(ref _cancellationSignalState) == 1)
                spinner.SpinOnce();
        }
    }
}
