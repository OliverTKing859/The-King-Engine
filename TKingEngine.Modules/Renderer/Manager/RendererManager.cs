using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Texture;

using TKingEngine.Internal.Core.Frame;

using TKingEngine.Modules.Graphics.Manager;

using TKingEngine.Graphics.Commands;
using TKingEngine.Graphics.Binding;

using TKingEngine.Mathematics.Albredo;

namespace TKingEngine.Modules.Renderer.Manager
{
    /// <summary>
    ///     Temporary render-loop adapter for the current graphics runtime path.
    /// </summary>
    /// <remarks>
    ///     Projects engine frame snapshots into the existing graphics frame contract.
    ///     This type is not the long-term renderer architecture and retains the legacy frame bridge only until command submission replaces it.
    /// </remarks>
        internal sealed class RendererManager : IRendererManager
        {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger logger;

        private IGraphicsManager?    graphics;
        private readonly RenderQueue queue = new();

        private Func<IMesh, GraphicsBinding>?                                      meshBindingFactory;
        private Func<IReadOnlyDictionary<string, ITexture>, GraphicsResourceSet?>? materialResourceSetFactory;

        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public RendererManager(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDERER CONFIGURATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void Attach(IGraphicsManager graphics)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentNullException.ThrowIfNull(graphics);

            if (this.graphics is not null)
                throw new InvalidOperationException("Graphics is already attached to the renderer.");

            this.graphics = graphics;
        }

        public void Enqueue(IMesh mesh, IMaterial material, Mat4x4<float> model)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            ArgumentNullException.ThrowIfNull(material);

            GraphicsBinding binding = (meshBindingFactory
                ?? throw new InvalidOperationException("A mesh binding factory is not attached."))(mesh);

            if (binding is GraphicsBufferBinding bufferBinding && material.Textures.Count > 0)
            {
                GraphicsResourceSet resourceSet = (materialResourceSetFactory
                    ?? throw new InvalidOperationException("A material resource set factory is not attached."))(material.Textures)
                    ?? throw new InvalidOperationException("Material textures produced no graphics resource set.");

                binding = bufferBinding with { Resources = resourceSet };
            }

            if (binding is GraphicsBufferBinding shaderBinding)
                binding = shaderBinding with { ShaderPath = material.Shader.Path };

            queue.Enqueue(mesh, material, binding, model);
        }

        public void AttachMaterialResourceSetFactory(
            Func<IReadOnlyDictionary<string, ITexture>, GraphicsResourceSet?> factory)
        {
            ArgumentNullException.ThrowIfNull(factory);

            if (materialResourceSetFactory is not null)
                throw new InvalidOperationException("A material resource set factory is already attached.");

            materialResourceSetFactory = factory;
        }

        public void AttachMeshBindingFactory(Func<IMesh, GraphicsBinding> bindingFactory)
        {
            ArgumentNullException.ThrowIfNull(bindingFactory);

            if (meshBindingFactory is not null)
                throw new InvalidOperationException("A mesh binding factory is already attached.");

            meshBindingFactory = bindingFactory;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME RENDERING
        // ════════════════════════════════════════════════════════════════════════════════
        public void Render(FrameContext frameContext)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            IGraphicsManager graphics = this.graphics
                ?? throw new InvalidOperationException("The renderer has no graphics manager.");

            if (meshBindingFactory is null)
                throw new InvalidOperationException("The renderer has no mesh binding factory.");

            var presenter = graphics.TryGetPresenter()
                ?? throw new InvalidOperationException("The renderer has no graphics presenter.");

            using GraphicsCommandEncoder commands = graphics.CreateCommandEncoder();

            using GraphicsRenderEncoder render = commands.BeginRender(presenter);

            RenderPassContext pass = new(frameContext, presenter, commands, render);

            foreach (RenderObject renderObject in queue.Objects)
            {
                GraphicsBufferBinding binding = renderObject.Binding as GraphicsBufferBinding
                    ?? throw new InvalidOperationException("The render object has no graphics buffer binding.");

                pass.Render.Draw(new GraphicsDrawCommand(
                    binding.VertexCount,
                    binding.IndexCount,
                    binding,
                    renderObject.Model,
                    frameContext.View,
                    frameContext.Projection,
                    frameContext.ViewProjection)
                );
            }

            render.Dispose();

            graphics.Submit(commands.Finish());

            queue.Clear();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (isDisposed)
                return;

            queue.Clear();
            graphics   = null;
            isDisposed = true;

            logger.Info(
                LogCategory.Render,
                nameof(RendererManager),
                "Renderer manager disposed."
            );
        }
    }
}
