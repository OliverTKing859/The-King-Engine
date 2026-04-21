namespace TKingEngine.Modules.Input
{
    public abstract class InputBinding
    {
        public abstract bool IsPressed(InputAnalyzer analyzer);
        public abstract bool IsHeld(InputAnalyzer analyzer);
        public abstract bool IsReleased(InputAnalyzer analyzer);

        public virtual float GetAxis(InputAnalyzer analyzer) => 0f;

        public abstract string Serialize();
    }
}