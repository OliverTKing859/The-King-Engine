using Create_your_Adventure.Source.Engine.Core.Resources;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public sealed class BlockVisual : IBlockVisual
    {
        // ══════════════════════════════════════════════════
        // PROPERTIES
        // ══════════════════════════════════════════════════
        public ResourceId       BlockId      { get; private init; }
        public BlockRenderType  RenderType   { get; private init; }
        public bool             CullFace     { get; private init; }

        // ══════════════════════════════════════════════════
        // PER-FACE TEXTURES
        // ══════════════════════════════════════════════════
        private string frontTexture;
        private string backTexture;
        private string leftTexture;
        private string rightTexture;
        private string topTexture;
        private string bottomTexture;

        // ══════════════════════════════════════════════════
        // FACE LOOKUP
        // ══════════════════════════════════════════════════
        public string GetTexture(BlockFace face) => face switch
        {
            BlockFace.Front     => frontTexture,
            BlockFace.Back      => backTexture,
            BlockFace.Left      => leftTexture,
            BlockFace.Right     => rightTexture,
            BlockFace.Top       => topTexture,
            BlockFace.Bottom    => bottomTexture,
            _                   => topTexture
        };

        // ══════════════════════════════════════════════════
        // FACTORY — Simple (all faces same texture)
        // ══════════════════════════════════════════════════
        public static BlockVisual Create(
            string          blockId,
            string          texture,
            BlockRenderType renderType = BlockRenderType.Opaque
            )
        {

            return new BlockVisual
            {
                BlockId         = ResourceId.Parse(blockId),
                RenderType      = renderType,
                CullFace        = renderType == BlockRenderType.Opaque,
                frontTexture    = texture,
                backTexture     = texture,
                leftTexture     = texture,
                rightTexture    = texture,
                topTexture      = texture,
                bottomTexture   = texture
            };
        }

        // ══════════════════════════════════════════════════
        // FACTORY — Directional (top/bottom/sides)
        // ══════════════════════════════════════════════════
        public static BlockVisual CreateDirectional(
            string          blockId,
            string          topTexture,
            string          bottomTexture,
            string          sideTexture,
            BlockRenderType renderType = BlockRenderType.Opaque
            )
        {

            return new BlockVisual
            {
                BlockId = ResourceId.Parse(blockId),
                RenderType = renderType,
                CullFace = renderType == BlockRenderType.Opaque,
                frontTexture = sideTexture,
                backTexture = sideTexture,
                leftTexture = sideTexture,
                rightTexture = sideTexture,
                topTexture = topTexture,
                bottomTexture = bottomTexture
            };
        }

        // ══════════════════════════════════════════════════
        // FACTORY — Full Control (all faces different)
        // ══════════════════════════════════════════════════
        public static BlockVisual CreateFull(
            string          blockId,
            string          front,
            string          back,
            string          left,
            string          right,
            string          top,
            string          bottom,
            BlockRenderType renderType = BlockRenderType.Opaque
            )
        {

            return new BlockVisual
            {
                BlockId         = ResourceId.Parse(blockId),
                RenderType      = renderType,
                CullFace        = renderType == BlockRenderType.Opaque,
                frontTexture    = front,
                backTexture     = back,
                leftTexture     = left,
                rightTexture    = right,
                topTexture      = top,
                bottomTexture   = bottom
            };
        }

        public override string ToString() => $"BlockVisual[{BlockId}]";
    }
}
