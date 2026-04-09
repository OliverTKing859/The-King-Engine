using Create_your_Adventure.Source.CyA;
using Create_your_Adventure.Source.KingsEngine.Core;

namespace Create_your_Adventure
{
    internal class Program
    {
        static void Main()
        {
            KingsEngine.Start(new CyAGame());
        }
    }
}