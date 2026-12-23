namespace TKingEngine.Modules.Shader.HotReload;

/// <summary>Monotonically increasing reload state owned by the Shader Module.</summary>
internal sealed class ShaderReloadGenerationStore : IDisposable
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly object                           _sync = new();
    private readonly Dictionary<string, SubjectState> _subjects = new(StringComparer.OrdinalIgnoreCase);

    // ════════════════════════════════════════════════════════════════════════════════
    // GENERATION TRACKING
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderReloadLease Begin(string subject)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        lock (_sync)
        {
            if (!_subjects.TryGetValue(subject, out SubjectState? state))
            {
                state = new SubjectState();
                _subjects.Add(subject, state);
            }

            state.Cancellation?.Cancel();
            state.Cancellation?.Dispose();
            state.Cancellation = new CancellationTokenSource();
            state.Value++;

            return new ShaderReloadLease(
                subject,
                state.Value,
                state.Cancellation.Token,
                this
            );
        }
    }

    public bool IsCurrent(string subject, long generation)
    {
        lock (_sync)
            return _subjects.TryGetValue(subject, out SubjectState? state)
                && state.Value == generation;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOURCE LIFECYCLE
    // ════════════════════════════════════════════════════════════════════════════════
    public void Dispose()
    {
        lock (_sync)
        {
            foreach (SubjectState state in _subjects.Values)
            {
                state.Cancellation?.Cancel();
                state.Cancellation?.Dispose();
                state.Cancellation = null;
            }
            _subjects.Clear();
        }
    }

    private sealed class SubjectState
    {
        public long                     Value;
        public CancellationTokenSource? Cancellation;
    }
}

internal sealed class ShaderReloadLease : IDisposable
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly ShaderReloadGenerationStore _owner;
    private          int                         _disposed;

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public string Subject { get; }
    public long Generation { get; }
    public CancellationToken CancellationToken { get; }
    public bool IsCurrent => _owner.IsCurrent(Subject, Generation);

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    internal ShaderReloadLease(
        string                      subject,
        long                        generation,
        CancellationToken           cancellationToken,
        ShaderReloadGenerationStore owner
        )
    {
        Subject           = subject;
        Generation        = generation;
        CancellationToken = cancellationToken;
        _owner            = owner;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOURCE LIFECYCLE
    // ════════════════════════════════════════════════════════════════════════════════
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            // ═══ Cancellation ownership remains with the generation store. The lease
            // ═══ only represents one request and must not cancel a newer request.
        }
    }
}
