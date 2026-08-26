namespace TKingEngine.Internal.Input
{
    /// <summary>
    ///     🤝 <b>Mouse delta reset contract</b> for resetting the accumulated
    ///     mouse movement delta.
    /// </summary>
    internal interface IMouseDeltaReset
    {
        /// <summary>🖱️ Resets the accumulated mouse movement delta.</summary>
        void MouseResetDelta();
    }
}
