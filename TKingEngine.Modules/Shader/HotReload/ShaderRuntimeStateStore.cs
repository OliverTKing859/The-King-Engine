using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.HotReload;

/// <summary>
/// Owns active/candidate selections without mutating immutable shader domain objects.
/// </summary>
internal sealed class ShaderRuntimeStateStore : IDisposable
{
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // FIELDS
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    private readonly object _sync = new();
    private readonly Dictionary<string, ActiveArtifactState> _activeArtifacts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CandidateArtifactState> _candidates = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<ShaderProgramDomainId, ActiveProgramState> _activePrograms = new();
    private readonly Dictionary<ShaderProgramDomainId, CandidateProgramState> _programCandidates = new();
    private readonly Dictionary<ShaderProgramVariantDomainId, ActiveVariantState> _activeVariants = new();
    private readonly Dictionary<ShaderProgramVariantDomainId, CandidateVariantState> _variantCandidates = new();
    private readonly Dictionary<ShaderArtifactId, HashSet<ShaderProgramDomainId>> _programsByArtifact = new();
    private readonly Dictionary<ShaderProgramDomainId, HashSet<ShaderProgramVariantDomainId>> _variantsByProgram = new();
    private readonly Dictionary<ShaderArtifactId, HashSet<ShaderProgramVariantDomainId>> _variantsByArtifact = new();
    private bool _disposed;

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // ARTIFACT STATE
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public bool TryBeginCandidate(
        string subject,
        ShaderArtifactId artifact,
        long generation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        if (!artifact.IsValid)
            throw new ArgumentException("The artifact identity is invalid.", nameof(artifact));

        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_candidates.TryGetValue(subject, out CandidateArtifactState? existing)
                && existing.Generation > generation)
                return false;

            _candidates[subject] = new CandidateArtifactState(artifact, generation);
            return true;
        }
    }

    public bool TryActivateCandidate(string subject, long generation)
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_candidates.TryGetValue(subject, out CandidateArtifactState? candidate)
                || candidate.Generation != generation)
                return false;

            _activeArtifacts[subject] = new ActiveArtifactState(candidate.Artifact, generation);
            _candidates.Remove(subject);
            return true;
        }
    }

    public bool TryCommitGeneration(
        string subject,
        ShaderArtifactId artifact,
        long generation,
        IReadOnlyCollection<ShaderProgramDomainId> programs,
        IReadOnlyCollection<ShaderProgramVariantDomainId> variants)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentNullException.ThrowIfNull(programs);
        ArgumentNullException.ThrowIfNull(variants);
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_candidates.TryGetValue(subject, out CandidateArtifactState? artifactCandidate)
                || artifactCandidate.Generation != generation
                || artifactCandidate.Artifact != artifact)
                return false;

            if (programs.Any(id => !_programCandidates.TryGetValue(id, out CandidateProgramState? c) || c.Generation != generation)
                || variants.Any(id => !_variantCandidates.TryGetValue(id, out CandidateVariantState? c) || c.Generation != generation))
                return false;

            _activeArtifacts[subject] = new ActiveArtifactState(artifact, generation);
            _candidates.Remove(subject);
            foreach (ShaderProgramDomainId id in programs)
            {
                CandidateProgramState candidate = _programCandidates[id];
                _activePrograms[id] = new ActiveProgramState(candidate.Program, generation);
                _programCandidates.Remove(id);
            }
            foreach (ShaderProgramVariantDomainId id in variants)
            {
                CandidateVariantState candidate = _variantCandidates[id];
                _activeVariants[id] = new ActiveVariantState(candidate.Variant, generation);
                _variantCandidates.Remove(id);
            }
            return true;
        }
    }

    public void RejectCandidate(string subject, long generation)
    {
        lock (_sync)
        {
            if (_disposed)
                return;
            if (_candidates.TryGetValue(subject, out CandidateArtifactState? candidate)
                && candidate.Generation == generation)
                _candidates.Remove(subject);
        }
    }

    public bool TryGetActive(string subject, out ShaderArtifactId artifact, out long generation)
    {
        lock (_sync)
        {
            if (_activeArtifacts.TryGetValue(subject, out ActiveArtifactState? active))
            {
                artifact = active.Artifact;
                generation = active.Generation;
                return true;
            }
            artifact = default;
            generation = 0;
            return false;
        }
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // PROGRAM STATE
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    /// <summary>Registers runtime object dependencies without changing the immutable registries.</summary>
    public void RegisterProgramDependencies(ShaderProgramDomainId program, IEnumerable<ShaderArtifactId> artifacts)
    {
        ArgumentNullException.ThrowIfNull(artifacts);
        lock (_sync)
        {
            foreach (HashSet<ShaderProgramDomainId> ids in _programsByArtifact.Values)
                ids.Remove(program);
            foreach (ShaderArtifactId artifact in artifacts.Where(static a => a.IsValid))
            {
                if (!_programsByArtifact.TryGetValue(artifact, out HashSet<ShaderProgramDomainId>? ids))
                    _programsByArtifact[artifact] = ids = new();
                ids.Add(program);
            }
        }
    }

    public IReadOnlyList<ShaderProgramDomainId> FindProgramsByArtifact(ShaderArtifactId artifact)
    {
        lock (_sync)
            return _programsByArtifact.TryGetValue(artifact, out HashSet<ShaderProgramDomainId>? ids)
                ? ids.ToArray() : Array.Empty<ShaderProgramDomainId>();
    }

    public bool TryBeginProgramCandidate(ShaderProgramDomainId id, IComposedShaderProgram program, long generation)
    {
        ArgumentNullException.ThrowIfNull(program);
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_programCandidates.TryGetValue(id, out CandidateProgramState? old) && old.Generation > generation)
                return false;
            _programCandidates[id] = new CandidateProgramState(program, generation);
            return true;
        }
    }

    public bool TryActivateProgramCandidate(ShaderProgramDomainId id, long generation)
    {
        lock (_sync)
        {
            if (!_programCandidates.TryGetValue(id, out CandidateProgramState? candidate) || candidate.Generation != generation)
                return false;
            _activePrograms[id] = new ActiveProgramState(candidate.Program, generation);
            _programCandidates.Remove(id);
            return true;
        }
    }

    public bool TryGetActiveProgram(ShaderProgramDomainId id, out IComposedShaderProgram program, out long generation)
    {
        lock (_sync)
        {
            if (_activePrograms.TryGetValue(id, out ActiveProgramState? state))
            { program = state.Program; generation = state.Generation; return true; }
            program = null!; generation = 0; return false;
        }
    }

    public bool TryGetCandidateProgram(ShaderProgramDomainId id, long generation, out IComposedShaderProgram program)
    {
        lock (_sync)
        {
            if (_programCandidates.TryGetValue(id, out CandidateProgramState? state) && state.Generation == generation)
            { program = state.Program; return true; }
            program = null!;
            return false;
        }
    }

    public void RejectProgramCandidate(ShaderProgramDomainId id, long generation)
    {
        lock (_sync)
            if (_programCandidates.TryGetValue(id, out CandidateProgramState? candidate) && candidate.Generation == generation)
                _programCandidates.Remove(id);
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // VARIANT STATE
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public void RegisterVariantDependencies(ShaderProgramVariantDomainId variant, ShaderProgramDomainId program, IEnumerable<ShaderArtifactId> artifacts)
    {
        ArgumentNullException.ThrowIfNull(artifacts);
        lock (_sync)
        {
            foreach (HashSet<ShaderProgramVariantDomainId> ids in _variantsByProgram.Values)
                ids.Remove(variant);
            foreach (HashSet<ShaderProgramVariantDomainId> ids in _variantsByArtifact.Values)
                ids.Remove(variant);
            if (!_variantsByProgram.TryGetValue(program, out HashSet<ShaderProgramVariantDomainId>? programs))
                _variantsByProgram[program] = programs = new();
            programs.Add(variant);
            foreach (ShaderArtifactId artifact in artifacts.Where(static a => a.IsValid))
            {
                if (!_variantsByArtifact.TryGetValue(artifact, out HashSet<ShaderProgramVariantDomainId>? ids))
                    _variantsByArtifact[artifact] = ids = new();
                ids.Add(variant);
            }
        }
    }

    public IReadOnlyList<ShaderProgramVariantDomainId> FindVariantsByArtifact(ShaderArtifactId artifact)
    {
        lock (_sync)
            return _variantsByArtifact.TryGetValue(artifact, out HashSet<ShaderProgramVariantDomainId>? ids)
                ? ids.ToArray() : Array.Empty<ShaderProgramVariantDomainId>();
    }

    public IReadOnlyList<ShaderProgramVariantDomainId> FindVariantsByProgram(ShaderProgramDomainId program)
    {
        lock (_sync)
            return _variantsByProgram.TryGetValue(program, out HashSet<ShaderProgramVariantDomainId>? ids)
                ? ids.ToArray() : Array.Empty<ShaderProgramVariantDomainId>();
    }

    public bool TryBeginVariantCandidate(ShaderProgramVariantDomainId id, ShaderProgramVariant variant, long generation)
    {
        ArgumentNullException.ThrowIfNull(variant);
        lock (_sync)
        {
            if (_variantCandidates.TryGetValue(id, out CandidateVariantState? old) && old.Generation > generation)
                return false;
            _variantCandidates[id] = new CandidateVariantState(variant, generation);
            return true;
        }
    }

    public bool TryActivateVariantCandidate(ShaderProgramVariantDomainId id, long generation)
    {
        lock (_sync)
        {
            if (!_variantCandidates.TryGetValue(id, out CandidateVariantState? candidate) || candidate.Generation != generation)
                return false;
            _activeVariants[id] = new ActiveVariantState(candidate.Variant, generation);
            _variantCandidates.Remove(id);
            return true;
        }
    }

    public bool TryGetActiveVariant(ShaderProgramVariantDomainId id, out ShaderProgramVariant variant, out long generation)
    {
        lock (_sync)
        {
            if (_activeVariants.TryGetValue(id, out ActiveVariantState? state))
            { variant = state.Variant; generation = state.Generation; return true; }
            variant = null!; generation = 0; return false;
        }
    }

    public void RejectVariantCandidate(ShaderProgramVariantDomainId id, long generation)
    {
        lock (_sync)
            if (_variantCandidates.TryGetValue(id, out CandidateVariantState? candidate) && candidate.Generation == generation)
                _variantCandidates.Remove(id);
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // RESOURCE LIFECYCLE
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public void Dispose()
    {
        lock (_sync)
        {
            _disposed = true;
            _candidates.Clear();
            _activeArtifacts.Clear();
            _activePrograms.Clear(); _programCandidates.Clear();
            _activeVariants.Clear(); _variantCandidates.Clear();
            _programsByArtifact.Clear(); _variantsByProgram.Clear(); _variantsByArtifact.Clear();
        }
    }

    private sealed record ActiveArtifactState(ShaderArtifactId Artifact, long Generation);
    private sealed record CandidateArtifactState(ShaderArtifactId Artifact, long Generation);
    private sealed record ActiveProgramState(IComposedShaderProgram Program, long Generation);
    private sealed record CandidateProgramState(IComposedShaderProgram Program, long Generation);
    private sealed record ActiveVariantState(ShaderProgramVariant Variant, long Generation);
    private sealed record CandidateVariantState(ShaderProgramVariant Variant, long Generation);
}
