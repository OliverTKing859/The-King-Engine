namespace Create_your_Adventure.Source.Engine.World.Block
{
    public enum CollisionShape : byte
    {
        None,       // ═══ Air, Flower
        Full,       // ═══ Full Block
        Custom      // ═══ Stairs, Slabs
                    // ═══ This will be revised later to incorporate JSON modeling, hitboxes, and physics
    }
}
