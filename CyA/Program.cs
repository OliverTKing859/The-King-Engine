using TKingEngine.Abstractions.Game;
using TKingEngine.Abstractions.Game.CyA;

namespace CyA
{
    internal class Program
    {
        static void Main()
        {
            TKingEngine.Root.Engine.TKingEngine.Start(new CyAGame());
        }
    }
}