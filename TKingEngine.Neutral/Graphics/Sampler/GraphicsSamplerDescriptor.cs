using TKingEngine.API.Module.Texture;

namespace TKingEngine.Neutral.Graphics.Sampler
{
    public sealed record class GraphicsSamplerDescriptor
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public int   MaxMipLevel   { get; }

        /// <summary>
        ///     Requested maximum anisotropy.  A value of 1 disables anisotropic filtering.
        /// </summary>
        public float MaxAnisotropy { get; }

        public TextureFilter          Filter => Settings.MinificationFilter;

        public        TextureSamplerSettings    Settings { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // SAMPLER DESCRIPTOR 1
        // ════════════════════════════════════════════════════════════════════════════════
        public static GraphicsSamplerDescriptor Linear   { get; } = new(TextureSamplerSettings.Linear, int.MaxValue, 1f);

        // ════════════════════════════════════════════════════════════════════════════════
        // SAMPLER DESCRIPTOR 2
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsSamplerDescriptor(TextureFilter filter, float maxAnisotropy = 1f)
            : this(TextureSamplerSettings.FromLegacyFilter(filter), int.MaxValue, maxAnisotropy)
        {
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SAMPLER DESCRIPTOR 3
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsSamplerDescriptor(
            TextureSamplerSettings settings,
            int                    maxMipLevel,
            float                  maxAnisotropy
            )
        {
            ArgumentNullException.ThrowIfNull(settings);

            if (maxMipLevel < 0)
                throw new ArgumentOutOfRangeException(nameof(maxMipLevel)
                );

            if (!float.IsFinite(maxAnisotropy) || maxAnisotropy < 1f)
                throw new ArgumentOutOfRangeException(
                    nameof(maxAnisotropy),
                    "Maximum anisotropy must be finite and at least 1.0."
                    );

            Settings      = settings;
            MaxMipLevel   = maxMipLevel;
            MaxAnisotropy = maxAnisotropy;
        }
    }
}
