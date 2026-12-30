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
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Render;
        private static readonly string      LogContext  = nameof(MaterialManager);

        private readonly Dictionary<string, MaterialData> _materials = new(StringComparer.Ordinal);
        private          IEngineThreadingContext?         _threading;
        private          IShader?                         _shader;

        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public MaterialManager(ILogger logger)
        {
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MATERIAL LIFECYCLE MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        public MaterialData Create(string name, IShader shader)
        {
            _threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (_materials.TryGetValue(name, out MaterialData? existing))
                return existing;

            MaterialData material = new(name, shader);

            _materials.Add(name, material);

            _logger.Info(
                LogCategory,
                LogContext,
                $"Material '{name}' created."
                );

            return material;
        }

        public void AttachShader(IShader shader)
            => _shader = shader ?? throw new ArgumentNullException(nameof(shader));

        public MaterialData Create(string name, IShaderProgram program)
        {
            _threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            if (_materials.TryGetValue(name, out MaterialData? existing))
                return existing;

            MaterialData material = new(name, program, _shader ?? throw new InvalidOperationException(
                "The shader facade is not attached."
                )
            );
            _materials.Add(name, material);

            return material;
        }

        public MaterialData Create(string name, IShaderProgramVariant variant)
        {
            _threading?.RequireRole(ThreadRole.Game);
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            if (_materials.TryGetValue(name, out MaterialData? existing))
                return existing;

            MaterialData material = new(name, variant, _shader ?? throw new InvalidOperationException(
                "The shader facade is not attached."
                )
            );
            _materials.Add(name, material);

            return material;
        }

        public MaterialData? Get(string name)
        {
            _threading?.RequireRole(ThreadRole.Game);

            return _materials.TryGetValue(name, out MaterialData? material) ? material : null;
        }

        public bool Remove(string name)
        {
            _threading?.RequireRole(ThreadRole.Game);

            return _materials.Remove(name);
        }

        public void BindThreadingContext(IEngineThreadingContext threading)
            => this._threading = threading ?? throw new ArgumentNullException(nameof(threading));

        public void RequireGameThread()
            => _threading?.RequireRole(ThreadRole.Game);

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _materials.Clear();

            _isDisposed = true;

            _logger.Info(
                LogCategory,
                LogContext,
                "Material manager disposed."
                );
        }
    }
}
