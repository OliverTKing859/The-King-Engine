using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;

using TKingEngine.Graphics.Binding;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

using TextureData = TKingEngine.Modules.Texture.Domain.Texture;

namespace TKingEngine.Modules.Texture.Manager
{
    /// <summary>
    /// Manages logical textures and their graphics resources.
    /// </summary>
    internal sealed class TextureManager : ITextureManager, IInitializable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly        ILogger     logger;
        private static readonly LogCategory LogCategory = LogCategory.Render;
        private static readonly string      LogContext  = nameof(TextureManager);

        private readonly Dictionary<string, TextureData>        textures  = new(StringComparer.Ordinal);
        private readonly Dictionary<string, TextureGpuResource> resources = new(StringComparer.Ordinal);

        private Func<GraphicsDevice?>? deviceAccessor;
        private GraphicsDevice?        graphicsDevice;

        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public TextureManager(ILogger logger)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TEXTURE REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void AttachDeviceAccessor(Func<GraphicsDevice?> deviceAccessor)
        {
            ArgumentNullException.ThrowIfNull(deviceAccessor);

            if (this.deviceAccessor is not null)
                throw new InvalidOperationException("A texture device accessor is already attached.");

            this.deviceAccessor = deviceAccessor;
        }

        public void Initialize()
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            graphicsDevice ??= deviceAccessor?.Invoke();

            if (graphicsDevice is not null)
            {
                foreach (TextureData texture in textures.Values)
                    CreateGpuResource(texture);
            }
        }

        public TextureData Create(
            string               name,
            uint                 width,
            uint                 height,
            TextureFormat        format,
            uint                 mipLevels,
            ReadOnlyMemory<byte> data
            )
        {
            TextureData texture = CreateLogical(
                name,
                width,
                height,
                format,
                mipLevels,
                data
            );

            logger.Info(
                LogCategory,
                LogContext,
                $"Texture '{name}' created."
            );

            return texture;
        }

        public TextureData CreateLogical(
            string               name,
            uint                 width,
            uint                 height,
            TextureFormat        format,
            uint                 mipLevels,
            ReadOnlyMemory<byte> data
            )
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Texture name cannot be null or whitespace.", nameof(name));

            if (textures.TryGetValue(name, out TextureData? existing))
                return existing;

            TextureData texture = new(
                name,
                width,
                height,
                format,
                mipLevels,
                data
            );

            textures.Add(name, texture);

            if (graphicsDevice is not null)
                CreateGpuResource(texture);

            return texture;
        }

        private void CreateGpuResource(TextureData texture)
        {
            if (graphicsDevice is null || resources.ContainsKey(texture.Name))
                return;

            GraphicsImage image = graphicsDevice.CreateImage(
                new GraphicsImageDescriptor(
                    texture.Width,
                    texture.Height,
                    ToGraphicsFormat(texture.Format),
                    texture.MipLevels),
                texture.Data.Span
            );

            GraphicsImageView view  = graphicsDevice.CreateImageView(new GraphicsImageViewDescriptor(image));
            GraphicsSampler sampler = graphicsDevice.CreateSampler(new GraphicsSamplerDescriptor(texture.Filter));

            resources.Add(texture.Name, new TextureGpuResource(image, view, sampler));
        }

        public TextureData? Get(string name)
            => textures.TryGetValue(name, out TextureData? texture) ? texture : null;

        public void SetFilter(string name, TextureFilter filter)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (!textures.TryGetValue(name, out TextureData? texture))
                throw new KeyNotFoundException($"Texture '{name}' is not registered.");

            if (texture.Filter == filter)
                return;

            texture.Filter = filter;

            if (!resources.TryGetValue(name, out TextureGpuResource? resource) || graphicsDevice is null)
                return;

            graphicsDevice.WaitIdle();

            resource.ReplaceSampler(graphicsDevice.CreateSampler(new GraphicsSamplerDescriptor(filter)));
        }

        public GraphicsResourceSet? CreateResourceSet(IReadOnlyDictionary<string, ITexture> textureReferences)
        {
            ArgumentNullException.ThrowIfNull(textureReferences);

            if (textureReferences.Count == 0)
                return null;

            Dictionary<string, GraphicsTextureResource> resourcesBySlot = new(StringComparer.Ordinal);

            foreach ((string slot, ITexture texture) in textureReferences)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(slot);
                ArgumentNullException.ThrowIfNull(texture);

                if (!resources.TryGetValue(texture.Name, out TextureGpuResource? resource))
                    throw new InvalidOperationException($"Texture '{texture.Name}' has no initialized graphics resource.");

                resourcesBySlot.Add(slot, resource.AsGraphicsResource());
            }

            GraphicsDevice device = graphicsDevice
                ?? throw new InvalidOperationException("The texture graphics device is not initialized.");

            return new GraphicsResourceSet(device, resourcesBySlot);
        }

        public bool Remove(string name)
        {
            if (!textures.Remove(name))
                return false;

            if (resources.Remove(name, out TextureGpuResource? resource))
                resource.Dispose();

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (isDisposed)
                return;

            graphicsDevice?.WaitIdle();

            foreach (TextureGpuResource resource in resources.Values)
                resource.Dispose();

            resources.Clear();
            textures.Clear();

            graphicsDevice = null;
            deviceAccessor = null;

            isDisposed     = true;

            logger.Info(
                LogCategory,
                LogContext,
                "Texture manager disposed."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private static GraphicsImageFormat ToGraphicsFormat(TextureFormat format)
            => format switch
            {
                TextureFormat.Rgba8Unorm => GraphicsImageFormat.Rgba8Unorm,
                _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported texture format.")
            };
    }
}
