using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Modules.Texture.Domain;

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
        private readonly Dictionary<TextureData, TextureGpuResource> resources = new();
        private readonly Dictionary<string, GraphicsResourceSet> resourceSets = new(StringComparer.Ordinal);

        private Func<GraphicsDevice?>? deviceAccessor;
        private GraphicsDevice?        graphicsDevice;
        private IEngineThreadingContext? threading;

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

        public void BindThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this.threading is not null)
                throw new InvalidOperationException("Texture threading context is already bound.");

            this.threading = threading;
        }

        public void RequireGameThread()
            => threading?.RequireRole(ThreadRole.Game);

        public void Initialize()
        {
            threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(isDisposed, this);

            graphicsDevice ??= deviceAccessor?.Invoke();

            if (graphicsDevice is not null)
            {
                foreach (TextureData texture in textures.Values)
                    CreateGpuResource(texture, texture.Filter);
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
            threading?.RequireRole(ThreadRole.Game);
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
            threading?.RequireRole(ThreadRole.Game);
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

            return texture;
        }

        public TextureRenderData CaptureRenderData(ITexture texture)
        {
            threading?.RequireRole(ThreadRole.Game);
            ArgumentNullException.ThrowIfNull(texture);

            if (!textures.TryGetValue(texture.Name, out TextureData? data))
                throw new InvalidOperationException($"Texture '{texture.Name}' is not registered with this manager.");

            return new TextureRenderData(data, data.Filter);
        }

        private void CreateGpuResource(TextureData texture, TextureFilter filter)
        {
            if (graphicsDevice is null || resources.ContainsKey(texture))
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
            GraphicsSampler sampler = graphicsDevice.CreateSampler(new GraphicsSamplerDescriptor(filter));

            resources.Add(texture, new TextureGpuResource(image, view, sampler, filter));
        }

        public TextureData? Get(string name)
        {
            threading?.RequireRole(ThreadRole.Game);
            return textures.TryGetValue(name, out TextureData? texture) ? texture : null;
        }

        public void SetFilter(string name, TextureFilter filter)
        {
            threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (!textures.TryGetValue(name, out TextureData? texture))
                throw new KeyNotFoundException($"Texture '{name}' is not registered.");

            if (texture.Filter == filter)
                return;

            texture.Filter = filter;
        }

        public GraphicsResourceSet? CreateResourceSet(
            IReadOnlyDictionary<string, TextureRenderData> textureReferences)
        {
            threading?.RequireRole(ThreadRole.Render);
            ArgumentNullException.ThrowIfNull(textureReferences);

            if (textureReferences.Count == 0)
                return null;

            GraphicsDevice device = graphicsDevice
                ?? throw new InvalidOperationException("The texture graphics device is not initialized.");
            Dictionary<string, GraphicsTextureResource> resourcesBySlot = new(StringComparer.Ordinal);

            foreach ((string slot, TextureRenderData textureSnapshot) in textureReferences)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(slot);
                ArgumentNullException.ThrowIfNull(textureSnapshot);

                TextureData texture = textureSnapshot.Texture;
                if (!resources.TryGetValue(texture, out TextureGpuResource? resource))
                {
                    CreateGpuResource(texture, textureSnapshot.Filter);
                    resource = resources[texture];
                }
                else if (resource.Filter != textureSnapshot.Filter)
                {
                    device.WaitIdle();
                    resource.ReplaceSampler(
                        device.CreateSampler(new GraphicsSamplerDescriptor(textureSnapshot.Filter)),
                        textureSnapshot.Filter);
                    resourceSets.Clear();
                }

                resourcesBySlot.Add(slot, resource.AsGraphicsResource());
            }

            string identity = string.Join(
                "|",
                resourcesBySlot
                    .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .Select(pair => $"{pair.Key}:{textureReferences[pair.Key].Texture.Name}:{textureReferences[pair.Key].Filter}"));

            if (resourceSets.TryGetValue(identity, out GraphicsResourceSet? existingSet))
                return existingSet;

            GraphicsResourceSet resourceSet = new(device, resourcesBySlot);
            resourceSets.Add(identity, resourceSet);
            return resourceSet;
        }

        public bool Remove(string name)
        {
            threading?.RequireRole(ThreadRole.Game);
            if (!textures.Remove(name))
                return false;

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (isDisposed)
                return;

            threading?.RequireRole(ThreadRole.Render);

            graphicsDevice?.WaitIdle();

            foreach (TextureGpuResource resource in resources.Values)
                resource.Dispose();

            resources.Clear();
            resourceSets.Clear();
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
