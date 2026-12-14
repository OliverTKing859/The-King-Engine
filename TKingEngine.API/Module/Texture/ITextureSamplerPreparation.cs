namespace TKingEngine.API.Module.Texture;

/// <summary>Observable completion state for render-thread sampler preparation.</summary>
public interface ITextureSamplerPreparation
{
    /// <summary>True after all requested samplers were created or an error was reported.</summary>
    bool IsCompleted { get; }

    /// <summary>True only when every requested sampler was successfully prepared.</summary>
    bool Succeeded { get; }

    /// <summary>Failure information when preparation did not succeed.</summary>
    string? Error { get; }
}
