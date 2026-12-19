namespace TKingEngine.Neutral.Graphics.Commands.Encoder.State
{
    /// <summary>
    ///     Lifecycle state of a <see cref="GraphicsCommandEncoder"/>.
    /// </summary>
    /// <remarks>
    ///     Legal transitions:
    ///     <list type="bullet">
    ///         <item><see cref="Ready"/> → <see cref="Recording"/> via <c>BeginRender</c></item>
    ///         <item><see cref="Recording"/> → <see cref="Ready"/> when the active render encoder is disposed</item>
    ///         <item><see cref="Ready"/> → <see cref="Finished"/> via <c>Finish</c></item>
    ///         <item>any → <see cref="Disposed"/> via <c>Dispose</c></item>
    ///     </list>
    /// </remarks>
    public enum CommandEncoderState
    {
        /// <summary>
        ///     The encoder is ready to begin a new render section or to be finished.
        ///     This is the initial state and is re-entered after each render section ends.
        /// </summary>
        Ready,

        /// <summary>
        ///     A render encoder obtained via <see cref="GraphicsCommandEncoder.BeginRender"/> is
        ///     currently active. No further render sections may start and the command encoder
        ///     may not be finished until the active render encoder is disposed.
        /// </summary>
        Recording,

        /// <summary>
        ///     <see cref="GraphicsCommandEncoder.Finish"/> has been called and a submission has been
        ///     produced. No further recording is possible.
        /// </summary>
        Finished,

        /// <summary>
        ///     The encoder has been disposed. All recording methods throw
        ///     <see cref="ObjectDisposedException"/>.
        /// </summary>
        Disposed,
    }
}
