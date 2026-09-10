using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;
using TKingEngine.API.Module.Cursor;
using TKingEngine.API.Module.Input;

using TKingEngine.Core.Time.Timing;

using TKingEngine.Internal.Core.Game.Services;
using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Graphics;

namespace TKingEngine.Core.Game.Services
{
    /// <summary>
    ///     🧱 <b>Game-layer runtime service context</b> providing controlled access to engine services required by gameplay systems.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🔗 Implements <see cref="IGameServices"/> by aggregating the engine services exposed
    ///         to the game layer through a single read-only service context.
    ///     </para>
    ///
    ///     <para>
    ///         🛡️ The context exposes only the service contracts defined by <see cref="IGameServices"/>,
    ///         keeping the underlying engine service implementations outside the game-layer interface.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Implemented interface:</i>
    ///         <seealso cref="IGameServices"/>
    ///     </para>
    /// </remarks>
    internal sealed class GameServices : IGameServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ILogger   Logger { get; }

        /// <inheritdoc />
        public IInput    Input  { get; }

        /// <inheritdoc />
        public ICursor   Cursor { get; }

        /// <inheritdoc />
        public IGraphics Graphics { get; }

        /// <inheritdoc />
        public IAssets   Assets { get; }

        private readonly Func<string, ReadOnlyMemory<byte>, ReadOnlyMemory<byte>, IMesh> createMesh;
        private readonly Func<string, uint, uint, TextureFormat, uint, ReadOnlyMemory<byte>, ITexture> createTexture;
        private readonly Func<string, IShader> loadShader;
        private readonly Func<string, IShader, IMaterial> createMaterial;

        /// <inheritdoc />
        /// <inheritdoc />
        public ITime     Time   { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 <b>Initializes a new instance</b> of the <see cref="GameServices"/> class with the services exposed to the game layer.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service exposed through <see cref="IGameServices.Logger"/>.</i></param>
        /// <param name="input">🎮 <i>Input service exposed through <see cref="IGameServices.Input"/>.</i></param>
        /// <param name="cursor">🖱️ <i>Cursor service exposed through <see cref="IGameServices.Cursor"/>.</i></param>
        /// <param name="graphics">🎨 <i>Graphics service exposed through <see cref="IGameServices.Graphics"/>.</i></param>
        /// <param name="assets">📦 <i>Asset service exposed through <see cref="IGameServices.Assets"/>.</i></param>
        /// <param name="meshes">🧱 <i>Mesh service exposed through <see cref="IGameServices.Meshes"/>.</i></param>
        /// <param name="time">⌛ <i>Timing service exposed through <see cref="IGameServices.Time"/>.</i></param>
        public GameServices(
            ILogger   logger,
            IInput    input,
            ICursor   cursor,
            IGraphics graphics,
            IAssets   assets,
            Func<string, ReadOnlyMemory<byte>, ReadOnlyMemory<byte>, IMesh> createMesh,
            Func<string, uint, uint, TextureFormat, uint, ReadOnlyMemory<byte>, ITexture> createTexture,
            Func<string, IShader> loadShader,
            Func<string, IShader, IMaterial> createMaterial,
            ITime     time
            )
        {
            Logger   = logger;

            Input    = input;

            Cursor   = cursor;

            Graphics = graphics;

            Assets   = assets;

            this.createMesh = createMesh ?? throw new ArgumentNullException(nameof(createMesh));
            this.createTexture = createTexture ?? throw new ArgumentNullException(nameof(createTexture));
            this.loadShader = loadShader ?? throw new ArgumentNullException(nameof(loadShader));
            this.createMaterial = createMaterial ?? throw new ArgumentNullException(nameof(createMaterial));

            Time     = time;
        }

        public IMesh CreateMesh(string name, ReadOnlyMemory<byte> vertexData, ReadOnlyMemory<byte> indexData)
            => createMesh(name, vertexData, indexData);

        public ITexture CreateTexture(string name, uint width, uint height, TextureFormat format, uint mipLevels, ReadOnlyMemory<byte> data)
            => createTexture(name, width, height, format, mipLevels, data);

        public IShader LoadShader(string path) => loadShader(path);

        public IMaterial CreateMaterial(string name, IShader shader) => createMaterial(name, shader);
    }
}
