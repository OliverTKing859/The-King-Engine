using TKingEngine.Internal.Shader.Source.Processing;

namespace TKingEngine.Modules.Shader.Source;

internal sealed class ShaderSourceProcessorRegistry : IShaderSourceProcessorRegistry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly IReadOnlyDictionary<string, IShaderSourceProcessor> _processors;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderSourceProcessorRegistry(IEnumerable<IShaderSourceProcessor> processors)
    {
        ArgumentNullException.ThrowIfNull(processors);
        _processors = processors.ToDictionary(
            processor => processor.Language,
            StringComparer.OrdinalIgnoreCase
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PROCESSOR RESOLUTION
    // ════════════════════════════════════════════════════════════════════════════════
    public IShaderSourceProcessor Resolve(string language)
        => _processors.TryGetValue(language, out IShaderSourceProcessor? processor)
            ? processor
            : throw new NotSupportedException(
                $"No shader source processor is registered for language '{language}'."
                );
}
