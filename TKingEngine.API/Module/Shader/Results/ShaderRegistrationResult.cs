namespace TKingEngine.API.Module.Shader;

public sealed class ShaderRegistrationResult<T> where T : class
{

    public bool Succeeded { get; }
    public T? Resource { get; }
    public ShaderDiagnostics Diagnostics { get; }
    private ShaderRegistrationResult(
        bool                          succeeded,
        T?                            resource,
        IEnumerable<ShaderDiagnostic> diagnostics
        )
    {
        Succeeded   = succeeded;
        Resource    = resource;
        Diagnostics = new ShaderDiagnostics(diagnostics);
    }

    public static ShaderRegistrationResult<T> Success(T resource)
        => new(true, resource, Array.Empty<ShaderDiagnostic>());

    public static ShaderRegistrationResult<T> Failure(IEnumerable<ShaderDiagnostic> diagnostics)
        => new(false, null, diagnostics);
}
