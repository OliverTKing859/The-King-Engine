namespace TKingEngine.Modules.Cursor.Device
{
    /// <summary>
    ///     🤝 Defines the management contract for the cursor device subsystem.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧠 The contract represents the lifecycle-facing interface of the
    ///         cursor device manager.
    ///     </para>
    ///
    ///     <para>
    ///         🧹 Implementations expose disposal through this contract to release
    ///         resources and terminate their cursor device management state.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IDisposable"/>
    ///     </para>
    /// </remarks>
    internal interface ICursorDeviceManager
    {
        /// <summary>
        ///     🧹 Releases the resources held by the cursor device manager.
        /// </summary>
        void Dispose();
    }
}
