namespace TKingEngine.API.Module.Shader;

public sealed class ShaderDiagnostics
{
    public static ShaderDiagnostics Empty { get; } = new(Array.Empty<ShaderDiagnostic>());

    public ShaderDiagnostics(IEnumerable<ShaderDiagnostic> values)
        => Values = values.ToArray();

    public IReadOnlyList<ShaderDiagnostic> Values { get; }
    public bool HasErrors => Values.Any(static value => value.Severity == ShaderDiagnosticSeverity.Error);
}
