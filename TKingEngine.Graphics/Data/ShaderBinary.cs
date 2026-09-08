namespace TKingEngine.Graphics.Data
{
    /// <summary>
    ///     Backend-neutral shader binary data consumed by graphics backends.
    /// </summary>
    internal sealed class ShaderBinary
    {
        /// <summary>
        ///     Gets the shader stage represented by this binary.
        /// </summary>
        public ShaderStage Stage { get; }

        /// <summary>
        ///     Gets the logical asset path used for diagnostics.
        /// </summary>
        public string Name { get; }

        /// <summary>
        ///     Gets the shader entry point.
        /// </summary>
        public string EntryPoint { get; }

        /// <summary>
        ///     Gets the compiled SPIR-V payload.
        /// </summary>
        internal ReadOnlyMemory<byte> SpirvBytes { get; }

        internal ShaderBinary(
            ShaderStage          stage,
            ReadOnlyMemory<byte> spirvBytes,
            string               name,
            string               entryPoint = "main")
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(entryPoint);

            Stage      = stage;
            SpirvBytes = spirvBytes;
            Name       = name;
            EntryPoint = entryPoint;
        }
    }
}
