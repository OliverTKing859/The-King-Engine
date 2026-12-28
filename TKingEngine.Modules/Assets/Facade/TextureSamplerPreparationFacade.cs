using TKingEngine.API.Module.Texture;

using TKingEngine.Modules.Texture.Contracts;

namespace TKingEngine.Modules.Assets.Facade
{
    /// <summary>
    ///     Adapts the texture sampler preparation state to the public preparation contract.
    /// </summary>
    internal sealed class TextureSamplerPreparationFacade : ITextureSamplerPreparation
    {
        private readonly ITextureSamplerPreparationState _state;

        public bool IsCompleted => _state.IsCompleted;
        public bool Succeeded => _state.Succeeded;
        public string? Error => _state.Error;

        public TextureSamplerPreparationFacade(ITextureSamplerPreparationState state)
            => _state = state ?? throw new ArgumentNullException(nameof(state));
    }
}