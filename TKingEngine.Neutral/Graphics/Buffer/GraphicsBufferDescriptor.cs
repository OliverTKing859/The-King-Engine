namespace TKingEngine.Neutral.Graphics.Buffer
{
    /// <summary>
    ///     Describes the backend-neutral requirements and preferences of a GPU buffer.
    /// </summary>
    public sealed record class GraphicsBufferDescriptor
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public       GraphicsBufferUsage            Usage            { get; }
        public       GraphicsBufferCpuAccess        CPUAccess        { get; }
        public       GraphicsBufferUpdateMode       UpdateMode       { get; }
        public       GraphicsBufferMemoryPreference MemoryPreference { get; }
        public ulong SizeInBytes                                     { get; }
        public bool  AllowsCpuRead  => CPUAccess is GraphicsBufferCpuAccess.Read  or GraphicsBufferCpuAccess.ReadWrite;
        public bool  AllowsCpuWrite => CPUAccess is GraphicsBufferCpuAccess.Write or GraphicsBufferCpuAccess.ReadWrite;

        // ════════════════════════════════════════════════════════════════════════════════
        // BUFFER DESCRIPTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsBufferDescriptor(
            ulong                          sizeInBytes,
            GraphicsBufferUsage            usage,
            GraphicsBufferCpuAccess        cpuAccess        = GraphicsBufferCpuAccess.None,
            GraphicsBufferUpdateMode       updateMode       = GraphicsBufferUpdateMode.Static,
            GraphicsBufferMemoryPreference memoryPreference = GraphicsBufferMemoryPreference.Auto
            )
        {
            if (sizeInBytes == 0)
                throw new ArgumentOutOfRangeException(
                    nameof(sizeInBytes),
                    "Graphics buffer size must be greater than zero."
                    );

            if (usage == GraphicsBufferUsage.None || (usage & ~KnownUsage) != 0)
                throw new ArgumentException(
                    "Graphics buffer usage contains no usage or unknown usage flags.",
                    nameof(usage)
                    );

            if (!Enum.IsDefined(cpuAccess))
                throw new ArgumentOutOfRangeException(
                    nameof(cpuAccess),
                    "Unknown CPU access value."
                    );

            if (!Enum.IsDefined(updateMode))
                throw new ArgumentOutOfRangeException(
                    nameof(updateMode),
                    "Unknown update mode value."
                    );

            if (!Enum.IsDefined(memoryPreference))
                throw new ArgumentOutOfRangeException(
                    nameof(memoryPreference),
                    "Unknown memory preference value."
                    );

            SizeInBytes      = sizeInBytes;
            Usage            = usage;
            CPUAccess        = cpuAccess;
            UpdateMode       = updateMode;
            MemoryPreference = memoryPreference;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BUFFER USAGE
        // ════════════════════════════════════════════════════════════════════════════════
        private const GraphicsBufferUsage KnownUsage =
            GraphicsBufferUsage.Vertex
            | GraphicsBufferUsage.Index
            | GraphicsBufferUsage.Uniform
            | GraphicsBufferUsage.Storage
            | GraphicsBufferUsage.Indirect
            | GraphicsBufferUsage.TransferSource
            | GraphicsBufferUsage.TransferDestination;
    }
}
