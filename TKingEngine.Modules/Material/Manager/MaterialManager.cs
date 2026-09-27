using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Shader;
using TKingEngine.Internal.Core.Threading;

using MaterialData = TKingEngine.Modules.Material.Domain.Material;

namespace TKingEngine.Modules.Material.Manager
{
    internal sealed class MaterialManager : IMaterialManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly        ILogger     logger;
        private static readonly LogCategory LogCategory = LogCategory.Render;
        private static readonly string      LogContext  = nameof(MaterialManager);

        private readonly Dictionary<string, MaterialData> materials = new(StringComparer.Ordinal);
        private IEngineThreadingContext? threading;

        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public MaterialManager(ILogger logger)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MATERIAL LIFECYCLE MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        public MaterialData Create(string name, IShader shader)
        {
            threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (materials.TryGetValue(name, out MaterialData? existing))
                return existing;

            MaterialData material = new(name, shader);

            materials.Add(name, material);

            logger.Info(
                LogCategory,
                LogContext,
                $"Material '{name}' created."
            );

            return material;
        }

        public MaterialData? Get(string name)
        {
            threading?.RequireRole(ThreadRole.Game);
            return materials.TryGetValue(name, out MaterialData? material) ? material : null;
        }

        public bool Remove(string name)
        {
            threading?.RequireRole(ThreadRole.Game);
            return materials.Remove(name);
        }

        public void BindThreadingContext(IEngineThreadingContext threading)
            => this.threading = threading ?? throw new ArgumentNullException(nameof(threading));

        public void RequireGameThread()
            => threading?.RequireRole(ThreadRole.Game);

        public void Dispose()
        {
            if (isDisposed)
                return;

            materials.Clear();

            isDisposed = true;

            logger.Info(
                LogCategory,
                LogContext,
                "Material manager disposed."
            );
        }
    }
}
