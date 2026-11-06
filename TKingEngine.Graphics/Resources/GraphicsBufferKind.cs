namespace TKingEngine.Graphics.Resources
{
    /// <summary>
    ///     Classifies the engine-side purpose of a backend-neutral GPU buffer.
    /// </summary>
    internal enum GraphicsBufferKind
    {
        /// <summary>Vertex attribute data. Allocated in device-local memory for optimal GPU throughput.</summary>
        Vertex,
        /// <summary>Index data. Allocated in device-local memory for optimal GPU throughput.</summary>
        Index,
        /// <summary>CPU-to-GPU staging. Host-visible and coherent; used as a transfer source.</summary>
        Staging,
        /// <summary>Uniform constant data updated per-frame from the CPU. Host-visible and coherent.</summary>
        Uniform,
        /// <summary>Shader storage data. Allocated in device-local memory.</summary>
        Storage
    }
}
