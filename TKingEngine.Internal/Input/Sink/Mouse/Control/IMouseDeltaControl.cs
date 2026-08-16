namespace TKingEngine.Internal.Input.Sink.Mouse.Control
{
    internal interface IMouseDeltaControl
    {
        /// <summary>🖱️ Resets the accumulated mouse movement delta for the current frame.</summary>
        void ResetDelta();
    }
}
