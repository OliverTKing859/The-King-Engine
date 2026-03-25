using Create_your_Adventure.Source.Engine.Core.Resources;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public interface IBlockVisualRegistry
    {
        int Count { get; }

        void Register(IBlockVisual visual);

        IBlockVisual Get(ResourceId blockId);

        IBlockVisual Get(string fullName);

        bool HasVisual(ResourceId blockID);
    }
}
