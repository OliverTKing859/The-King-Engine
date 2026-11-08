using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.Transfer;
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
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Render;
        private static readonly string      LogContext  = nameof(TextureManager);

        private readonly Dictionary<string, TextureData>        _textures  = new(StringComparer.Ordinal);
        private readonly Dictionary<TextureData, TextureGpuResource> _resources = new();
        private readonly Dictionary<string, GraphicsResourceSet> _resourceSets = new(StringComparer.Ordinal);
        private readonly Queue<(GraphicsSampler Sampler, GraphicsTransferFence Fence)> _pendingSamplerDisposals = new();

        private Func<GraphicsDevice?>? _deviceAccessor;
        private GraphicsDevice?        _graphicsDevice;
        private IEngineThreadingContext? _threading;

        private bool _isDisposed;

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
                throw new InvalidOperationException("A texture device accessor is already attached.");

            this._deviceAccessor = deviceAccessor;
        }

        public void BindThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this._threading is not null)
                throw new InvalidOperationException("Texture threading context is already bound.");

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
                foreach (TextureData texture in _textures.Values)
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
                throw new ArgumentException("Texture name cannot be null or whitespace.", nameof(name));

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
                throw new InvalidOperationException($"Texture '{texture.Name}' is not registered with this manager.");

            return new TextureRenderData(data, data.Filter);
        }

        private void CreateGpuResource(TextureData texture, TextureFilter filter)
        {
            if (_graphicsDevice is null || _resources.ContainsKey(texture))
                return;

            GraphicsImage image = _graphicsDevice.CreateImage(
                new GraphicsImageDescriptor(
                    texture.Width,
                    texture.Height,
                    ToGraphicsFormat(texture.Format),
                    texture.MipLevels),
                texture.Data.Span
            );

            GraphicsImageView view  = _graphicsDevice.CreateImageView(new GraphicsImageViewDescriptor(image));
            GraphicsSampler sampler = _graphicsDevice.CreateSampler(new GraphicsSamplerDescriptor(filter));

            _resources.Add(texture, new TextureGpuResource(image, view, sampler, filter));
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
                throw new KeyNotFoundException($"Texture '{name}' is not registered.");

            if (texture.Filter == filter)
                return;

            texture.Filter = filter;
        }

        public GraphicsResourceSet? CreateResourceSet(
            IReadOnlyDictionary<string, TextureRenderData> textureReferences)
        {
            _threading?.RequireRole(ThreadRole.Render);
            ArgumentNullException.ThrowIfNull(textureReferences);

            if (textureReferences.Count == 0)
                return null;

            GraphicsDevice device = _graphicsDevice
                ?? throw new InvalidOperationException("The texture graphics device is not initialized.");

            // Retire any samplers whose GPU-side fence has signalled.
            DrainCompletedSamplerDisposals();

            Dictionary<string, GraphicsTextureResource> resourcesBySlot = new(StringComparer.Ordinal);

            foreach ((string slot, TextureRenderData textureSnapshot) in textureReferences)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(slot);
                ArgumentNullException.ThrowIfNull(textureSnapshot);

                TextureData texture = textureSnapshot.Texture;
                if (!_resources.TryGetValue(texture, out TextureGpuResource? resource))
                {
                    CreateGpuResource(texture, textureSnapshot.Filter);
                    resource = _resources[texture];
                }
                else if (resource.Filter != textureSnapshot.Filter)
                {
                    // Queue the old sampler for deferred disposal after the GPU is done.
                    // CreateQueueFence() submits a no-op to the graphics queue and returns a
                    // fence that signals when all prior work on that queue is complete.
                    GraphicsTransferFence completionFence = device.CreateQueueFence();
                    GraphicsSampler newSampler = device.CreateSampler(
                        new GraphicsSamplerDescriptor(textureSnapshot.Filter));
                    GraphicsSampler oldSampler = resource.ReplaceSampler(newSampler, textureSnapshot.Filter);
                    _pendingSamplerDisposals.Enqueue((oldSampler, completionFence));
                    _resourceSets.Clear();
                }

                resourcesBySlot.Add(slot, resource.AsGraphicsResource());
            }

            string identity = BuildCacheIdentity(textureReferences);

            if (_resourceSets.TryGetValue(identity, out GraphicsResourceSet? existingSet))
                return existingSet;

            GraphicsResourceSet resourceSet = new(resourcesBySlot);
            _resourceSets.Add(identity, resourceSet);
            return resourceSet;
        }

        /// <summary>
        ///     Builds a deterministic cache-identity string for a texture reference set without
        ///     LINQ enumerators.  Keys are sorted alphabetically to ensure consistency regardless
        ///     of dictionary iteration order.
        /// </summary>
        private static string BuildCacheIdentity(
            IReadOnlyDictionary<string, TextureRenderData> refs)
        {
            if (refs.Count == 1)
            {
                // Fast path: single-texture materials are the common case.
                var e = refs.GetEnumerator();
                e.MoveNext();
                var pair = e.Current;
                return $"{pair.Key}:{pair.Value.Texture.Name}:{pair.Value.Filter}";
            }

            // Multi-texture: collect keys, sort, then build identity.
            var keys = new string[refs.Count];
            int idx = 0;
            foreach (string key in refs.Keys)
                keys[idx++] = key;
            Array.Sort(keys, StringComparer.Ordinal);

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < keys.Length; i++)
            {
                if (i > 0) sb.Append('|');
                TextureRenderData data = refs[keys[i]];
                sb.Append(keys[i]).Append(':').Append(data.Texture.Name).Append(':').Append(data.Filter);
            }
            return sb.ToString();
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
        private void DrainCompletedSamplerDisposals()
        {
            while (_pendingSamplerDisposals.TryPeek(out var pending) && pending.Fence.IsComplete)
            {
                _pendingSamplerDisposals.Dequeue();
                pending.Sampler.Dispose();
                pending.Fence.Dispose();
            }
        }

        private void FlushAllPendingSamplerDisposals()
        {
            while (_pendingSamplerDisposals.TryDequeue(out var pending))
            {
                pending.Fence.Wait();
                pending.Sampler.Dispose();
                pending.Fence.Dispose();
            }
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _threading?.RequireRole(ThreadRole.Render);

            _graphicsDevice?.WaitIdle();

            // All GPU work is done after WaitIdle; flush any deferred sampler disposals.
            FlushAllPendingSamplerDisposals();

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
                _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported texture format.")
            };
    }
}
