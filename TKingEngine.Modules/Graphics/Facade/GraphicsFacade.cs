using TKingEngine.API.Module.Graphics;

namespace TKingEngine.Modules.Graphics.Facade
{
    internal sealed class GraphicsFacade : IGraphics
    {
        private int _verticesEnabled;
        private int _indicesEnabled;
        private int _texturesEnabled = 1;

        public bool VerticesEnabled
        {
            get => Volatile.Read(ref _verticesEnabled) != 0;
            set => Volatile.Write(ref _verticesEnabled, value ? 1 : 0);
        }

        public bool IndicesEnabled
        {
            get => Volatile.Read(ref _indicesEnabled) != 0;
            set => Volatile.Write(ref _indicesEnabled, value ? 1 : 0);
        }

        public bool TexturesEnabled
        {
            get => Volatile.Read(ref _texturesEnabled) != 0;
            set => Volatile.Write(ref _texturesEnabled, value ? 1 : 0);
        }

        public void ToggleVertices() => VerticesEnabled = !VerticesEnabled;

        public void ToggleIndices() => IndicesEnabled = !IndicesEnabled;

        public void ToggleTextures() => TexturesEnabled = !TexturesEnabled;
    }
}
