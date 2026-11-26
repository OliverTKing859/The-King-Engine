using TKingEngine.API.Module.Texture;

namespace TKingEngine.Graphics.Resources
{
    internal sealed record class GraphicsSamplerDescriptor
    {
        public GraphicsSamplerDescriptor(TextureFilter filter, float maxAnisotropy = 1f)
        {
            if (!Enum.IsDefined(filter))
                throw new ArgumentOutOfRangeException(nameof(filter), "Unknown texture filter value.");

            if (!float.IsFinite(maxAnisotropy) || maxAnisotropy < 1f)
                throw new ArgumentOutOfRangeException(
                    nameof(maxAnisotropy),
                    "Maximum anisotropy must be finite and at least 1.0.");

            Filter = filter;
            MaxAnisotropy = maxAnisotropy;
        }

        public TextureFilter Filter { get; }

        /// <summary>
        ///     Requested maximum anisotropy.  A value of 1 disables anisotropic filtering.
        /// </summary>
        public float MaxAnisotropy { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public static GraphicsSamplerDescriptor Linear { get; } = new(TextureFilter.Linear);
    }
}
