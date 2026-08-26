namespace TKingEngine.API.Module.Input
{
    /// <summary>
    ///     🤝 Defines control over the accumulated mouse movement delta.
    /// </summary>
    public interface IMouseDeltaControl
    {
        /// <summary>🖱️ Resets the accumulated mouse movement delta for the current frame.</summary>
        void MouseDeltaControl();
    }
}
