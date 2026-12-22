using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Program;

internal interface IShaderProgramRegistry
{
    void Publish(IShaderProgram program);
    bool TryGet(ShaderProgramId id, out IShaderProgram program);
    void Clear();
}

internal sealed class ShaderProgramRegistry : IShaderProgramRegistry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly Dictionary<ShaderProgramId, IShaderProgram> _programs = new();
    private readonly object _lock = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // PROGRAM REGISTRY
    // ════════════════════════════════════════════════════════════════════════════════
    public void Publish(IShaderProgram program)
    {
        ArgumentNullException.ThrowIfNull(program);
        if (program.State != ShaderProgramState.Valid)
            throw new InvalidOperationException("Only valid shader programs can be published.");

        lock (_lock)
        {
            if (_programs.TryGetValue(program.Id, out IShaderProgram? existing))
            {
                if (!string.Equals(
                    existing.CompositionFingerprint,
                    program.CompositionFingerprint,
                    StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"Program identity '{program.Id}' is already registered with another composition."
                    );
                }

                return;
            }

            _programs.Add(program.Id, program);
        }
    }

    public bool TryGet(ShaderProgramId id, out IShaderProgram program)
    {
        lock (_lock)
            return _programs.TryGetValue(id, out program!);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOURCE LIFECYCLE
    // ════════════════════════════════════════════════════════════════════════════════
    public void Clear()
    {
        lock (_lock)
            _programs.Clear();
    }
}
