namespace Create_your_Adventure.Source.Engine.World.Block
{
    public enum CollisionShape : byte
    {
        None,       // ═══ Air, Flowers — no collision
        Full,       // ═══ Full 1x1x1 block
        Custom      // ═══ Stairs, Slabs — defined via JSON later or Hardcoded
    }
}
