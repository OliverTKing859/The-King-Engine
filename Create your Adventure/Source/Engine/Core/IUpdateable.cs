namespace Create_your_Adventure.Source.Engine.Core
{
    public interface IUpdateable
    {
        void Tick(double deltaTime);
        void Render();
        void Dispose();
    }
}