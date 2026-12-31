using System.Collections.Concurrent;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;

using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Texture.Data;

using TKingEngine.Modules.Texture.Contracts;

using TKingEngine.Neutral.Graphics.Binding.Resource;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Sampler;

using TextureData = TKingEngine.Internal.Texture.Data.Texture;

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
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Render;
        private static readonly string      LogContext  = nameof(TextureManager);

        private readonly Dictionary<string, TextureData>                                                        _textures  = new(StringComparer.Ordinal);
        private readonly Dictionary<TextureData, TextureGpuResource>                                            _resources = new();
        private readonly Dictionary<GraphicsSamplerDescriptor, GraphicsSampler>                                 _samplers = new();
        private readonly ConcurrentQueue<(TextureSamplerSettings[] Profiles, TextureSamplerPreparation Ticket)> _pendingSamplerPreparations = new();
        private readonly Dictionary<IReadOnlyDictionary<string, TextureRenderData>, GraphicsResourceSet>        _resourceSets =
            new(ReferenceEqualityComparer.Instance);

        private Func<GraphicsDevice?>?   _deviceAccessor;
        private GraphicsDevice?          _graphicsDevice;
        private IEngineThreadingContext? _threading;

        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public bool RequiresRenderDisposal => _graphicsDevice is not null || _resources.Count > 0;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public TextureManager(ILogger logger)
        {
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TEXTURE REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void AttachDeviceAccessor(Func<GraphicsDevice?> deviceAccessor)
        {
            ArgumentNullException.ThrowIfNull(deviceAccessor);

            if (this._deviceAccessor is not null)
                throw new InvalidOperationException(
                    "A texture device accessor is already attached."
                    );

            this._deviceAccessor = deviceAccessor;
        }

        public void BindThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this._threading is not null)
                throw new InvalidOperationException(
                    "Texture threading context is already bound."
                    );

            this._threading = threading;
        }

        public void RequireGameThread()
            => _threading?.RequireRole(ThreadRole.Game);

        public void Initialize()
        {
            _threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            _graphicsDevice ??= _deviceAccessor?.Invoke();

            if (_graphicsDevice is not null)
            {
                ProcessPendingSamplerPreparations(_graphicsDevice);
                foreach (TextureData texture in _textures.Values)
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
            _threading?.RequireRole(ThreadRole.Game);
            TextureData texture = CreateLogical(
                name,
                width,
                height,
                format,
                mipLevels,
                data
                );

            _logger.Info(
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
            _threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "Texture name cannot be null or whitespace.",
                    nameof(name)
                    );

            if (_textures.TryGetValue(name, out TextureData? existing))
                return existing;

            TextureData texture = new(
                name,
                width,
                height,
                format,
                mipLevels,
                data
                );

            _textures.Add(name, texture);

            return texture;
        }

        public TextureRenderData CaptureRenderData(ITexture texture)
        {
            _threading?.RequireRole(ThreadRole.Game);
            ArgumentNullException.ThrowIfNull(texture);

            if (!_textures.TryGetValue(texture.Name, out TextureData? data))
                throw new InvalidOperationException(
                    $"Texture '{texture.Name}' is not registered with this manager."
                    );

            return new TextureRenderData(data, TextureSamplerSettings.FromLegacyFilter(data.Filter));
        }

        public TextureData? Get(string name)
        {
            _threading?.RequireRole(ThreadRole.Game);

            return _textures.TryGetValue(name, out TextureData? texture) ? texture : null;
        }

        public void SetFilter(string name, TextureFilter filter)
        {
            _threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (!_textures.TryGetValue(name, out TextureData? texture))
                throw new KeyNotFoundException(
                    $"Texture '{name}' is not registered."
                    );

            if (texture.Filter == filter)
                return;

            texture.Filter = filter;
        }

        public TextureSamplerCapabilities GetSamplerCapabilities()
        {
            GraphicsDevice device = _graphicsDevice
                ?? throw new InvalidOperationException(
                    "Texture sampler capabilities are unavailable before graphics initialization."
                    );

            return new TextureSamplerCapabilities(
                device.Capabilities.Features.SamplerAnisotropy,
                device.Capabilities.Limits.MaxSamplerAnisotropy
                );
        }

        public ITextureSamplerPreparationState PrepareSamplers(IReadOnlyCollection<TextureSamplerSettings> profiles)
        {
            _threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ArgumentNullException.ThrowIfNull(profiles);

            TextureSamplerSettings[] snapshot = profiles.ToArray();
            if (snapshot.Any(static profile => profile is null))
                throw new ArgumentException(
                    "Sampler profiles cannot contain null values.",
                    nameof(profiles)
                    );

            TextureSamplerPreparation ticket = new();
            if (snapshot.Length == 0)
            {
                ticket.Complete();

                return ticket;
            }

            _pendingSamplerPreparations.Enqueue((snapshot, ticket));

            return ticket;
        }

        public GraphicsResourceSet? CreateResourceSet(
            IReadOnlyDictionary<string, TextureRenderData> textureReferences
            )
        {
            _threading?.RequireRole(ThreadRole.Render);
            ArgumentNullException.ThrowIfNull(textureReferences);

            if (textureReferences.Count == 0)
                return null;

            GraphicsDevice device = _graphicsDevice
                ?? throw new InvalidOperationException(
                    "The texture graphics device is not initialized."
                    );

            ProcessPendingSamplerPreparations(device);

            if (_resourceSets.TryGetValue(textureReferences, out GraphicsResourceSet? existingSet))
                return existingSet;

            Dictionary<string, GraphicsTextureResource> resourcesBySlot = new(StringComparer.Ordinal);

            foreach ((string slot, TextureRenderData textureSnapshot) in textureReferences)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(slot);
                ArgumentNullException.ThrowIfNull(textureSnapshot);

                TextureData texture = textureSnapshot.Texture;
                if (!_resources.TryGetValue(texture, out TextureGpuResource? resource))
                {
                    CreateGpuResource(texture);
                    resource = _resources[texture];
                }

                resourcesBySlot.Add(slot, resource.AsGraphicsResource(
                    GetOrCreateSampler(device, textureSnapshot.Settings)
                    )
                );
            }

            GraphicsResourceSet resourceSet = new(resourcesBySlot);
            _resourceSets.Add(textureReferences, resourceSet);

            return resourceSet;
        }

        public bool Remove(string name)
        {
            _threading?.RequireRole(ThreadRole.Game);
            if (!_textures.Remove(name))
                return false;

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (_isDisposed)
                return;

            if (RequiresRenderDisposal)
                _threading?.RequireRole(ThreadRole.Render);

            _graphicsDevice?.WaitIdle();

            while (_pendingSamplerPreparations.TryDequeue(out var pending))
                pending.Ticket.Fail("Texture manager was disposed before sampler preparation completed.");

            foreach (GraphicsSampler sampler in _samplers.Values)
                sampler.Dispose();
            _samplers.Clear();

            foreach (TextureGpuResource resource in _resources.Values)
                resource.Dispose();

            _resources.Clear();
            _resourceSets.Clear();
            _textures.Clear();

            _graphicsDevice = null;
            _deviceAccessor = null;

            _isDisposed     = true;

            _logger.Info(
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
                _ => throw new ArgumentOutOfRangeException(
                    nameof(format),
                    format,
                    "Unsupported texture format."
                    )
            };

        private GraphicsSampler GetOrCreateSampler(
            GraphicsDevice         device,
            TextureSamplerSettings settings
            )
        {
            GraphicsSamplerDescriptor descriptor = CreateSamplerDescriptor(settings, device);
            if (_samplers.TryGetValue(descriptor, out GraphicsSampler? existing))
                return existing;

            GraphicsSampler created = device.CreateSampler(descriptor);
            _samplers.Add(descriptor, created);
            _resourceSets.Clear();

            return created;
        }

        private void ProcessPendingSamplerPreparations(GraphicsDevice device)
        {
            while (_pendingSamplerPreparations.TryDequeue(out var request))
            {
                Dictionary<GraphicsSamplerDescriptor, GraphicsSampler> staged = new();
                try
                {
                    foreach (TextureSamplerSettings settings in request.Profiles)
                    {
                        GraphicsSamplerDescriptor descriptor = CreateSamplerDescriptor(settings, device);
                        if (_samplers.ContainsKey(descriptor) || staged.ContainsKey(descriptor))
                            continue;

                        staged.Add(descriptor, device.CreateSampler(descriptor));
                    }

                    foreach ((GraphicsSamplerDescriptor descriptor, GraphicsSampler sampler) in staged)
                        _samplers.Add(descriptor, sampler);
                    if (staged.Count > 0)
                        _resourceSets.Clear();
                    request.Ticket.Complete();
                }

                catch (Exception exception)
                {
                    foreach (GraphicsSampler sampler in staged.Values)
                        sampler.Dispose();
                    request.Ticket.Fail(exception.Message);
                }
            }
        }

        private static GraphicsSamplerDescriptor CreateSamplerDescriptor(
            TextureSamplerSettings settings,
            GraphicsDevice         device
            )
        {
            int maxMipLevel = settings.MaxMipLevel;
            float effectiveAnisotropy = ResolveAnisotropy(settings.Anisotropy, device);
            TextureSamplerSettings effectiveSettings = new(
                settings.MagnificationFilter,
                settings.MinificationFilter,
                settings.MipmapFilter,
                maxMipLevel,
                effectiveAnisotropy,
                settings.AddressU,
                settings.AddressV,
                settings.AddressW
                );

            return new GraphicsSamplerDescriptor(
                effectiveSettings,
                maxMipLevel,
                Math.Max(1f, effectiveAnisotropy)
                );
        }

        private static float ResolveAnisotropy(float requested, GraphicsDevice device)
        {
            if (requested <= 1f || !device.Capabilities.Features.SamplerAnisotropy)
                return 0f;

            return Math.Min(requested, device.Capabilities.Limits.MaxSamplerAnisotropy);
        }

        private void CreateGpuResource(TextureData texture)
        {
            if (_graphicsDevice is null || _resources.ContainsKey(texture))
                return;

            GraphicsImage image = _graphicsDevice.CreateImage(
                new GraphicsImageDescriptor(
                    texture.Width,
                    texture.Height,
                    ToGraphicsFormat(texture.Format),
                    texture.MipLevels
                    ),
                texture.Data.Span
                );

            GraphicsImageView view  = _graphicsDevice.CreateImageView(image, new GraphicsImageViewDescriptor());
            _resources.Add(texture, new TextureGpuResource(image, view));
        }
    }
}
